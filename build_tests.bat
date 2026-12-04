@echo off
setlocal
cd /d "%~dp0"

call build.bat
if errorlevel 1 exit /b 1

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "dist\test" mkdir "dist\test"

echo Building test tools ...

"%CSC%" /nologo /target:winexe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\TestWindow.exe" ^
  /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll ^
  test\TestWindow.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\Probe.exe" /reference:System.dll ^
  src\Native.cs src\OpacityService.cs test\Probe.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\ConfigProbe.exe" ^
  /reference:System.dll,System.Windows.Forms.dll ^
  src\Native.cs src\HotkeyBinding.cs src\AppConfig.cs src\ConfigStore.cs test\ConfigProbe.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\UiE2E.exe" ^
  /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll ^
  src\Native.cs src\OpacityService.cs src\HotkeyBinding.cs src\AppConfig.cs src\ConfigStore.cs src\HotkeyManager.cs test\UiE2E.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\UiProbe.exe" ^
  /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll ^
  test\UiProbe.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\CustomHotkeyE2E.exe" ^
  /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll ^
  src\Native.cs src\OpacityService.cs src\HotkeyBinding.cs src\AppConfig.cs src\ConfigStore.cs ^
  test\CustomHotkeyE2E.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\TrayE2E.exe" ^
  /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll ^
  src\Native.cs src\OpacityService.cs src\TrayMenu.cs ^
  test\TrayE2E.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\DocShot.exe" ^
  /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll ^
  src\Native.cs test\DocShot.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\ShotTool.exe" ^
  /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll ^
  test\ShotTool.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\ConfigDump.exe" ^
  /reference:System.dll,System.Windows.Forms.dll ^
  src\Native.cs src\HotkeyBinding.cs src\AppConfig.cs src\ConfigStore.cs test\ConfigDump.cs
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 ^
  /out:"dist\test\HotkeyProbe.exe" ^
  /reference:System.dll,System.Windows.Forms.dll ^
  test\HotkeyProbe.cs
if errorlevel 1 exit /b 1

echo [OK] dist\test\HotkeyProbe.exe
echo [OK] dist\test\TrayE2E.exe

echo [OK] dist\test\ConfigDump.exe

echo [OK] dist\test\CustomHotkeyE2E.exe

echo [OK] dist\test\TestWindow.exe
echo [OK] dist\test\Probe.exe
echo [OK] dist\test\ConfigProbe.exe
echo [OK] dist\test\UiE2E.exe
endlocal
