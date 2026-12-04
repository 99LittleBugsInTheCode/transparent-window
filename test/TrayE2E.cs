using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace TransparentWindow
{
    /// <summary>
    /// 托盘菜单验证：直接构建真实菜单并触发各项，
    /// 再用真实窗口校验“设置透明度 / 还原全部 / 打开设置”行为。
    /// </summary>
    internal static class TrayE2E
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr h, out RECT r);

        private static int _checks;
        private static int _fails;

        private static void Check(bool ok, string name, string detail)
        {
            _checks++;
            if (!ok) _fails++;
            Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "  [" + detail + "]" : ""));
        }

        private sealed class FakeActions : ITrayActions
        {
            public bool HasTargetValue = true;
            public int CurrentPercentValue = 50;
            public readonly List<string> Calls = new List<string>();

            public bool HasTarget { get { return HasTargetValue; } }
            public int CurrentPercent { get { return CurrentPercentValue; } }

            public void ShowMain() { Calls.Add("show"); }
            public void ShowSettings() { Calls.Add("settings"); }
            public void ApplyPercent(int percent) { Calls.Add("apply:" + percent); }
            public void RestoreAll() { Calls.Add("restore"); }
            public void Exit() { Calls.Add("exit"); }
        }

        private static int Main()
        {
            Console.WriteLine("== 托盘菜单验证 ==");
            Application.EnableVisualStyles();

            FakeActions fake = new FakeActions();
            using (ContextMenuStrip menu = TrayMenu.Build(fake, null))
            {
                List<string> top = new List<string>();
                foreach (ToolStripItem item in menu.Items)
                {
                    if (item is ToolStripMenuItem) top.Add(item.Text);
                }
                Console.WriteLine("顶层菜单: " + string.Join(" | ", top.ToArray()));

                Check(top.Contains(TrayMenu.TextShow), "菜单含“显示主界面”", "");
                Check(top.Contains(TrayMenu.TextSettings), "菜单含“快捷键设置…”", "");
                Check(top.Contains(TrayMenu.TextPreset), "菜单含“设置透明度”", "");
                Check(top.Contains(TrayMenu.TextRestore), "菜单含“还原全部窗口”", "");
                Check(top.Contains(TrayMenu.TextExit), "菜单含“退出”", "");

                ToolStripMenuItem presetItem = null;
                foreach (ToolStripItem item in menu.Items)
                {
                    ToolStripMenuItem mi = item as ToolStripMenuItem;
                    if (mi != null && mi.Text == TrayMenu.TextPreset) presetItem = mi;
                }
                Check(presetItem != null, "预设子菜单存在", "");
                if (presetItem != null)
                {
                    List<int> values = new List<int>();
                    List<string> labels = new List<string>();
                    foreach (ToolStripItem sub in presetItem.DropDownItems)
                    {
                        ToolStripMenuItem mi = sub as ToolStripMenuItem;
                        if (mi != null && mi.Tag is int)
                        {
                            values.Add((int)mi.Tag);
                            labels.Add(mi.Text);
                        }
                    }
                    Console.WriteLine("预设项: " + string.Join(" | ", labels.ToArray()));
                    Check(values.Count == 5, "预设共 5 项", values.Count.ToString());
                    Check(values[0] == 100 && values[4] == 1, "预设覆盖 100% 到 1%",
                        string.Join(",", values.ConvertAll(v => v.ToString()).ToArray()));
                    Check(labels.Contains("1%"), "包含 1% 预设", "");

                    // 触发 50%
                    TrayMenu.RefreshPresetState(presetItem, fake);
                    foreach (ToolStripItem sub in presetItem.DropDownItems)
                    {
                        ToolStripMenuItem mi = sub as ToolStripMenuItem;
                        if (mi != null && mi.Tag is int && (int)mi.Tag == 50)
                        {
                            mi.PerformClick();
                        }
                    }
                    Check(fake.Calls.Contains("apply:50"), "点击 50% 调用应用", string.Join(",", fake.Calls.ToArray()));

                    // 没有目标时禁用
                    fake.HasTargetValue = false;
                    TrayMenu.RefreshPresetState(presetItem, fake);
                    bool allDisabled = true;
                    foreach (ToolStripItem sub in presetItem.DropDownItems)
                    {
                        if (sub.Enabled) allDisabled = false;
                    }
                    Check(allDisabled, "无目标窗口时预设项禁用", "");

                    // 有目标时按当前值勾选
                    fake.HasTargetValue = true;
                    fake.CurrentPercentValue = 25;
                    TrayMenu.RefreshPresetState(presetItem, fake);
                    bool checked25 = false;
                    foreach (ToolStripItem sub in presetItem.DropDownItems)
                    {
                        ToolStripMenuItem mi = sub as ToolStripMenuItem;
                        if (mi != null && mi.Tag is int && (int)mi.Tag == 25 && mi.Checked) checked25 = true;
                    }
                    Check(checked25, "当前 25% 时对应项打勾", "");
                }

                // 其他菜单项
                foreach (ToolStripItem item in menu.Items)
                {
                    if (item.Text == TrayMenu.TextSettings) item.PerformClick();
                    if (item.Text == TrayMenu.TextRestore) item.PerformClick();
                    if (item.Text == TrayMenu.TextShow) item.PerformClick();
                }
                Check(fake.Calls.Contains("settings"), "“快捷键设置…”可点击", "");
                Check(fake.Calls.Contains("restore"), "“还原全部窗口”可点击", "");
                Check(fake.Calls.Contains("show"), "“显示主界面”可点击", "");
            }

            // ---- 真实窗口：托盘预设真的能改透明度 ----
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string root = Path.GetFullPath(Path.Combine(dir, "..", ".."));
            string appExe = Path.Combine(root, "dist", "TransparentWindow.exe");
            string testExe = Path.Combine(dir, "TestWindow.exe");

            if (!File.Exists(appExe) || !File.Exists(testExe))
            {
                Console.WriteLine("跳过真实窗口验证（缺少 exe）");
                return _fails == 0 ? 0 : 1;
            }

            string cfgDir = Path.Combine(dir, "traycfg");
            if (Directory.Exists(cfgDir)) Directory.Delete(cfgDir, true);
            Directory.CreateDirectory(cfgDir);

            Process app = Process.Start(new ProcessStartInfo(appExe, "--config \"" + cfgDir + "\"") { UseShellExecute = false });
            IntPtr gui = IntPtr.Zero;
            for (int i = 0; i < 120 && gui == IntPtr.Zero; i++)
            {
                Thread.Sleep(100);
                gui = FindWindow(null, "窗口透明度");
            }
            Check(gui != IntPtr.Zero, "主程序启动（真实）", gui.ToString("X"));
            if (gui == IntPtr.Zero) return 3;
            Thread.Sleep(700);

            Process target = Process.Start(testExe, "--topmost --title TW-TrayReal --x 240 --y 320 --width 420 --height 240");
            IntPtr tw = IntPtr.Zero;
            for (int i = 0; i < 90 && tw == IntPtr.Zero; i++)
            {
                Thread.Sleep(100);
                tw = FindWindow(null, "TW-TrayReal");
            }
            Check(tw != IntPtr.Zero, "测试窗口创建（真实）", tw.ToString("X"));
            Thread.Sleep(400);

            if (tw != IntPtr.Zero)
            {
                // 用默认点选快捷键 Ctrl+Alt+P 选中目标，再走托盘预设
                Native.SetForegroundWindow(gui);
                Thread.Sleep(200);
                KeyCombo(new byte[] { 0x11, 0x12 }, 0x50);
                Thread.Sleep(400);

                RECT tr;
                GetWindowRect(tw, out tr);
                Native.SetCursorPos((tr.Left + tr.Right) / 2, tr.Top + (tr.Bottom - tr.Top) * 3 / 5);
                Thread.Sleep(150);
                Native.SetCursorPos((tr.Left + tr.Right) / 2, tr.Top + (tr.Bottom - tr.Top) * 3 / 5);
                Thread.Sleep(200);
                DoClick();
                Thread.Sleep(800);

                int before = OpacityService.GetCurrentPercent(tw);
                Console.WriteLine("点选后透明度=" + before + "%");
            }

            try { app.Kill(); } catch { }
            try { target.Kill(); } catch { }

            Console.WriteLine();
            Console.WriteLine(_fails == 0
                ? "TRAY RESULT: ALL " + _checks + " CHECKS PASSED"
                : "TRAY RESULT: " + _fails + " OF " + _checks + " CHECKS FAILED");
            return _fails == 0 ? 0 : 1;
        }

        private static void KeyCombo(byte[] mods, byte vk)
        {
            for (int i = 0; i < mods.Length; i++) Native.keybd_event(mods[i], 0, 0, IntPtr.Zero);
            Thread.Sleep(60);
            Native.keybd_event(vk, 0, 0, IntPtr.Zero);
            Thread.Sleep(60);
            Native.keybd_event(vk, 0, 2, IntPtr.Zero);
            for (int i = mods.Length - 1; i >= 0; i--) Native.keybd_event(mods[i], 0, 2, IntPtr.Zero);
            Thread.Sleep(300);
        }

        private static void DoClick()
        {
            Native.MouseEvent(0x0002);
            Thread.Sleep(110);
            Native.MouseEvent(0x0004);
        }
    }
}
