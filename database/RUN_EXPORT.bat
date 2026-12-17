@echo off
REM Exports the structure of NUTECH_EMPLOYEE_DB to a text file on the Desktop.
REM Read-only: it changes nothing in the database.
set OUT=%USERPROFILE%\Desktop\NUTECH_DB_EXPORT.txt
echo Exporting NUTECH_EMPLOYEE_DB structure...
sqlcmd -S localhost -d NUTECH_EMPLOYEE_DB -E -i "%~dp0export_nutech_db.sql" -o "%OUT%" -y 0 -s "|"
findstr /C:"=== END ===" "%OUT%" >nul 2>&1
if %errorlevel%==0 goto done
echo.
echo Windows login did not work. Trying the program's SQL login (user: admin).
echo Type the SQL password when asked (the same one the attendance program uses).
sqlcmd -S localhost -d NUTECH_EMPLOYEE_DB -U admin -i "%~dp0export_nutech_db.sql" -o "%OUT%" -y 0 -s "|"
:done
echo.
echo Finished. Upload this file to the Drive folder:
echo %OUT%
pause
