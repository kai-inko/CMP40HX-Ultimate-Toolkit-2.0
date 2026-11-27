@echo off
rem Builds the portable folder: dist\CMP40HX-Toolkit\CMP40HX-Toolkit.exe
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [!] Khong tim thay lenh "dotnet". Hay cai .NET SDK truoc.
    exit /b 1
)

dotnet build "src\Cmp40Hx.App\Cmp40Hx.App.csproj" -c Release -o "dist\CMP40HX-Toolkit" --nologo
if errorlevel 1 (
    echo.
    echo [!] BUILD THAT BAI.
    exit /b 1
)

del /q "dist\CMP40HX-Toolkit\*.pdb" 2>nul
echo.
echo Xong: dist\CMP40HX-Toolkit\CMP40HX-Toolkit.exe
exit /b 0
