@echo off
setlocal
chcp 65001 >nul
set "DOTNET_CLI_UI_LANGUAGE=en-US"
cd /d "%~dp0"
set "SPT_ROOT=C:\SPT"
if not "%~1"=="" set "SPT_ROOT=%~1"
for %%F in (SPTarkov.Server.Core.dll SPTarkov.DI.dll SPTarkov.Common.dll SemanticVersioning.dll) do (
    if not exist "%SPT_ROOT%\SPT_Runtime\%%F" (
        echo Missing reference: %SPT_ROOT%\SPT_Runtime\%%F
        pause
        exit /b 1
    )
)
dotnet build KaiItemModifier.csproj -c Release -o build -p:SptRoot="%SPT_ROOT%" > build.log 2>&1
set "RC=%ERRORLEVEL%"
type build.log
if not "%RC%"=="0" goto failed
if not exist "build\KaiItemModifier.dll" goto failed
set "OUTPUT=release\SPT_Runtime\user\mods\KaiItemModifier"
if not exist "%OUTPUT%" mkdir "%OUTPUT%"
copy /y "build\KaiItemModifier.dll" "%OUTPUT%\KaiItemModifier.dll" >nul || goto failed
copy /y "config.json" "%OUTPUT%\config.json" >nul || goto failed
echo.
echo BUILD SUCCESS. Release files are in %OUTPUT%
echo Close SPT before copying the staged KaiItemModifier folder.
echo No game files have been changed by this script.
pause
exit /b 0
:failed
echo BUILD FAILED. Send build.log to KAI.
pause
exit /b 1
