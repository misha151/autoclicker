using System;
using System.Globalization;
using System.IO;

namespace SimpleAutoClicker
{
    internal enum ClickButton
    {
        Left,
        Right
    }

    internal enum ClickMode
    {
        Hold,
        Toggle
    }

    internal sealed class Settings
    {
        public const int MinCps = 1;
        public const int MaxCps = 100;
        public const int MaxJitter = 20;

        public int Cps = 10;
        public int Jitter = 0;
        public ClickButton Button = ClickButton.Left;
        public ClickMode Mode = ClickMode.Hold;
        public int BindVk = 0x75;
        public int BindMods = 0;
        public bool Enabled = true;
        public bool HideOnClose = true;

        private static string FilePath
        {
            get
            {
                string root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(root, "SimpleAutoClicker", "settings.ini");
            }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (string line in File.ReadAllLines(FilePath))
                    {
                        int eq = line.IndexOf('=');
                        if (eq > 0)
                        {
                            s.Apply(line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim());
                        }
                    }
                }
            }
            catch
            {
            }
            s.Cps = Math.Max(MinCps, Math.Min(MaxCps, s.Cps));
            s.Jitter = Math.Max(0, Math.Min(MaxJitter, s.Jitter));
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, new string[]
                {
                    "cps=" + Cps.ToString(CultureInfo.InvariantCulture),
                    "jitter=" + Jitter.ToString(CultureInfo.InvariantCulture),
                    "button=" + Button,
                    "mode=" + Mode,
                    "bindvk=" + BindVk.ToString(CultureInfo.InvariantCulture),
                    "bindmods=" + BindMods.ToString(CultureInfo.InvariantCulture),
                    "enabled=" + (Enabled ? "1" : "0"),
                    "hideonclose=" + (HideOnClose ? "1" : "0")
                });
            }
            catch
            {
            }
        }

        private void Apply(string key, string value)
        {
            int number;
            ClickButton button;
            ClickMode mode;
            switch (key)
            {
                case "cps":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) Cps = number;
                    break;
                case "jitter":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) Jitter = number;
                    break;
                case "button":
                    if (Enum.TryParse(value, out button)) Button = button;
                    break;
                case "mode":
                    if (Enum.TryParse(value, out mode)) Mode = mode;
                    break;
                case "bindvk":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number) && number > 0) BindVk = number;
                    break;
                case "bindmods":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) BindMods = number;
                    break;
                case "enabled":
                    Enabled = value == "1";
                    break;
                case "hideonclose":
                    HideOnClose = value == "1";
                    break;
            }
        }
    }
}
