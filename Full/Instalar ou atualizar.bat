@echo off
rem Instala ou atualiza o mod menu e abre o Terraria. O trabalho todo fica no atualizar.ps1, ao lado.
set "PS32=%windir%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS32%" set "PS32=%windir%\System32\WindowsPowerShell\v1.0\powershell.exe"
"%PS32%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0atualizar.ps1"
