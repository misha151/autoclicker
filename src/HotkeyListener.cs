using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace SimpleAutoClicker
{
    internal sealed class HotkeyListener : IDisposable
    {
        private const int VkEscape = 0x1B;

        private readonly Settings settings;
        private readonly ClickEngine engine;
        private readonly NativeMethods.HookProc keyboardProc;
        private readonly NativeMethods.HookProc mouseProc;
        private readonly ManualResetEvent ready = new ManualResetEvent(false);
        private readonly Thread thread;
        private uint threadId;
        private IntPtr keyboardHook;
        private IntPtr mouseHook;
        private volatile bool held;
        private volatile bool capturing;
        private int pendingModifier;

        public event Action Captured;
        public event Action CaptureCancelled;

        public HotkeyListener(Settings settings, ClickEngine engine)
        {
            this.settings = settings;
            this.engine = engine;
            keyboardProc = OnKeyboard;
            mouseProc = OnMouse;
            thread = new Thread(Run, 256 * 1024);
            thread.IsBackground = true;
            thread.Name = "HotkeyListener";
            thread.Priority = ThreadPriority.AboveNormal;
            thread.Start();
            ready.WaitOne(2000);
        }

        public bool Capturing
        {
            get { return capturing; }
        }

        public void BeginCapture()
        {
            pendingModifier = 0;
            capturing = true;
            Sync();
        }

        public void CancelCapture()
        {
            capturing = false;
            Sync();
        }

        public void Reset()
        {
            held = false;
        }

        public void Dispose()
        {
            if (threadId != 0) NativeMethods.PostThreadMessage(threadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            thread.Join(500);
        }

        private void Sync()
        {
            if (threadId != 0) NativeMethods.PostThreadMessage(threadId, NativeMethods.WM_APP_SYNC, IntPtr.Zero, IntPtr.Zero);
        }

        private void Run()
        {
            NativeMethods.MSG message;
            NativeMethods.PeekMessage(out message, IntPtr.Zero, 0, 0, 0);
            threadId = NativeMethods.GetCurrentThreadId();
            ready.Set();

            IntPtr module = NativeMethods.GetModuleHandle(null);
            keyboardHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, keyboardProc, module, 0);
            SyncMouseHook(module);

            while (NativeMethods.GetMessage(out message, IntPtr.Zero, 0, 0) > 0)
            {
                if (message.message == NativeMethods.WM_APP_SYNC) SyncMouseHook(module);
            }

            if (keyboardHook != IntPtr.Zero) NativeMethods.UnhookWindowsHookEx(keyboardHook);
            if (mouseHook != IntPtr.Zero) NativeMethods.UnhookWindowsHookEx(mouseHook);
            keyboardHook = IntPtr.Zero;
            mouseHook = IntPtr.Zero;
        }

        private void SyncMouseHook(IntPtr module)
        {
            int vk = settings.BindVk;
            bool need = capturing || (vk >= 4 && vk <= 6);
            if (need && mouseHook == IntPtr.Zero)
            {
                mouseHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, mouseProc, module, 0);
            }
            else if (!need && mouseHook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(mouseHook);
                mouseHook = IntPtr.Zero;
            }
        }

        private IntPtr OnKeyboard(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0)
            {
                int message = (int)wParam;
                bool down = message == NativeMethods.WM_KEYDOWN || message == NativeMethods.WM_SYSKEYDOWN;
                bool up = message == NativeMethods.WM_KEYUP || message == NativeMethods.WM_SYSKEYUP;
                if (down || up)
                {
                    NativeMethods.KBDLLHOOKSTRUCT info = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
                    if ((info.flags & NativeMethods.LLKHF_INJECTED) == 0)
                    {
                        if (down) HandleDown((int)info.vkCode); else HandleUp((int)info.vkCode);
                    }
                }
            }
            return NativeMethods.CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        }

        private IntPtr OnMouse(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0)
            {
                int message = (int)wParam;
                bool down = message == NativeMethods.WM_MBUTTONDOWN || message == NativeMethods.WM_XBUTTONDOWN;
                bool up = message == NativeMethods.WM_MBUTTONUP || message == NativeMethods.WM_XBUTTONUP;
                if (down || up)
                {
                    NativeMethods.MSLLHOOKSTRUCT info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
                    if ((info.flags & NativeMethods.LLMHF_INJECTED) == 0)
                    {
                        int vk = 4;
                        if (message == NativeMethods.WM_XBUTTONDOWN || message == NativeMethods.WM_XBUTTONUP)
                        {
                            vk = ((info.mouseData >> 16) & 0xFFFF) == 1 ? 5 : 6;
                        }
                        if (down) HandleDown(vk); else HandleUp(vk);
                    }
                }
            }
            return NativeMethods.CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        }

        private void FinishCapture(int vk, int mods, bool keyStillDown)
        {
            pendingModifier = 0;
            capturing = false;
            settings.BindMods = mods;
            settings.BindVk = vk;
            held = keyStillDown;
            Sync();
            Action handler = Captured;
            if (handler != null) handler();
        }

        private void HandleDown(int vk)
        {
            if (capturing)
            {
                if (KeyBinding.IsModifier(vk))
                {
                    pendingModifier = vk;
                    return;
                }
                if (vk == VkEscape)
                {
                    pendingModifier = 0;
                    capturing = false;
                    Sync();
                    Action cancelled = CaptureCancelled;
                    if (cancelled != null) cancelled();
                    return;
                }
                FinishCapture(vk, KeyBinding.CurrentModifiers(), true);
                return;
            }

            if (!settings.Enabled || held) return;
            if (vk != settings.BindVk) return;
            int own = KeyBinding.OwnModifier(vk);
            if ((KeyBinding.CurrentModifiers() & ~own) != settings.BindMods) return;

            held = true;
            if (settings.Mode == ClickMode.Hold) engine.Start(); else engine.Toggle();
        }

        private void HandleUp(int vk)
        {
            if (capturing && vk == pendingModifier)
            {
                FinishCapture(vk, 0, false);
                return;
            }

            if (vk != settings.BindVk || !held) return;
            held = false;
            if (settings.Mode == ClickMode.Hold) engine.Stop();
        }
    }
}
