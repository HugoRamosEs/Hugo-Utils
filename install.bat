@echo off
setlocal

rem Banner
echo.
echo @ Hugo Ramos 2024. All rights reserved.
echo +------------------------------------------------------+
echo +                Hugo-Utils Installer                  +
echo +------------------------------------------------------+

rem Change to script directory
cd /d "%~dp0"

rem Node.js is the only separately installed runtime required.
where node >nul 2>&1
if errorlevel 1 (
    echo Please install Node.js LTS from https://nodejs.org/ and run this installer again.
    echo The optional native module tools are not required.
    pause
    exit /b 1
)
where npm >nul 2>&1
if errorlevel 1 (
    echo npm was not found. Please repair your Node.js installation.
    pause
    exit /b 1
)
rem Install npm dependencies
node -e "const [major, minor] = process.versions.node.split('.').map(Number); process.exit(major > 22 || (major === 22 && minor >= 12) ? 0 : 1)"
if errorlevel 1 (
    echo Node.js 22.12 or newer is required. Please install Node.js 24 LTS.
    pause
    exit /b 1
)
echo.
echo Installing npm dependencies...
call npm ci --ignore-scripts

rem Check if there were any errors during npm install
if %errorlevel% neq 0 (
    echo.
    echo There was an error during npm install. Please check the logs.
    echo.
    pause
    goto :eof
)

rem Download Electron explicitly, including when npm blocks lifecycle scripts.
echo Installing Electron runtime...
call npm run install:electron
if errorlevel 1 (
    echo Failed to install the Electron runtime.
    pause
    exit /b 1
)
rem Create Hugo-Utils.exe shortcut with custom icon
echo.
set "absolute_path=%~dp0"
set "lnk_path=%absolute_path%Hugo-Utils.lnk"
set "target_path=%absolute_path%RunNHide.exe"
set "arguments=%absolute_path%start.bat"
set "icon_path=%absolute_path%src\img\icons\icon_64px.ico"

echo Creating shortcut to Hugo-Utils.exe...
powershell -NoProfile -Command "$ErrorActionPreference = 'Stop'; $WScriptShell = New-Object -ComObject WScript.Shell; $Shortcut = $WScriptShell.CreateShortcut($env:lnk_path); $Shortcut.TargetPath = $env:target_path; $Shortcut.Arguments = [char]34 + $env:arguments + [char]34; $Shortcut.IconLocation = $env:icon_path; $Shortcut.WorkingDirectory = $env:absolute_path; $Shortcut.Save()"
if errorlevel 1 (
    echo Failed to create the shortcut.
    pause
    exit /b 1
)
if exist "%lnk_path%" (
    echo Shortcut to Hugo-Utils.exe created successfully.
) else (
    echo Failed to create the shortcut.
    pause
    goto :eof
)

rem Install shortcuts for the current user without administrator privileges.
copy /y "%lnk_path%" "%APPDATA%\Microsoft\Windows\Start Menu\Programs\" >nul
rem Ask the user if they want the program to run at Windows startup
echo.
set /p "startup=Do you want the program to run at Windows startup? (Y/N): "
if /i "%startup%"=="Y" (
    echo Adding Hugo-Utils to Windows startup...
    copy /y "%lnk_path%" "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup" >nul
    if %errorlevel% neq 0 (
        echo Failed to add to Windows startup.
    ) else (
	echo Succesfully added to Windows startup.
    )
)

rem Ask the user if they want to run the program now
echo.
set /p "response=Do you want to run the program now? (Y/N): "
if /i "%response%"=="Y" (
    echo Running the program... [it will take a few seconds]
    start "" "%lnk_path%"
)

echo.
echo All tasks completed successfully. Please press [ENTER] to exit...
pause >nul
endlocal
