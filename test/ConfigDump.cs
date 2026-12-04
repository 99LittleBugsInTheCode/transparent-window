using System;
using System.Text;

namespace TransparentWindow
{
    /// <summary>以 --config 指定目录，打印实际生效的配置，验证读写链路。</summary>
    internal static class ConfigDump
    {
        private static int Main(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--config" && i + 1 < args.Length)
                {
                    AppConfig.ConfigDirectory = args[i + 1];
                }
            }

            AppConfig cfg = ConfigStore.Load();
            Console.WriteLine("CONFIG_DIR=" + AppConfig.ConfigDirectory);
            Console.WriteLine("CONFIG_PATH=" + AppConfig.ConfigPath + " exists=" + System.IO.File.Exists(AppConfig.ConfigPath));
            Console.WriteLine("STEP=" + cfg.Step);
            for (int k = 0; k < cfg.Actions.Count; k++)
            {
                HotkeyAction a = cfg.Actions[k];
                Console.WriteLine("ACTION" + k + "=" + a.Percent + "% [" + a.Describe() + "] enabled=" + a.Enabled +
                    " mods=" + a.Modifiers + " key=" + a.Key);
            }
            Console.WriteLine("PREV=" + HotkeyText.Format(cfg.Target.PrevModifiers, cfg.Target.PrevKey));
            Console.WriteLine("NEXT=" + HotkeyText.Format(cfg.Target.NextModifiers, cfg.Target.NextKey));
            Console.WriteLine("PICK=" + HotkeyText.Format(cfg.Target.PickModifiers, cfg.Target.PickKey));
            return 0;
        }
    }
}
