@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

echo ============================================
echo   砼 · VI 编辑器 —— 免编译本地窗口版
echo   （使用系统 Edge 的 App 模式，无需 .NET / VS）
echo ============================================
echo.

set "EDGE="
if exist "%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe" set "EDGE=%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe"
if not defined EDGE if exist "%ProgramFiles%\Microsoft\Edge\Application\msedge.exe" set "EDGE=%ProgramFiles%\Microsoft\Edge\Application\msedge.exe"
if not defined EDGE (
  echo [!] 未找到 Microsoft Edge。请安装 Edge 或使用 build.bat 编译 WebView2 版。
  pause
  exit /b 1
)

rem 用独立用户数据目录，避免污染日常浏览器；App 模式得到无地址栏的独立窗口
set "PROFILE=%LOCALAPPDATA%\TongVI\EdgeAppProfile"
if not exist "%PROFILE%" mkdir "%PROFILE%"

set "URL=%~dp0index.html"

echo [*] 启动中: 本地独立窗口
start "" "%EDGE%" ^
  --app="file:///%URL:\=/%" ^
  --user-data-dir="%PROFILE%" ^
  --window-size=1320,860 ^
  --disable-features=Translate ^
  --no-first-run --no-default-browser-check

echo [OK] 已启动。关闭窗口即可退出。
echo.
timeout /t 3 >nul
