@echo off
rem Instala ou atualiza o mod menu e abre o Terraria. O trabalho todo fica no atualizar.ps1, ao lado.
rem O atualizar.ps1 mostra os proprios erros numa caixa de aviso. O codigo 1 so vem quando o PowerShell nem consegue
rem rodar o arquivo, por exemplo bloqueado pelo antivirus ou por uma regra do Windows: ai esta janela fica aberta.
set "PS32=%windir%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS32%" set "PS32=%windir%\System32\WindowsPowerShell\v1.0\powershell.exe"
"%PS32%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0atualizar.ps1"
if errorlevel 1 if not errorlevel 2 goto falhou
if errorlevel 9000 goto falhou
exit /b 0

:falhou
echo.
echo O instalador nao conseguiu rodar. Tire um print desta janela e mande para quem te passou o mod.
echo Para instalar sem ele, siga "Instalar sem o .bat" no README.
echo.
pause
