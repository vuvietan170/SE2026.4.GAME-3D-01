@echo off
setlocal
cd /d "%~dp0"
echo HUS Escape V35 - Art Production and Supernatural Horror
echo 1. New Game - cinematic, LAB va giao dien IDE
echo 2. LAB - checkpoint 00:07
echo 3. Campus - cong truong va day nha phia sau
echo 4. Campus - bai xe va quay giai khat
echo 5. T3 - nu sinh cuoi hanh lang
echo 6. T3 - bao ve, nga va Game Over
echo 7. A102 - su kien so diem danh nam 2018
choice /c 1234567 /n /m "Chon muc: "
if errorlevel 255 exit /b
if errorlevel 7 (set "slot=Classroom") else if errorlevel 6 (set "slot=Caught") else if errorlevel 5 (set "slot=Ghost") else if errorlevel 4 (set "slot=Parking") else if errorlevel 3 (set "slot=Campus") else if errorlevel 2 (set "slot=Wake") else if errorlevel 1 (set "slot=New") else (exit /b)
if not exist "%~dp0PlaytestSaves\%slot%\." md "%~dp0PlaytestSaves\%slot%"
echo Muc 1 chon Bat dau. Muc 3-4 chon Tiep tuc - Campus. Muc 2, 5-7 chon Tiep tuc - Floor01.
if "%slot%"=="Ghost" echo Di thang vai buoc va nhin ve cuoi hanh lang.
start "" "%~dp0HUS_Escape.exe" -hus-playtest-storage "%~dp0PlaytestSaves\%slot%"
