# 砼 · VI 编辑器 —— WebView2 本地桌面版

把 [vi-editor](https://github.com/slatinwine/vi-editor) 的单文件网页版包装成**离线桌面应用**：原生菜单、原生打开/保存对话框、拖放工程文件、命令行传参打开、窗口位置记忆，数据全程不出本机。

## 三种运行方式（按推荐顺序）

### ① 免编译，立刻用：Edge App 模式
双击 `run-edge-app.bat`。

- 零依赖，只要系统有 Microsoft Edge（Win10/11 自带）。
- 得到无地址栏的独立窗口，体验接近原生应用。
- 保存/打开走浏览器默认下载与文件选择框（页面已内置该降级路径）。
- 独立用户数据目录 `%LOCALAPPDATA%\TongVI\EdgeAppProfile`，不污染日常浏览器。

### ② 真正的 WebView2 桌面程序（推荐长期用）
先装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)，再双击 `build.bat`。

- 构建脚本自动探测 `dotnet`，`publish` 出单文件 `砼VI编辑器.exe`。
- Framework-Dependent：不打包 .NET 运行时，体积小巧；依赖系统已装的 WebView2 Runtime（Win11 及多数 Win10 已内置）。
- 也可用 Visual Studio 2022 打开 `ViEditorDesktop.csproj`，按 F5 直接调试。

产物在 `bin\Release\net8.0-windows\win-x64\publish\`，确保 `砼VI编辑器.exe` 与 `index.html` 同目录。

### ③ 命令行 / 拖拽打开
```
砼VI编辑器.exe  "D:\工程\某个工程.vidoc.json"
```
或把 `.vidoc.json` 文件直接拖到窗口上，即可载入。

## 页面 ↔ 壳 的消息协议

页面通过 `window.chrome.webview.postMessage` 与宿主通信；`isHosted()` 检测宿主是否存在，不存在时自动降级到纯浏览器行为（下载 / `<input type=file>`）。同一份 `index.html` 因此既能跑在 GitHub Pages，也能跑在 WebView2 壳里。

| 方向 | 消息 | 说明 |
| :--- | :--- | :--- |
| 页面 → 壳 | `ready` | 页面就绪，壳可下发命令行传入的待打开工程 |
| 页面 → 壳 | `save {name,content}` | 请求原生“另存为”，写 `.vidoc.json` |
| 页面 → 壳 | `openDialog` | 请求原生“打开”对话框 |
| 页面 → 壳 | `dirty {value}` | 未保存状态变化，用于标题/退出确认 |
| 壳 → 页面 | `open {name,content}` | 载入工程文本 |
| 壳 → 页面 | `saved {path}` / `saveError {message}` | 保存结果 |

## 相对原网页版的打磨点

- **未保存改动标记**：状态栏 `● 未保存` + 标题栏 `●`，退出时原生确认。
- **框选多选**：空白处拖拽框选节点，Shift 追加；`Ctrl+A` 全选。
- **`F5` 运行**：无需鼠标点运行按钮。
- **WebView2 宿主桥接**：原生保存/打开、命令行与拖拽载入，且对纯浏览器完全兼容降级。
- **桌面集成**：原生菜单、窗口位置记忆、拖放文件、高 DPI。

## 边界

与网页版一致：`.vi` 是 NI 专有格式，本工具只读解析其文本线索，**不能写回 `.vi`**；可编辑工程以 `.vidoc.json` 承载。LabVIEW 是 National Instruments 商标，本项目与 NI 无关，仅用于教学与草图。
