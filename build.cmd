@echo off
cd /d "%~dp0"
if not exist dist mkdir dist
"%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:dist\AoA-Korean-Launcher.exe /resource:translation\ko.tsv,ko.tsv /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll launcher\*.cs
