@echo off
rem Recompila "Controle de Guarita.exe" a partir de guarita.cs (usa o compilador que ja vem no Windows).
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:guarita.ico /reference:System.Web.Extensions.dll /reference:System.Windows.Forms.dll /out:"Controle de Guarita.exe" guarita.cs
if errorlevel 1 (echo FALHOU & pause) else echo Pronto: Controle de Guarita.exe
