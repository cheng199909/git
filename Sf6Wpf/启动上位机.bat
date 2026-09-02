@echo off
chcp 65001 >nul
cd /d "%~dp0Sf6.Wpf\bin\Debug\net10.0-windows"
if not exist "Sf6Host.exe" (
  echo 未找到 Sf6Host.exe，请先编译 Sf6Wpf 工程。
  pause
  exit /b 1
)
start "" "Sf6Host.exe"
