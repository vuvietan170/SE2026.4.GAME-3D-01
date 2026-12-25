@echo off
setlocal
cd /d "%~dp0"
echo HUS Escape V37
echo 1. New Game - xem mo dau hoac bo qua bang Esc
echo 2. T3 - ma nu cuoi hanh lang
echo 3. A102 - bong den trong lop
echo 4. Tang 3 - thuc the truy duoi
echo 5. Campus - bai xe va AI
echo 6. T3 - canh bi bat va Game Over
choice /c 123456 /n /m "Chon muc: "
if errorlevel 255 exit /b
if errorlevel 6 (set "slot=Caught") else if errorlevel 5 (set "slot=Campus") else if errorlevel 4 (set "slot=Hunt") else if errorlevel 3 (set "slot=Classroom") else if errorlevel 2 (set "slot=Ghost") else if errorlevel 1 (set "slot=New") else (exit /b)
if not exist "%~dp0PlaytestSaves\%slot%\." md "%~dp0PlaytestSaves\%slot%"
echo Muc 1 chon Bat dau. Muc 5 chon Tiep tuc - Campus. Cac muc con lai chon Tiep tuc - Floor01.
if "%slot%"=="Ghost" echo Di thang vai buoc va nhin ve cuoi hanh lang.
if "%slot%"=="Hunt" echo Dung cach cau dao vai buoc va quay lai nhin hanh lang.
start "" "%~dp0HUS_Escape.exe" -hus-playtest-storage "%~dp0PlaytestSaves\%slot%"
