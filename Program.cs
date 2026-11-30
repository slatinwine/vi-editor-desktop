using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ViEditorDesktop
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args));
        }
    }

    /// <summary>
    /// WebView2 壳：把本地 index.html 当作离线桌面应用运行。
    /// 页面 → 壳 : {type:'ready'} / {type:'save',name,content} / {type:'openDialog'} / {type:'dirty',value}
    /// 壳 → 页面 : {type:'open',name,content} / {type:'saved',path} / {type:'saveError',message}
    /// </summary>
    sealed class MainForm : Form
    {
        readonly WebView2 web;
        readonly string appDir;
        string pendingOpenPath;
        bool docDirty = false;

        public MainForm(string[] args)
        {
            appDir = AppContext.BaseDirectory;
            Text = "砼 · VI 编辑器";
            Width = 1320; Height = 860;
            MinimumSize = new System.Drawing.Size(900, 620);
            StartPosition = FormStartPosition.CenterScreen;

            web = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = System.Drawing.Color.FromArgb(0xB3, 0xB0, 0xAA)
            };
            Controls.Add(web);
            BuildMenu();
            LoadWindowSettings();

            if (args.Length > 0 && File.Exists(args[0])) pendingOpenPath = args[0];

            web.WebMessageReceived += Web_WebMessageReceived;
            _ = InitializeAsync();

            FormClosing += MainForm_FormClosing;
            AllowDrop = true;
            DragEnter += (s, e) => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy : DragDropEffects.None;
            DragDrop += (s, e) =>
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0) OpenPath(files[0]);
            };
        }

        void BuildMenu()
        {
            var menu = new MenuStrip();

            var mFile = new ToolStripMenuItem("文件(&F)");
            AddItem(mFile, "新建(&N)", (s, e) => Eval("newDoc()"), Keys.Control | Keys.N);
            AddItem(mFile, "打开工程…(&O)", (s, e) => OpenDialog(), Keys.Control | Keys.O);
            AddItem(mFile, "保存工程…(&S)", (s, e) => Eval("saveJson()"), Keys.Control | Keys.S);
            mFile.DropDownItems.Add(new ToolStripSeparator());
            AddItem(mFile, "导出 SVG", (s, e) => Eval("exportSvg()"), Keys.None);
            AddItem(mFile, "导出 PNG", (s, e) => Eval("exportPng()"), Keys.None);
            mFile.DropDownItems.Add(new ToolStripSeparator());
            AddItem(mFile, "退出(&X)", (s, e) => Close(), Keys.None);
            menu.Items.Add(mFile);

            var mRun = new ToolStripMenuItem("运行(&R)");
            AddItem(mRun, "运行(&F5)", (s, e) => Eval("runProgram()"), Keys.F5);
            AddItem(mRun, "错误检查", (s, e) => Eval("showErrList(lastIssues.errs.concat(lastIssues.warns))"), Keys.None);
            menu.Items.Add(mRun);

            var mView = new ToolStripMenuItem("视图(&V)");
            AddItem(mView, "适配全部", (s, e) => Eval("fitView()"), Keys.None);
            AddItem(mView, "复位缩放", (s, e) => Eval("view.k=1;renderScene()"), Keys.None);
            AddItem(mView, "载入示例", (s, e) => Eval("loadDemo()"), Keys.None);
            menu.Items.Add(mView);

            var mHelp = new ToolStripMenuItem("帮助(&H)");
            AddItem(mHelp, "使用说明", (s, e) => Eval("showHelp()"), Keys.None);
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            AddItem(mHelp, "关于", (s, e) => MessageBox.Show(
                "砼 · VI 编辑器 1.0\n清水混凝土风的 LabVIEW 数据流图编辑器\nWebView2 本地桌面版 · 离线运行、数据不出本机",
                "关于", MessageBoxButtons.OK, MessageBoxIcon.Information), Keys.None);
            menu.Items.Add(mHelp);

            Controls.Add(menu);
            menu.Dock = DockStyle.Top;
        }

        static void AddItem(ToolStripMenuItem parent, string text, EventHandler handler, Keys shortcut)
        {
            var item = new ToolStripMenuItem(text, null, handler);
            if (shortcut != Keys.None) item.ShortcutKeys = shortcut;
            parent.DropDownItems.Add(item);
        }

        void Eval(string script)
        {
            if (web.CoreWebView2 != null) _ = web.CoreWebView2.ExecuteScriptAsync(script);
        }

        async System.Threading.Tasks.Task InitializeAsync()
        {
            var env = await CoreWebView2Environment.CreateAsync(userDataFolder:
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TongVI", "WebView2Data"));
            await web.EnsureCoreWebView2Async(env);

            // 虚拟主机名映射：origin 稳定（localStorage 持久），规避 file:// 限制
            web.CoreWebView2.SetVirtualHostNameToFolderMapping("tongvi.local", appDir, CoreWebView2HostResourceAccessKind.Allow);
            web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
            web.CoreWebView2.Settings.IsZoomControlEnabled = false;
            web.Source = new Uri("https://tongvi.local/index.html");
        }

        void Web_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            JsonDocument doc;
            try { doc = JsonDocument.Parse(e.WebMessageAsJson); }
            catch { return; }
            using (doc)
            {
                var root = doc.RootElement;
                if (!root.TryGetProperty("type", out var t)) return;
                switch (t.GetString())
                {
                    case "ready":
                        if (!string.IsNullOrEmpty(pendingOpenPath))
                        {
                            var p = pendingOpenPath; pendingOpenPath = null; OpenPath(p);
                        }
                        break;
                    case "save":
                        DoSave(GetStr(root, "name"), GetStr(root, "content"));
                        break;
                    case "openDialog":
                        OpenDialog();
                        break;
                    case "dirty":
                        docDirty = root.TryGetProperty("value", out var v) && v.GetBoolean();
                        Text = "砼 · VI 编辑器" + (docDirty ? " ●" : "");
                        break;
                }
            }
        }

        static string GetStr(JsonElement root, string name) =>
            root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        void DoSave(string suggestedName, string content)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "VI 工程 (*.vidoc.json)|*.vidoc.json|JSON 文件 (*.json)|*.json";
                dlg.FileName = string.IsNullOrEmpty(suggestedName) ? "未命名工程.vidoc.json" : suggestedName;
                dlg.DefaultExt = "vidoc.json";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, content ?? "", new UTF8Encoding(false));
                    docDirty = false;
                    Text = "砼 · VI 编辑器";
                    Send(new { type = "saved", path = dlg.FileName });
                }
                catch (Exception ex)
                {
                    Send(new { type = "saveError", message = ex.Message });
                }
            }
        }

        void OpenDialog()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "VI 工程 / LabVIEW VI (*.vidoc.json;*.vi;*.json)|*.vidoc.json;*.vi;*.json|所有文件 (*.*)|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                OpenPath(dlg.FileName);
            }
        }

        void OpenPath(string path)
        {
            try
            {
                string text = File.ReadAllText(path, Encoding.UTF8);
                Send(new { type = "open", name = Path.GetFileName(path), content = text });
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开文件失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void Send(object obj)
        {
            if (web.CoreWebView2 == null) return;
            string json = JsonSerializer.Serialize(obj);
            web.CoreWebView2.PostWebMessageAsJson(json);
        }

        void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (docDirty)
            {
                var r = MessageBox.Show("当前工程有未保存的改动，确定要退出吗？", "未保存的改动",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) { e.Cancel = true; return; }
            }
            SaveWindowSettings();
        }

        void LoadWindowSettings()
        {
            try
            {
                var p = Path.Combine(appDir, "window.settings");
                if (!File.Exists(p)) return;
                var a = File.ReadAllText(p).Split('|');
                if (a.Length == 4)
                {
                    int x = int.Parse(a[0]), y = int.Parse(a[1]), w = int.Parse(a[2]), h = int.Parse(a[3]);
                    if (w > 400 && h > 300)
                    {
                        StartPosition = FormStartPosition.Manual;
                        Bounds = new System.Drawing.Rectangle(x, y, w, h);
                    }
                }
            }
            catch { }
        }

        void SaveWindowSettings()
        {
            try
            {
                var b = Bounds;
                File.WriteAllText(Path.Combine(appDir, "window.settings"), $"{b.X}|{b.Y}|{b.Width}|{b.Height}");
            }
            catch { }
        }
    }
}
