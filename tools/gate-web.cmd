@echo off
REM Web-only fast gate - see gate-web.ps1. Run from csharp\.
powershell -NoProfile -Command "Invoke-Expression (Get-Content '%~dp0gate-web.ps1' -Raw)"
exit /b %errorlevel%
