@echo off
setlocal
cd /d "%~dp0"

echo [Easier Tartube] Building native Windows executable...

set CSC_EXE=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe

if not exist "%CSC_EXE%" (
    set CSC_EXE=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
)

if not exist "%CSC_EXE%" (
    echo [ERROR] Microsoft .NET Framework csc.exe compiler was not found on this system.
    pause
    exit /b 1
)

"%CSC_EXE%" /nologo /target:winexe /optimize+ /out:EasierTartube.exe /reference:System.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll src\Program.cs src\MainForm.cs src\UrlRowControl.cs src\DownloaderEngine.cs src\DependencyHelper.cs src\HistoryManager.cs

if %ERRORLEVEL% equ 0 (
    echo [SUCCESS] Build complete: EasierTartube.exe created successfully!
) else (
    echo [ERROR] Build failed with exit code %ERRORLEVEL%
)

endlocal
