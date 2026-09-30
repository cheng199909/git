@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

set OUT=%~dp0dist\Sf6Host
set PROJ=%~dp0Sf6.Wpf\Sf6.Wpf.csproj

echo === 发布 SF6 上位机（自包含 win-x64，对方无需安装 .NET）===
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

copy /Y "%~dp0使用说明-分发版.txt" "%OUT%\使用说明.txt" >nul
(
echo @echo off
echo start "" "%%~dp0Sf6Host.exe"
) > "%OUT%\启动.bat"

echo.
echo 正在打包 zip …
powershell -NoProfile -Command ^
  "Compress-Archive -Path '%OUT%\*' -DestinationPath '%~dp0dist\Sf6Host-win-x64.zip' -Force"

echo.
echo 完成。
echo   文件夹: %OUT%
echo   压缩包: %~dp0dist\Sf6Host-win-x64.zip
echo 把文件夹或 zip 发给对方即可，双击 Sf6Host.exe 运行。
echo.
pause
