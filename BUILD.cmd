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
copy /y "README.md" "%OUTPUT%\README.md" >nul || goto failed
copy /y "LICENSE" "%OUTPUT%\LICENSE" >nul || goto failed
powershell -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; Add-Type -AssemblyName System.IO.Compression; Add-Type -AssemblyName System.IO.Compression.FileSystem; $source=(Resolve-Path $env:OUTPUT).Path; $target=[IO.Path]::GetFullPath('release\KaiItemModifier-0.1.0.zip'); $temp=$target+'.'+[Guid]::NewGuid().ToString('N')+'.tmp'; try { $zip=[IO.Compression.ZipFile]::Open($temp,[IO.Compression.ZipArchiveMode]::Create); try { foreach($name in @('KaiItemModifier.dll','config.json','README.md','LICENSE')) { [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $source $name),('SPT_Runtime/user/mods/KaiItemModifier/'+$name)) | Out-Null } } finally { $zip.Dispose() }; Move-Item -LiteralPath $temp -Destination $target -Force } finally { if(Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Force } }" || goto failed
echo.
echo BUILD SUCCESS. Release ZIP: release\KaiItemModifier-0.1.0.zip
echo Staged files: %OUTPUT%
echo Close SPT before installing the release ZIP.
echo No game files have been changed by this script.
pause
exit /b 0
:failed
echo BUILD OR PACKAGING FAILED. Do not publish an older ZIP.
echo Send build.log and console output to KAI.
pause
exit /b 1
