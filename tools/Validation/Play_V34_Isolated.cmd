@echo off
setlocal
cd /d "%~dp0"
echo HUS Escape V34 - Dem Kinh Hoang Truoc Deadline
echo 1. New Game - cinematic va LAB ban ngay
echo 2. LAB - checkpoint 00:07
echo 3. Campus - san truong va mat tien
echo 4. Campus - bai xe va khu nghi
echo 5. T3 - nu sinh cuoi hanh lang
echo 6. T3 - bao ve, canh bi bat, Game Over
choice /c 123456 /n /m "Chon muc: "
if errorlevel 255 exit /b
if errorlevel 6 (set "slot=Caught") else if errorlevel 5 (set "slot=Ghost") else if errorlevel 4 (set "slot=Parking") else if errorlevel 3 (set "slot=Campus") else if errorlevel 2 (set "slot=Wake") else if errorlevel 1 (set "slot=New") else (exit /b)
if not exist "%~dp0PlaytestSaves\%slot%\." md "%~dp0PlaytestSaves\%slot%"
echo Muc 1 chon Bat dau. Muc 3-4 chon Tiep tuc - Campus. Muc 2, 5, 6 chon Tiep tuc - Floor01.
if "%slot%"=="Ghost" echo Di thang vai buoc, nhin ve cuoi hanh lang.
start "" "%~dp0HUS_Escape.exe" -hus-playtest-storage "%~dp0PlaytestSaves\%slot%"
