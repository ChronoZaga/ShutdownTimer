@echo off
setlocal

set VERSION=3.2

set NAME=ShutdownTimer
set SRC=%~dp0%NAME%.cs
set ICON=%~dp0ShutdownTimer.ico
set OUT=%~dp0%NAME%.exe
set VERFILE=%TEMP%\%NAME%_Version.cs
set MANIFEST=%TEMP%\%NAME%.manifest

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" goto nocsc
if not exist "%SRC%" goto nosrc

> "%VERFILE%" echo using System.Reflection;
>>"%VERFILE%" echo [assembly: AssemblyVersion("%VERSION%.0.0")]
>>"%VERFILE%" echo [assembly: AssemblyFileVersion("%VERSION%.0.0")]
>>"%VERFILE%" echo [assembly: AssemblyInformationalVersion("%VERSION%")]

> "%MANIFEST%" echo ^<?xml version="1.0" encoding="UTF-8" standalone="yes"?^>
>>"%MANIFEST%" echo ^<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0"^>
>>"%MANIFEST%" echo   ^<assemblyIdentity version="%VERSION%.0.0" processorArchitecture="amd64" name="%NAME%" type="win32"/^>
>>"%MANIFEST%" echo   ^<trustInfo xmlns="urn:schemas-microsoft-com:asm.v3"^>
>>"%MANIFEST%" echo     ^<security^>^<requestedPrivileges^>^<requestedExecutionLevel level="asInvoker" uiAccess="false"/^>^</requestedPrivileges^>^</security^>
>>"%MANIFEST%" echo   ^</trustInfo^>
>>"%MANIFEST%" echo   ^<compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1"^>
>>"%MANIFEST%" echo     ^<application^>^<supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/^>^</application^>
>>"%MANIFEST%" echo   ^</compatibility^>
>>"%MANIFEST%" echo   ^<application xmlns="urn:schemas-microsoft-com:asm.v3"^>
>>"%MANIFEST%" echo     ^<windowsSettings^>^<dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings"^>true^</dpiAware^>^</windowsSettings^>
>>"%MANIFEST%" echo   ^</application^>
>>"%MANIFEST%" echo   ^<dependency^>^<dependentAssembly^>
>>"%MANIFEST%" echo     ^<assemblyIdentity type="win32" name="Microsoft.Windows.Common-Controls" version="6.0.0.0" processorArchitecture="*" publicKeyToken="6595b64144ccf1df" language="*"/^>
>>"%MANIFEST%" echo   ^</dependentAssembly^>^</dependency^>
>>"%MANIFEST%" echo ^</assembly^>

set ICONARG=
if exist "%ICON%" set ICONARG=/win32icon:"%ICON%"

echo Building %NAME% v%VERSION% ...
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ %ICONARG% /win32manifest:"%MANIFEST%" /out:"%OUT%" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "%SRC%" "%VERFILE%"
set RESULT=%ERRORLEVEL%
del "%VERFILE%" >nul 2>&1
del "%MANIFEST%" >nul 2>&1

if not "%RESULT%"=="0" goto failed
echo.
echo Built %OUT% (v%VERSION%)
goto done

:nocsc
echo The .NET Framework 4 compiler (csc.exe) was not found.
goto done

:nosrc
echo %SRC% was not found.
goto done

:failed
echo.
echo Build FAILED.

:done
echo.
pause
