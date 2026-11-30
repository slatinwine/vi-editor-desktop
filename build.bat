@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
echo ============================================
echo   砼 · VI 编辑器  WebView2 本地版  构建脚本
echo ============================================
echo.

rem 1) 定位 dotnet
set "DOTNET="
where dotnet >nul 2>&1 && set "DOTNET=dotnet"
if not defined DOTNET if exist "%ProgramFiles%\dotnet\dotnet.exe" set "DOTNET=%ProgramFiles%\dotnet\dotnet.exe"
if not defined DOTNET if exist "%ProgramFiles(x86)%\dotnet\dotnet.exe" set "DOTNET=%ProgramFiles(x86)%\dotnet\dotnet.exe"

if not defined DOTNET (
  echo [!] 未找到 .NET SDK。
  echo     请先安装 .NET 8 SDK（https://dotnet.microsoft.com/download/dotnet/8.0 ^> Windows ^> .NET SDK），
  echo     或改用 build-vs.bat（需要 Visual Studio 2022 + .NET 8 工作负载）。
  echo.
  echo     不想安装任何东西？直接双击 run-edge-app.bat，
  echo     用系统 Edge 的 App 模式获得几乎相同的本地窗口体验。
  echo.
  pause
  exit /b 1
)

echo [*] 使用 dotnet: %DOTNET%
"%DOTNET%" --version
echo.

rem 2) 还原并发布（单文件 exe，Framework-Dependent，需要机器已有 WebView2 Runtime）
echo [*] 正在构建...
"%DOTNET%" publish ViEditorDesktop.csproj -c Release -r win-x64 --self-contained false ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None

if errorlevel 1 (
  echo.
  echo [!] 构建失败。请确认已安装 .NET 8 SDK 并能访问 NuGet。
  pause
  exit /b 1
)

echo.
echo [OK] 构建完成。
echo     输出目录: bin\Release\net8.0-windows\win-x64\publish\
echo     主程序:   砼VI编辑器.exe
echo     把 index.html 与 exe 放在同一目录即可运行。
echo.
pause
