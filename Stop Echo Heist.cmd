@echo off
setlocal
cd /d "%~dp0" || exit /b 1
python -B tools\phone_preview.py --stop
exit /b %errorlevel%
