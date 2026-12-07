@echo off
setlocal
cd /d "%~dp0"

echo [1/2] Building C# mod...
dotnet build TrafficLightAssigner.csproj -c Release
if errorlevel 1 (
  echo.
  echo C# build FAILED. Copy the error lines above and send them back.
  pause
  exit /b 1
)

if not exist ui\node_modules (
  echo.
  echo [2/2] Skipping UI build: run "npm install" once inside the ui folder first.
  goto done
)

echo.
echo [2/2] Building React UI...
pushd ui
call npm run build
set UI_RESULT=%errorlevel%
popd
if not "%UI_RESULT%"=="0" (
  echo.
  echo UI build FAILED. Copy the error lines above and send them back.
  pause
  exit /b 1
)

:done
echo.
echo Build succeeded.
pause
