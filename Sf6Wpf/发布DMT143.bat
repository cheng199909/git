@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

set OUT=%~dp0dist\Dmt143Host
set PROJ=%~dp0Dmt143Host\Dmt143Host.csproj

echo === 发布 DMT143 露点上位机（自包含 win-x64）===
echo 输出目录: %OUT%
echo.

dotnet publish "%PROJ%" -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=false ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:DebugType=None ^
  -p:DebugSymbols=false ^
  -o "%OUT%"
if errorlevel 1 (
  echo.
  echo 发布失败。请确认已安装 .NET 10 SDK。
  pause
  exit /b 1
)

copy /Y "%~dp0Dmt143Host\使用说明.txt" "%OUT%\使用说明.txt" >nul

echo.
echo 正在打包 zip …
powershell -NoProfile -Command ^
  "Compress-Archive -Path '%OUT%\*' -DestinationPath '%~dp0dist\Dmt143Host-win-x64.zip' -Force"

echo.
echo 完成。
echo   文件夹: %OUT%
echo   压缩包: %~dp0dist\Dmt143Host-win-x64.zip
echo.
pause
