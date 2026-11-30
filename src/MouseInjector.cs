using System;
using System.Runtime.InteropServices;

namespace SimpleAutoClicker
{
    internal sealed class MouseInjector
    {
        private readonly NativeMethods.INPUT[] left = Build(NativeMethods.MOUSEEVENTF_LEFTDOWN, NativeMethods.MOUSEEVENTF_LEFTUP);
        private readonly NativeMethods.INPUT[] right = Build(NativeMethods.MOUSEEVENTF_RIGHTDOWN, NativeMethods.MOUSEEVENTF_RIGHTUP);
        private readonly int size = Marshal.SizeOf(typeof(NativeMethods.INPUT));

        public void Click(ClickButton button)
        {
            NativeMethods.SendInput(2, button == ClickButton.Left ? left : right, size);
        }

        private static NativeMethods.INPUT[] Build(uint down, uint up)
        {
            NativeMethods.INPUT[] pair = new NativeMethods.INPUT[2];
            pair[0].type = NativeMethods.INPUT_MOUSE;
            pair[0].u.mi.dwFlags = down;
            pair[1].type = NativeMethods.INPUT_MOUSE;
            pair[1].u.mi.dwFlags = up;
            return pair;
        }
    }
}
