using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TransparentWindow
{
    /// <summary>设置文件与配置模型的单元/往返测试。</summary>
    internal static class ConfigProbe
    {
        private static int _checks;
        private static int _fails;

        private static void Check(bool ok, string name, string detail)
        {
            _checks++;
            if (!ok) _fails++;
            Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "  [" + detail + "]" : ""));
        }

        private static int Main(string[] args)
        {
            Console.WriteLine("== Config / hotkey model probe ==");

            AppConfig def = AppConfig.CreateDefault();
            Check(def.Actions.Count == 3, "默认有 3 条透明度快捷键", def.Actions.Count.ToString());
            Check(AppConfig.CreateDefault().Actions[0].Percent == 100, "默认第一条为 100%", def.Actions[0].Percent.ToString());
            Check(def.Target.PrevKey == Native.VK_LEFT, "默认上个窗口为 Ctrl+Alt+←", HotkeyText.Format(def.Target.PrevModifiers, def.Target.PrevKey));
            Check(def.Target.NextKey == Native.VK_RIGHT, "默认下个窗口为 Ctrl+Alt+→", HotkeyText.Format(def.Target.NextModifiers, def.Target.NextKey));
            Check(def.Target.PickKey == Native.VK_P, "默认点选为 Ctrl+Alt+P", HotkeyText.Format(def.Target.PickModifiers, def.Target.PickKey));

            Check(HotkeyText.Format(Native.MOD_CONTROL | Native.MOD_ALT, Native.VK_P) == "Ctrl+Alt+P",
                "快捷键文本格式", HotkeyText.Format(Native.MOD_CONTROL | Native.MOD_ALT, Native.VK_P));
            Check(HotkeyText.Format(Native.MOD_CONTROL | Native.MOD_SHIFT, 0x31) == "Ctrl+Shift+1",
                "数字键文本", HotkeyText.Format(Native.MOD_CONTROL | Native.MOD_SHIFT, 0x31));
            Check(HotkeyText.Format(Native.MOD_WIN | Native.MOD_ALT, 0x70) == "Alt+Win+F1",
                "功能键文本（固定 Ctrl+Alt+Shift+Win 顺序）", HotkeyText.Format(Native.MOD_WIN | Native.MOD_ALT, 0x70));
            Check(!new HotkeyAction().HasHotkey, "未设置按键时不认为有效", "");

            // 往返保存/读取
            AppConfig cfg = AppConfig.CreateDefault();
            string custom = "RoundTrip-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            cfg.Actions.Add(new HotkeyAction());
            HotkeyAction extra = cfg.Actions[cfg.Actions.Count - 1];
            extra.Percent = 10;
            extra.Modifiers = Native.MOD_CONTROL | Native.MOD_SHIFT;
            extra.Key = 0x31;
            extra.Enabled = true;

            cfg.Step = 7;
            cfg.Target.PickModifiers = Native.MOD_CONTROL | Native.MOD_ALT;
            cfg.Target.PickKey = 0x4A;

            string text = string.Empty;
            bool saved = ConfigStore.Save(cfg);
            Check(saved, "配置可写入 settings.ini", AppConfig.ConfigPath);
            Check(File.Exists(AppConfig.ConfigPath), "配置文件存在", AppConfig.ConfigPath);

            AppConfig loaded = ConfigStore.Load();
            Check(loaded.Step == 7, "步进保存后读回", loaded.Step.ToString());
            Check(loaded.Actions.Count == cfg.Actions.Count, "快捷键条数一致",
                loaded.Actions.Count + "/" + cfg.Actions.Count);

            bool found10 = false;
            foreach (HotkeyAction a in loaded.Actions)
            {
                if (a.Percent == 10 && a.Key == 0x31 && a.Modifiers == (Native.MOD_CONTROL | Native.MOD_SHIFT))
                {
                    found10 = true;
                }
            }
            Check(found10, "自定义 10% / Ctrl+Shift+1 读回正确", "");
            Check(loaded.Target.PickKey == 0x4A, "目标窗口快捷键读回正确",
                HotkeyText.Format(loaded.Target.PickModifiers, loaded.Target.PickKey));

            text = File.ReadAllText(AppConfig.ConfigPath, Encoding.UTF8);
            Check(text.Contains("action3=10,"), "文件内容包含 action3 行", "");

            // 容错：损坏文件回落到默认
            try
            {
                File.WriteAllText(AppConfig.ConfigPath, "garbage line without equals\n[actions]\naction0=abc", Encoding.UTF8);
                AppConfig broken = ConfigStore.Load();
                Check(broken.Actions.Count == 3, "损坏文件回落到默认配置", broken.Actions.Count.ToString());
            }
            catch (Exception ex)
            {
                Check(false, "损坏文件回落到默认配置", ex.GetType().Name);
            }

            try
            {
                if (File.Exists(AppConfig.ConfigPath)) File.Delete(AppConfig.ConfigPath);
                AppConfig missing = ConfigStore.Load();
                Check(missing.Actions.Count == 3, "文件不存在时使用默认配置", missing.Actions.Count.ToString());
            }
            catch (Exception ex)
            {
                Check(false, "文件不存在时使用默认配置", ex.GetType().Name);
            }

            Console.WriteLine();
            Console.WriteLine(_fails == 0
                ? "CONFIG RESULT: ALL " + _checks + " CHECKS PASSED"
                : "CONFIG RESULT: " + _fails + " OF " + _checks + " CHECKS FAILED");
            return _fails == 0 ? 0 : 1;
        }
    }
}
