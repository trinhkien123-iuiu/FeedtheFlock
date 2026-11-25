@echo off
REM Rip asset "Feed The Flock" bang AssetRipper (chay tren Windows)
cd /d D:\toolGame
set PORT=8191
set SRC=D:\GitHub\FeedtheFlock\unpacked
set OUT=D:\GitHub\FeedtheFlock\export

echo [1/4] Khoi dong AssetRipper o cong %PORT% ...
start "AssetRipper FTF" /min AssetRipper.GUI.Premium.exe --port %PORT% --launch-browser false --log-path D:\GitHub\FeedtheFlock\AssetRipper_feedtheflock.log
timeout /t 8 /nobreak >nul

echo [2/4] Nap thu muc game: %SRC%  (cho 1-2 phut)
curl -s --max-time 600 -X POST -F "Path=%SRC%" http://127.0.0.1:%PORT%/LoadFolder >nul
if errorlevel 1 goto fail

echo [3/4] Xuat Unity project ra: %OUT%  (co the mat vai phut)
curl -s --max-time 1800 -X POST -F "Path=%OUT%" http://127.0.0.1:%PORT%/Export/UnityProject >nul
if errorlevel 1 goto fail

if exist "%OUT%\ExportedProject\Assets" (
  echo [4/4] Xong. Asset nam trong %OUT%\ExportedProject\Assets
) else (
  goto fail
)
pause
exit /b 0

:fail
echo Chua xuat duoc tu dong.
echo Mo http://127.0.0.1:%PORT% tren trinh duyet:
echo   File ^> Open Folder: %SRC%
echo   Export ^> Export Unity Project vao: %OUT%
start http://127.0.0.1:%PORT%
pause
