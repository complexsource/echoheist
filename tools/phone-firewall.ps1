# Windows asks for elevation only for the specific netsh command below.
[CmdletBinding(SupportsShouldProcess)]
param([switch]$Remove,[string]$Address)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
if (!$Address) {
    $Address = (& python -B -c "import sys;sys.path.insert(0,'tools');from phone_preview import local_address;print(local_address())").Trim()
}
if ($Address -notmatch '^(10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[01])\.)[\d.]+$' -or $Address -ne ([ipaddress]$Address).ToString()) {
    throw 'Supply the private IPv4 address shown on your Echo Heist preview panel.'
}
$name = "Echo Heist LAN preview $Address"
$policy = New-Object -ComObject HNetCfg.FwPolicy2
$rules = @($policy.Rules | Where-Object { $_.Name -eq $name })
if ($Remove) {
    if (!$rules.Count) {Write-Output 'No matching rule.'; return}
    $action = "delete rule name=""$name"" dir=in protocol=TCP localport=8814 localip=$Address"
} else {
    $python = (& python -B -c "import sys;print(sys.executable)").Trim()
    $adapter = @(Get-NetIPAddress -AddressFamily IPv4 -IPAddress $Address)
    if ($adapter.Count -ne 1) {throw 'Select one connected LAN adapter address.'}
    $adapter = $adapter[0]
    $category = (Get-NetConnectionProfile -InterfaceIndex $adapter.InterfaceIndex).NetworkCategory
    $profile = @{Public='public';Private='private';DomainAuthenticated='domain'}["$category"]
    if (!$profile -or !$python -or !(Test-Path -LiteralPath $python -PathType Leaf)) {throw 'Check your network and Python installation.'}
    # Bind the exception to this interpreter, TCP port, local IP, connected prefix and network profile.
    $prefix = $adapter.PrefixLength
    $bytes = ([ipaddress]$Address).GetAddressBytes()
    $mask = [byte[]](0,0,0,0)
    for($i=0;$i -lt 4;$i++) {
        $bits = [Math]::Min(8,[Math]::Max(0,([int]$prefix - 8*$i)))
        $mask[$i] = 256 - [Math]::Pow(2,8-$bits)
        $bytes[$i] = $bytes[$i] -band $mask[$i]
    }
    $subnet = ($bytes -join '.') + "/$prefix"
    if ($prefix -lt 16) {throw 'This network is too broad for a phone preview. Use a trusted local Wi-Fi network.'}
    if ($rules.Count) {
        $flag = @{public=4;private=2;domain=1}[$profile]
        $remote = ($bytes -join '.') + '/' + ($mask -join '.')
        $rule = $rules[0]
        if ($rules.Count -eq 1 -and $rule.Enabled -and $rule.ApplicationName -eq $python -and
            $rule.Action -eq 1 -and $rule.Direction -eq 1 -and $rule.Protocol -eq 6 -and
            $rule.Profiles -eq $flag -and $rule.LocalPorts -eq '8814' -and !$rule.EdgeTraversal -and
            $rule.LocalAddresses -in $Address,"$Address/32","$Address/255.255.255.255" -and
            $rule.RemoteAddresses -in $subnet,$remote) {
            Write-Output 'Phone access is already configured for this address.'
            return
        }
        throw 'The existing rule differs from the current LAN and Python settings. Run with -Remove and then run again.'
    }
    $action = "add rule name=""$name"" dir=in action=allow program=""$python"" protocol=TCP localport=8814 localip=$Address remoteip=$subnet profile=$profile edge=no"
    Write-Output "Echo Heist preview only through $python on $Address port 8814 for $subnet ($profile)."
}
if (!$PSCmdlet.ShouldProcess("Echo Heist $Address TCP 8814", ($action.Split(' ')[0] + ' inbound firewall rule'))) {return}
$process = Start-Process -FilePath "$env:SystemRoot\System32\netsh.exe" -ArgumentList "advfirewall firewall $action" -WindowStyle Hidden -Verb RunAs -Wait -PassThru
if ($process.ExitCode -ne 0) { throw "Windows could not apply the rule. Exit $($process.ExitCode)." }
Write-Output 'Windows firewall configuration updated.'
