@echo off
set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
"%DOTNET_ROOT%\dotnet.exe" "%~dp0bin\Release\net8.0-windows\HeadsetToSpeaker.dll"
