@echo off
chcp 65001 >nul
cd /d "%~dp0"

:MENU
cls
echo.
echo ╔════════════════════════════════════════════════════════════════╗
echo ║           ARIZA TAKIP SISTEMI - BASLATICI                     ║
echo ╚════════════════════════════════════════════════════════════════╝
echo.
echo  [1] Hizli Baslat      - Derle ve uygulama sec (Debug)
echo  [2] Test Baslat       - Her iki uygulamayi ac (Debug)
echo  [3] Release Baslat    - Release derle ve her ikisini ac
echo  [4] Yeniden Baslat    - Kapat, derle, her ikisini ac (Debug)
echo  [5] Veritabani Olustur
echo  [6] Cikis
echo.
set /p choice=Secim (1-6): 

if "%choice%"=="1" goto HIZLI
if "%choice%"=="2" goto TEST
if "%choice%"=="3" goto RELEASE
if "%choice%"=="4" goto YENIDEN
if "%choice%"=="5" goto VERITABANI
if "%choice%"=="6" exit /b 0
goto MENU

:BUILD_DEBUG
echo.
echo [1/2] NuGet paketleri geri yukleniyor...
dotnet restore ArizaTakip.sln >nul 2>&1
if %errorlevel% neq 0 (
    echo HATA: NuGet geri yukleme basarisiz!
    pause
    exit /b 1
)
echo       Tamamlandi.
echo.
echo [2/2] Debug derlemesi yapiliyor...
dotnet build ArizaTakip.sln --configuration Debug --verbosity quiet
if %errorlevel% neq 0 (
    echo HATA: Derleme basarisiz!
    pause
    exit /b 1
)
echo       Derleme basarili.
exit /b 0

:BUILD_RELEASE
echo.
echo Release derlemesi yapiliyor...
dotnet build ArizaTakip.sln --configuration Release --verbosity quiet
if %errorlevel% neq 0 (
    echo HATA: Release derleme basarisiz!
    pause
    exit /b 1
)
echo       Release derleme basarili.
exit /b 0

:KILL_APPS
taskkill /F /IM PersonelApp.exe >nul 2>&1
taskkill /F /IM TeknikPanel.exe >nul 2>&1
timeout /t 1 /nobreak >nul
exit /b 0

:SHOW_LOGIN
echo.
echo ═══════════════════════════════════════
echo  Giris Bilgileri
echo ═══════════════════════════════════════
echo  TeknikPanel : admin / Admin123!
echo                teknisyen / Teknisyen123!
echo  PersonelApp : personel / Personel123!
echo.
echo  Veritabani  : %APPDATA%\ArizaTakip\ArizaTakip.db
echo ═══════════════════════════════════════
exit /b 0

:HIZLI
call :BUILD_DEBUG
if %errorlevel% neq 0 goto MENU

echo.
echo Hangi uygulamayi baslatmak istersiniz?
echo.
echo  [1] PersonelApp
echo  [2] TeknikPanel
echo  [3] Her ikisi
echo  [4] Geri
echo.
set /p appchoice=Secim (1-4): 

if "%appchoice%"=="1" (
    start "" "PersonelApp\bin\Debug\net8.0-windows\PersonelApp.exe"
    echo PersonelApp baslatildi.
) else if "%appchoice%"=="2" (
    start "" "TeknikPanel\bin\Debug\net8.0-windows\TeknikPanel.exe"
    echo TeknikPanel baslatildi.
) else if "%appchoice%"=="3" (
    start "" "PersonelApp\bin\Debug\net8.0-windows\PersonelApp.exe"
    timeout /t 2 /nobreak >nul
    start "" "TeknikPanel\bin\Debug\net8.0-windows\TeknikPanel.exe"
    echo Her iki uygulama baslatildi.
) else (
    goto MENU
)

call :SHOW_LOGIN
pause
goto MENU

:TEST
call :BUILD_DEBUG
if %errorlevel% neq 0 goto MENU

echo.
echo Uygulamalar baslatiliyor...
start "" "TeknikPanel\bin\Debug\net8.0-windows\TeknikPanel.exe"
timeout /t 2 /nobreak >nul
start "" "PersonelApp\bin\Debug\net8.0-windows\PersonelApp.exe"
echo Her iki uygulama baslatildi.

call :SHOW_LOGIN
pause
goto MENU

:RELEASE
call :KILL_APPS
call :BUILD_RELEASE
if %errorlevel% neq 0 goto MENU

echo.
set RELEASE_PERSONEL=PersonelApp\bin\Release\net8.0-windows\PersonelApp.exe
set RELEASE_TEKNIK=TeknikPanel\bin\Release\net8.0-windows\TeknikPanel.exe

if exist "%RELEASE_PERSONEL%" (
    start "PersonelApp - Release" "%RELEASE_PERSONEL%"
    echo PersonelApp (Release) baslatildi.
) else (
    echo HATA: %RELEASE_PERSONEL% bulunamadi!
)

if exist "%RELEASE_TEKNIK%" (
    start "TeknikPanel - Release" "%RELEASE_TEKNIK%"
    echo TeknikPanel (Release) baslatildi.
) else (
    echo HATA: %RELEASE_TEKNIK% bulunamadi!
)

call :SHOW_LOGIN
pause
goto MENU

:YENIDEN
call :KILL_APPS
echo Calisan uygulamalar kapatildi.
echo.
call :BUILD_DEBUG
if %errorlevel% neq 0 goto MENU

echo.
echo Uygulamalar yeniden baslatiliyor...
start "" "PersonelApp\bin\Debug\net8.0-windows\PersonelApp.exe"
timeout /t 2 /nobreak >nul
start "" "TeknikPanel\bin\Debug\net8.0-windows\TeknikPanel.exe"
echo Guncel surum baslatildi.

call :SHOW_LOGIN
pause
goto MENU

:VERITABANI
echo.
echo Veritabani sifirlaniyor ve yeniden olusturuluyor...
dotnet run --project UpdateDb\UpdateDb.csproj
echo.
echo Veritabani konumu: %APPDATA%\ArizaTakip\ArizaTakip.db
pause
goto MENU
