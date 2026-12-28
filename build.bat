@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo Brak .NET SDK. Zainstaluj go poleceniem:
  echo   winget install Microsoft.DotNet.SDK.8
  echo a potem uruchom ten plik ponownie.
  pause
  exit /b 1
)

if not defined SL_REFERENCES set "SL_REFERENCES=%ProgramFiles(x86)%\Steam\steamapps\common\SCP Secret Laboratory Dedicated Server\SCPSL_Data\Managed"
if exist "%SL_REFERENCES%\LabApi.dll" goto build

echo Nie znaleziono serwera w domyslnym folderze Steam.
set /p "SL_REFERENCES=Wklej sciezke do folderu SCPSL_Data\Managed serwera: "
if exist "%SL_REFERENCES%\LabApi.dll" goto build
echo W tym folderze nie ma LabApi.dll.
pause
exit /b 1

:build
dotnet build ScpExpansion.csproj -c Release > build.log 2>&1
if errorlevel 1 (
  type build.log
  echo.
  echo Kompilacja nie powiodla sie. Wyslij zawartosc pliku build.log.
  pause
  exit /b 1
)

copy /y "bin\Release\net48\ScpExpansion.dll" "%~dp0ScpExpansion.dll" >nul
echo Gotowe: %~dp0ScpExpansion.dll
pause
