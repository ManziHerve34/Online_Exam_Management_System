@echo off
title Online Professional Exams Scheduling and Management System (ASP.NET Web Server)
cd /d "%~dp0"
echo ============================================================================
echo   Online Professional Exams Scheduling and Management System (Web App)
echo   Developer: Manzi Herve (ID: 24605) - DotNet Group A
echo   Database:  XAMPP MySQL (localhost:3306 / online_exams_db)
echo ============================================================================
echo.
echo Starting ASP.NET Core localhost web server on http://localhost:5050 ...
echo Your default web browser will open automatically.
echo Keep this window open while using the application. Press Ctrl+C to stop.
echo.
dotnet run --no-launch-profile
pause
