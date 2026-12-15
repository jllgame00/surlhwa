@echo off
setlocal DisableDelayedExpansion
set "GAME=%~dp0Builds\VisualRenewal\SurlhwaVisualRenewal.exe"
set "PROFILE=%~dp0Builds\VisualRenewal-Profile"
if not exist "%GAME%" (
    echo The Visual Renewal Windows build is missing. Keep this launcher beside the Builds folder.
    pause
    exit /b 1
)
if not exist "%PROFILE%\." (
    mkdir "%PROFILE%"
    if errorlevel 1 (
        echo Extract the bundle to a writable folder so the review game can save.
        pause
        exit /b 1
    )
)
set "SIZE=-screen-width 1280 -screen-height 720"
if "%~1"=="1080" set "SIZE=-screen-width 1920 -screen-height 1080"
start "" "%GAME%" -force-d3d11 -screen-fullscreen 0 %SIZE% -campaignSaveRoot "%PROFILE%\campaign" -campaignHistoryRoot "%PROFILE%\history" -campaignLegacySaveRoot "%PROFILE%\history\campaign-act1" -logFile "%PROFILE%\Player.log"
