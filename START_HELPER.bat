@echo off
setlocal
cd /d "%~dp0"
if exist "%~dp0H.E.L.P.E.R.exe" (
  start "" "%~dp0H.E.L.P.E.R.exe"
  exit /b 0
)
echo H.E.L.P.E.R. desktop executable has not been downloaded yet.
echo Open the GitHub Actions tab and download the latest H.E.L.P.E.R.-Windows-x64 artifact.
pause
