@echo off
setlocal
cd /d "%~dp0" || exit /b 1
where python.exe >nul 2>nul
if errorlevel 1 (
  echo Install Python 3.11 or newer for Windows with pip, then retry.
  pause
  exit /b 1
)
python -B -c "import sys; sys.exit(sys.version_info < (3,11))"
if errorlevel 1 (
  echo Echo Heist requires Python 3.11 or newer.
  goto failed
)
if not exist "Builds\PhonePreview\lib\segno\__init__.py" (
  python -m pip install --disable-pip-version-check --require-hashes --only-binary=:all: --no-deps --target "Builds\PhonePreview\lib" -r tools\phone-requirements.txt
  if errorlevel 1 goto failed
)
python -B -u tools\phone_preview.py %*
if errorlevel 1 goto failed
exit /b 0
:failed
echo Phone preview could not start. See the message above.
pause
exit /b 1
