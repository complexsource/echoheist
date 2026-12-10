@echo off
setlocal
pushd "%~dp0"
powershell.exe -NoProfile -File "%~dp0tools\start-crew.ps1"
if errorlevel 1 pause
popd
