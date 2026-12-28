@echo off
cd /d "%~dp0"
py -m pip install -r requirements.txt pyinstaller
py -m PyInstaller --noconfirm --onefile --windowed --name FURY-OPTIMIZER src\fury_optimizer.py
echo.
echo EXE output: dist\FURY-OPTIMIZER.exe
pause
