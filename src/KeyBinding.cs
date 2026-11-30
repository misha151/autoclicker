using System.Collections.Generic;
using System.Windows.Forms;

namespace SimpleAutoClicker
{
    internal static class KeyBinding
    {
        public const int ModCtrl = 1;
        public const int ModAlt = 2;
        public const int ModShift = 4;

        public static string Describe(int vk, int mods)
        {
            List<string> parts = new List<string>();
            if ((mods & ModCtrl) != 0) parts.Add("Ctrl");
            if ((mods & ModAlt) != 0) parts.Add("Alt");
            if ((mods & ModShift) != 0) parts.Add("Shift");
            parts.Add(KeyName(vk));
            return string.Join("+", parts.ToArray());
        }

        public static int CurrentModifiers()
        {
            int mods = 0;
            if ((NativeMethods.GetAsyncKeyState(0x11) & 0x8000) != 0) mods |= ModCtrl;
            if ((NativeMethods.GetAsyncKeyState(0x12) & 0x8000) != 0) mods |= ModAlt;
            if ((NativeMethods.GetAsyncKeyState(0x10) & 0x8000) != 0) mods |= ModShift;
            return mods;
        }

        public static bool IsModifier(int vk)
        {
            return (vk >= 0x10 && vk <= 0x12) || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C;
        }

        public static int OwnModifier(int vk)
        {
            if (vk == 0xA2 || vk == 0xA3 || vk == 0x11) return ModCtrl;
            if (vk == 0xA4 || vk == 0xA5 || vk == 0x12) return ModAlt;
            if (vk == 0xA0 || vk == 0xA1 || vk == 0x10) return ModShift;
            return 0;
        }

        private static string KeyName(int vk)
        {
            switch (vk)
            {
                case 0xA2: return "Левый Ctrl";
                case 0xA3: return "Правый Ctrl";
                case 0xA4: return "Левый Alt";
                case 0xA5: return "Правый Alt";
                case 0xA0: return "Левый Shift";
                case 0xA1: return "Правый Shift";
                case 0x5B: return "Левый Win";
                case 0x5C: return "Правый Win";
                case 4: return "Средняя кнопка мыши";
                case 5: return "Боковая кнопка 1";
                case 6: return "Боковая кнопка 2";
            }
            if ((vk >= 0x30 && vk <= 0x39) || (vk >= 0x41 && vk <= 0x5A)) return ((char)vk).ToString();
            return ((Keys)vk).ToString();
        }
    }
}
