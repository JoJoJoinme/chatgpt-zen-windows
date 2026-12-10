@echo off
start "" /wait "%~dp0ChatGPTZen.exe" --restore
if errorlevel 1 (
  echo Restore could not be verified. See "%LOCALAPPDATA%\ChatGPTZen\zen.log".
  pause
)
