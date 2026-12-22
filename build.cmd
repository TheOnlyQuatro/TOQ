@echo off
rem Double-click to build NetCheck.exe. Uses the compiler that comes with Windows.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
set REFS=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll

"%CSC%" /nologo /codepage:65001 /out:"%TEMP%\NetCheckTests.exe" /main:Tests %REFS% src\*.cs tests\*.cs || goto failed
"%TEMP%\NetCheckTests.exe" messages.example.txt || goto failed
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:NetCheck.exe %REFS% src\*.cs || goto failed

echo Built NetCheck.exe
pause
exit /b 0

:failed
echo Build failed. The reason is above.
pause
exit /b 1
