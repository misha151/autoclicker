using System;
using System.Diagnostics;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace SimpleAutoClicker
{
    internal sealed class ClickEngine : IDisposable
    {
        private readonly MouseInjector injector = new MouseInjector();
        private readonly ManualResetEvent gate = new ManualResetEvent(false);
        private readonly ManualResetEvent stopSignal = new ManualResetEvent(false);
        private readonly object sync = new object();
        private readonly Thread worker;
        private readonly IntPtr timerHandle;
        private readonly ManualResetEvent timerEvent;
        private readonly WaitHandle[] waits;
        private volatile bool running;
        private volatile bool disposed;
        private volatile int cps = 10;
        private volatile int jitter;
        private volatile ClickButton button = ClickButton.Left;

        public event Action<bool> StateChanged;

        public ClickEngine()
        {
            timerHandle = NativeMethods.CreateWaitableTimerEx(IntPtr.Zero, null, NativeMethods.CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, NativeMethods.TIMER_ALL_ACCESS);
            if (timerHandle != IntPtr.Zero)
            {
                timerEvent = new ManualResetEvent(false);
                timerEvent.SafeWaitHandle = new SafeWaitHandle(timerHandle, true);
                waits = new WaitHandle[] { timerEvent, stopSignal };
            }

            worker = new Thread(Loop, 256 * 1024);
            worker.IsBackground = true;
            worker.Name = "ClickEngine";
            worker.Priority = ThreadPriority.AboveNormal;
            worker.Start();
        }

        public int Cps
        {
            get { return cps; }
            set { cps = Math.Max(Settings.MinCps, Math.Min(Settings.MaxCps, value)); }
        }

        public int Jitter
        {
            get { return jitter; }
            set { jitter = Math.Max(0, Math.Min(Settings.MaxJitter, value)); }
        }

        public ClickButton Button
        {
            get { return button; }
            set { button = value; }
        }

        public bool Running
        {
            get { return running; }
        }

        public void Start()
        {
            lock (sync)
            {
                if (running || disposed) return;
                stopSignal.Reset();
                running = true;
                gate.Set();
            }
            Raise(true);
        }

        public void Stop()
        {
            lock (sync)
            {
                if (!running) return;
                running = false;
                stopSignal.Set();
                gate.Reset();
            }
            Raise(false);
        }

        public void Toggle()
        {
            if (running) Stop(); else Start();
        }

        public void Dispose()
        {
            disposed = true;
            running = false;
            stopSignal.Set();
            gate.Set();
            worker.Join(300);
        }

        private void Raise(bool state)
        {
            Action<bool> handler = StateChanged;
            if (handler != null) handler(state);
        }

        private void Loop()
        {
            while (!disposed)
            {
                gate.WaitOne();
                if (disposed) break;
                bool coarse = timerHandle == IntPtr.Zero;
                if (coarse) NativeMethods.timeBeginPeriod(1);
                Stopwatch clock = Stopwatch.StartNew();
                Random random = new Random();
                long next = 0;
                while (running && !disposed)
                {
                    injector.Click(button);
                    long interval = (long)(Stopwatch.Frequency / NextRate(random));
                    next += interval;
                    long now = clock.ElapsedTicks;
                    if (next < now - interval * 4) next = now;
                    WaitUntil(clock, next);
                }
                if (coarse) NativeMethods.timeEndPeriod(1);
            }
        }

        private double NextRate(Random random)
        {
            double rate = cps;
            int spread = jitter;
            if (spread > 0) rate += (random.NextDouble() * 2.0 - 1.0) * spread;
            return Math.Max(Settings.MinCps, Math.Min(Settings.MaxCps, rate));
        }

        private void WaitUntil(Stopwatch clock, long target)
        {
            long remaining = target - clock.ElapsedTicks;
            if (remaining <= 0) return;

            if (timerHandle != IntPtr.Zero)
            {
                long due = -(remaining * 10000000L / Stopwatch.Frequency);
                if (due == 0) due = -1;
                NativeMethods.SetWaitableTimer(timerHandle, ref due, 0, IntPtr.Zero, IntPtr.Zero, false);
                WaitHandle.WaitAny(waits);
            }
            else
            {
                int milliseconds = (int)(remaining * 1000L / Stopwatch.Frequency);
                stopSignal.WaitOne(Math.Max(1, milliseconds));
            }
        }
    }
}
