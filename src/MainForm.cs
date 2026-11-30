using System;
using System.Drawing;
using System.Windows.Forms;

namespace SimpleAutoClicker
{
    internal sealed class MainForm : Form, ITrayHost
    {
        private const int PadX = 20;
        private const int ContentWidth = 280;

        private readonly Settings settings;
        private readonly ClickEngine engine;
        private readonly HotkeyListener hotkeys;
        private readonly TrayController tray;
        private readonly Timer saveTimer;

        private Label statusLabel;
        private Label cpsValue;
        private FlatButton powerButton;
        private Slider cpsSlider;
        private Slider jitterSlider;
        private Label jitterValue;
        private SegmentedControl buttonChoice;
        private SegmentedControl modeChoice;
        private FlatButton bindButton;
        private ToggleSwitch trayOnClose;

        public MainForm()
        {
            settings = Settings.Load();
            engine = new ClickEngine();
            engine.Cps = settings.Cps;
            engine.Jitter = settings.Jitter;
            engine.Button = settings.Button;
            hotkeys = new HotkeyListener(settings, engine);

            BuildUi();

            tray = new TrayController(this, this);
            saveTimer = new Timer();
            saveTimer.Interval = 600;
            saveTimer.Tick += delegate { saveTimer.Stop(); settings.Save(); };

            engine.StateChanged += delegate { PostUi(RefreshStatus); };
            hotkeys.Captured += delegate { PostUi(OnCaptured); };
            hotkeys.CaptureCancelled += delegate { PostUi(RefreshBind); };
            RefreshPower();
            RefreshStatus();
            RefreshBind();
        }

        public bool IsEnabled
        {
            get { return settings.Enabled; }
        }

        public void ShowWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        public void ToggleEnabled()
        {
            settings.Enabled = !settings.Enabled;
            if (!settings.Enabled)
            {
                engine.Stop();
                hotkeys.Reset();
            }
            RefreshPower();
            RefreshStatus();
            MarkDirty();
        }

        public void ExitApplication()
        {
            Application.Exit();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.UseDarkTitleBar(Handle);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && settings.HideOnClose)
            {
                e.Cancel = true;
                tray.HideToTray();
                return;
            }
            saveTimer.Stop();
            settings.Save();
            hotkeys.Dispose();
            engine.Dispose();
            tray.Dispose();
            base.OnFormClosing(e);
        }

        private void BuildUi()
        {
            Text = "Автокликер";
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(320, 616);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            Label title = MakeLabel("Автокликер", PadX, 18, 160, 30, 15f, FontStyle.Bold, Theme.Text);
            statusLabel = MakeLabel(string.Empty, 170, 24, 130, 22, 9.5f, FontStyle.Regular, Theme.Muted);
            statusLabel.TextAlign = ContentAlignment.MiddleRight;

            powerButton = new FlatButton();
            powerButton.SetBounds(PadX, 62, ContentWidth, 48);
            powerButton.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            powerButton.Click += delegate { ToggleEnabled(); };

            MakeLabel("Скорость, кликов в секунду", PadX, 134, 200, 20, 9f, FontStyle.Regular, Theme.Muted);
            cpsValue = MakeLabel(settings.Cps.ToString(), 220, 128, 80, 26, 13f, FontStyle.Bold, Theme.Text);
            cpsValue.TextAlign = ContentAlignment.MiddleRight;

            FlatButton minus = MakeStepButton("−", PadX, 162);
            FlatButton plus = MakeStepButton("+", PadX + ContentWidth - 32, 162);
            minus.Click += delegate { cpsSlider.Value = cpsSlider.Value - 1; };
            plus.Click += delegate { cpsSlider.Value = cpsSlider.Value + 1; };

            cpsSlider = new Slider();
            cpsSlider.Minimum = Settings.MinCps;
            cpsSlider.Maximum = Settings.MaxCps;
            cpsSlider.SetBounds(PadX + 36, 162, ContentWidth - 72, 32);
            cpsSlider.Value = settings.Cps;
            cpsSlider.ValueChanged += delegate
            {
                settings.Cps = cpsSlider.Value;
                engine.Cps = cpsSlider.Value;
                cpsValue.Text = cpsSlider.Value.ToString();
                MarkDirty();
            };
            Controls.Add(cpsSlider);

            MakeLabel("Разброс, ± кликов в секунду", PadX, 214, 196, 20, 9f, FontStyle.Regular, Theme.Muted);
            jitterValue = MakeLabel(JitterText(settings.Jitter), 220, 208, 80, 26, 13f, FontStyle.Bold, Theme.Text);
            jitterValue.TextAlign = ContentAlignment.MiddleRight;

            FlatButton jitterMinus = MakeStepButton("−", PadX, 242);
            FlatButton jitterPlus = MakeStepButton("+", PadX + ContentWidth - 32, 242);
            jitterMinus.Click += delegate { jitterSlider.Value = jitterSlider.Value - 1; };
            jitterPlus.Click += delegate { jitterSlider.Value = jitterSlider.Value + 1; };

            jitterSlider = new Slider();
            jitterSlider.Minimum = 0;
            jitterSlider.Maximum = Settings.MaxJitter;
            jitterSlider.SetBounds(PadX + 36, 242, ContentWidth - 72, 32);
            jitterSlider.Value = settings.Jitter;
            jitterSlider.ValueChanged += delegate
            {
                settings.Jitter = jitterSlider.Value;
                engine.Jitter = jitterSlider.Value;
                jitterValue.Text = JitterText(jitterSlider.Value);
                MarkDirty();
            };
            Controls.Add(jitterSlider);

            MakeLabel("Кнопка мыши", PadX, 286, 200, 20, 9f, FontStyle.Regular, Theme.Muted);
            buttonChoice = new SegmentedControl("Левая", "Правая");
            buttonChoice.SetBounds(PadX, 310, ContentWidth, 38);
            buttonChoice.Selected = settings.Button == ClickButton.Left ? 0 : 1;
            buttonChoice.SelectedChanged += delegate
            {
                settings.Button = buttonChoice.Selected == 0 ? ClickButton.Left : ClickButton.Right;
                engine.Button = settings.Button;
                MarkDirty();
            };
            Controls.Add(buttonChoice);

            MakeLabel("Режим", PadX, 364, 200, 20, 9f, FontStyle.Regular, Theme.Muted);
            modeChoice = new SegmentedControl("Зажатие", "Переключение");
            modeChoice.SetBounds(PadX, 388, ContentWidth, 38);
            modeChoice.Selected = settings.Mode == ClickMode.Hold ? 0 : 1;
            modeChoice.SelectedChanged += delegate
            {
                settings.Mode = modeChoice.Selected == 0 ? ClickMode.Hold : ClickMode.Toggle;
                engine.Stop();
                hotkeys.Reset();
                MarkDirty();
            };
            Controls.Add(modeChoice);

            MakeLabel("Горячая клавиша", PadX, 442, 200, 20, 9f, FontStyle.Regular, Theme.Muted);
            bindButton = new FlatButton();
            bindButton.SetBounds(PadX, 466, ContentWidth, 38);
            bindButton.Click += delegate { StartCapture(); };
            Controls.Add(bindButton);

            trayOnClose = new ToggleSwitch();
            trayOnClose.Caption = "Закрытие сворачивает в трей";
            trayOnClose.SetBounds(PadX, 518, ContentWidth, 28);
            trayOnClose.Checked = settings.HideOnClose;
            trayOnClose.CheckedChanged += delegate
            {
                settings.HideOnClose = trayOnClose.Checked;
                MarkDirty();
            };
            Controls.Add(trayOnClose);

            FlatButton hideButton = new FlatButton();
            hideButton.Text = "Скрыть в трей";
            hideButton.SetBounds(PadX, 560, ContentWidth, 36);
            hideButton.Click += delegate { tray.HideToTray(); };
            Controls.Add(hideButton);

            Controls.Add(powerButton);
            Controls.Add(title);
            Controls.Add(statusLabel);
        }

        private static string JitterText(int value)
        {
            return value == 0 ? "выкл" : "±" + value;
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, w, h);
            label.Font = new Font("Segoe UI", size, style);
            label.ForeColor = color;
            label.BackColor = Theme.Background;
            label.AutoSize = false;
            Controls.Add(label);
            return label;
        }

        private FlatButton MakeStepButton(string text, int x, int y)
        {
            FlatButton button = new FlatButton();
            button.Text = text;
            button.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            button.SetBounds(x, y, 32, 32);
            Controls.Add(button);
            return button;
        }

        private void StartCapture()
        {
            hotkeys.BeginCapture();
            bindButton.Text = "Нажмите клавишу…  (Esc — отмена)";
            bindButton.Fill = Theme.Accent;
            bindButton.FillHover = Theme.Accent;
            bindButton.TextColor = Color.White;
        }

        private void OnCaptured()
        {
            RefreshBind();
            MarkDirty();
        }

        private void PostUi(Action action)
        {
            if (IsHandleCreated && !IsDisposed) BeginInvoke(action);
        }

        private void RefreshBind()
        {
            bindButton.Text = KeyBinding.Describe(settings.BindVk, settings.BindMods);
            bindButton.Fill = Theme.Surface;
            bindButton.FillHover = Theme.SurfaceHover;
            bindButton.TextColor = Theme.Text;
        }

        private void RefreshPower()
        {
            if (settings.Enabled)
            {
                powerButton.Text = "ВКЛЮЧЁН";
                powerButton.Fill = Theme.Accent;
                powerButton.FillHover = Theme.AccentHover;
                powerButton.TextColor = Color.White;
            }
            else
            {
                powerButton.Text = "ВЫКЛЮЧЕН";
                powerButton.Fill = Theme.Surface;
                powerButton.FillHover = Theme.SurfaceHover;
                powerButton.TextColor = Theme.Muted;
            }
        }

        private void RefreshStatus()
        {
            if (!settings.Enabled)
            {
                statusLabel.Text = "● Отключён";
                statusLabel.ForeColor = Theme.Muted;
            }
            else if (engine.Running)
            {
                statusLabel.Text = "● Кликает";
                statusLabel.ForeColor = Theme.Good;
            }
            else
            {
                statusLabel.Text = "● Готов";
                statusLabel.ForeColor = Theme.Accent;
            }
        }

        private void MarkDirty()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }
    }
}
