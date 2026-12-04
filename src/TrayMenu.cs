using System;
using System.Drawing;
using System.Windows.Forms;

namespace TransparentWindow
{
    /// <summary>托盘菜单依赖的动作回调，便于替换与测试。</summary>
    internal interface ITrayActions
    {
        bool HasTarget { get; }
        int CurrentPercent { get; }
        void ShowMain();
        void ShowSettings();
        void ApplyPercent(int percent);
        void RestoreAll();
        void Exit();
    }

    /// <summary>
    /// 构建托盘右键菜单。抽成独立类，既保证菜单结构稳定，也能被自动化测试直接验证。
    /// 菜单项：显示主界面 / 快捷键设置… / 设置透明度(100·75·50·25·1%) / 还原全部窗口 / 退出
    /// </summary>
    internal static class TrayMenu
    {
        public static readonly int[] Presets = new int[] { 100, 75, 50, 25, 1 };

        public const string TextShow = "显示主界面";
        public const string TextSettings = "快捷键设置…";
        public const string TextPreset = "设置透明度";
        public const string TextRestore = "还原全部窗口";
        public const string TextExit = "退出";

        public static ContextMenuStrip Build(ITrayActions actions, Font font)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            if (font != null) menu.Font = font;
            menu.Name = "trayMenu";

            ToolStripMenuItem show = new ToolStripMenuItem(TextShow);
            show.Name = "trayShow";
            show.Click += delegate { actions.ShowMain(); };
            menu.Items.Add(show);

            ToolStripMenuItem settings = new ToolStripMenuItem(TextSettings);
            settings.Name = "traySettings";
            settings.Click += delegate { actions.ShowSettings(); };
            menu.Items.Add(settings);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem preset = new ToolStripMenuItem(TextPreset);
            preset.Name = "trayPresets";
            foreach (int percent in Presets)
            {
                ToolStripMenuItem item = new ToolStripMenuItem(percent + "%");
                item.Name = "trayPreset" + percent;
                item.Tag = percent;
                int value = percent;
                item.Click += delegate { actions.ApplyPercent(value); };
                preset.DropDownItems.Add(item);
            }
            preset.DropDownOpening += delegate { RefreshPresetState(preset, actions); };
            menu.Items.Add(preset);

            ToolStripMenuItem restore = new ToolStripMenuItem(TextRestore);
            restore.Name = "trayRestoreAll";
            restore.Click += delegate { actions.RestoreAll(); };
            menu.Items.Add(restore);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exit = new ToolStripMenuItem(TextExit);
            exit.Name = "trayExit";
            exit.Click += delegate { actions.Exit(); };
            menu.Items.Add(exit);

            return menu;
        }

        /// <summary>没有目标窗口时禁用预设项，并勾选当前透明度。</summary>
        public static void RefreshPresetState(ToolStripMenuItem preset, ITrayActions actions)
        {
            bool alive = actions.HasTarget;
            foreach (ToolStripItem item in preset.DropDownItems)
            {
                item.Enabled = alive;
                ToolStripMenuItem mi = item as ToolStripMenuItem;
                if (mi != null && mi.Tag is int)
                {
                    mi.Checked = alive && actions.CurrentPercent == (int)mi.Tag;
                }
            }
        }
    }
}
