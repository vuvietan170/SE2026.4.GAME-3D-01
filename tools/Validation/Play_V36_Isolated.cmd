@echo off
setlocal
cd /d "%~dp0"
echo HUS Escape V36
echo 1. New Game - cinematic 17:30, 18:30 va 00:00
echo 2. LAB - sau cinematic
echo 3. T3 - ma nu cuoi hanh lang
echo 4. A102 - can phong vong lai
echo 5. T3 - canh bi bat va Game Over
echo 6. Campus - bao ve, cho va vat che
choice /c 123456 /n /m "Chon muc: "
if errorlevel 255 exit /b
if errorlevel 6 (set "slot=Campus") else if errorlevel 5 (set "slot=Caught") else if errorlevel 4 (set "slot=Classroom") else if errorlevel 3 (set "slot=Ghost") else if errorlevel 2 (set "slot=Wake") else if errorlevel 1 (set "slot=New") else (exit /b)
if not exist "%~dp0PlaytestSaves\%slot%\." md "%~dp0PlaytestSaves\%slot%"
echo Muc 1 chon Bat dau. Muc 6 chon Tiep tuc - Campus. Muc 2-5 chon Tiep tuc - Floor01.
if "%slot%"=="Ghost" echo Di thang vai buoc va nhin ve cuoi hanh lang.
start "" "%~dp0HUS_Escape.exe" -hus-playtest-storage "%~dp0PlaytestSaves\%slot%"
