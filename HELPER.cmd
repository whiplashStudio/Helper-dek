@echo off
setlocal
cd /d "%~dp0"
if not exist "%~dp0H.E.L.P.E.R.exe" (
  echo H.E.L.P.E.R. executable not found.
  echo Download the latest Windows artifact from the repository Actions tab.
  pause
  exit /b 1
)
if /i "%~1"=="load" (
  if "%~2"=="" (
    echo Usage: HELPER load "Project Name"
    exit /b 2
  )
  "%~dp0H.E.L.P.E.R.exe" --load "%~2"
  exit /b %errorlevel%
)
if /i "%~1"=="open" (
  "%~dp0H.E.L.P.E.R.exe"
  exit /b %errorlevel%
)
echo H.E.L.P.E.R. COMMAND INTERFACE
echo.
echo   HELPER open
echo   HELPER load "Project Name"
echo.
echo Project names can also be replaced with their project ID.
