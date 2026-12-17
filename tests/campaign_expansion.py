"""Compile only a disposable campaign, keeping live IDs, dates and assets intact."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess
import xml.etree.ElementTree as ET
import sys

root = Path(__file__).resolve().parents[1]
source = root/'tests/Runner.Tests/Runner.Tests.csproj'
total = 106

def append_rows(text, field, rows):
    start = text.index(field)
    end = text.index('};', start)
    return text[:end].rstrip()+',\n'+',\n'.join(rows)+'\n'+text[end:]

def check(saved):
    with TemporaryDirectory(prefix='echo-book-') as scratch:
        work = Path(scratch)
        linked = ET.parse(source).findall('.//Compile')
        for link in linked:
            path = source.parent/link.attrib['Include']
            data = path.read_text(encoding='utf-8-sig')
            if path.name == 'CampaignBook.cs':
                # Eight extra seven-stage districts. Reverse their menu order.
                data = append_rows(data,'Chapter[] Entries=',(
                    f'new Chapter({i}, {12-(i-51)//7}, 90, {str((i-50)%7==0).lower()}, '
                    'new Beat(ActionKey.Jump, Threat.Clear, Gift.Leap, "A"), '
                    'new Beat(ActionKey.Sync, Threat.Clear, Gift.Anchor, "B"), '
                    'new Beat(ActionKey.Reflect, Threat.Clear, Gift.Lens, "C"))'
                    for i in range(51,total+1)))
            if path.name == 'Districts.cs':
                data = append_rows(data,'Route[] Routes=',(
                    f'new Route("Private {i}", "aAa", 72, "Practice", "Stay clean")'
                    for i in range(51,total+1)))
                for field in ['DistrictNames=', 'Powers=']:
                    data = append_rows(data,field,(f'"Fixture {i}"' for i in range(8)))
            (work/path.name).write_text(data,encoding='utf8')
        (work/'Stress.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk">
        <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>
        <NuGetAudit>false</NuGetAudit></PropertyGroup></Project>''')
        (work/'Program.cs').write_text('''
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using EchoHeist;
static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
var options=new JsonSerializerOptions{IncludeFields=true};
var p=JsonSerializer.Deserialize<HeistProfile>(File.ReadAllText(args[0]),options);
Check(p.Stars.Length==50 && p.Best.Length==150,"missing 50-stage save");
var original=p.Best.ToArray();
var flags=p.Contracts;
Check(Vault.Count==106 && p.Valid && p.Unlocked==51,"save upgrade");
Check(CampaignBook.Groups[5][0]==99 && CampaignBook.Groups[12][0]==51-1,"stable menu");
var inputs=new int[HeistRules.TapeLimit];
for(int i=51;i<=Vault.Count;i++){
    int index=i-1;
    var district=CampaignBook.Get(i).Region;
    Check(CampaignBook.Groups[district].Length==7 && CampaignBook.Places[index]==(i-51)%7,"size");
    var g=new RunnerGame(i,1);
    var path=DistrictGuide.Record(i,1);
    int length=HeistRules.Decode(path,inputs);
    for(int k=0;k<length;k++)HeistRules.Apply(g,inputs[k]);
    Check(g.Won && g.Hits==0 && g.Stars==3 && g.Score==g.ReceiptTotal && g.RoomsSolved==3,"clear "+i);
    p.Record(g);
    Check(p.Stars[index]==3 && p.Best[HeistProfile.Slot(1,index)]==g.Score && p.Paid(index),"award "+i);
    if(g.Finale)Check(p.Trophy(district),"trophy "+i);
    p=JsonSerializer.Deserialize<HeistProfile>(JsonSerializer.Serialize(p,options),options);
    Check(p.Valid && p.Unlocked==Math.Min(i+1,106) && flags==p.Contracts &&
          original.SequenceEqual(p.Best.Take(150)),"continuity "+i);
}
for(int i=0;i<550;i++){
    Check(HeistRules.DailyVault(i)<=50,"date changed");
    for(int leg=0;leg<3;leg++)Check(HeistRules.WeeklyVault(i,leg)<=50,"relay changed");
}
Console.WriteLine("PASS 50 to 106 stages, 8 reversed seven-vault groups, 56 controller clears and profile round trips");
''')
        subprocess.run(['dotnet','build','Stress.csproj','--nologo','-c','Release','-v:q'],cwd=work,check=True)
        subprocess.run(['dotnet',str(work/'bin/Release/net10.0/Stress.dll'),str(saved.resolve())],cwd=work,check=True)

if __name__=='__main__':
    check(Path(sys.argv[1]))
