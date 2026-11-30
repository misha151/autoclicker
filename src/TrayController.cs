using System;
using System.Drawing;
using System.Windows.Forms;

namespace SimpleAutoClicker
{
    internal interface ITrayHost
    {
        bool IsEnabled { get; }
        void ShowWindow();
        void ToggleEnabled();
        void ExitApplication();
    }

    internal sealed class TrayController : IDisposable
    {
        private readonly Form form;
        private readonly ITrayHost host;
        private readonly NotifyIcon icon;
        private readonly ToolStripMenuItem toggleItem;

        public TrayController(Form form, ITrayHost host)
        {
            this.form = form;
            this.host = host;

            ToolStripMenuItem showItem = new ToolStripMenuItem("Показать окно");
            showItem.Click += delegate { host.ShowWindow(); };
            toggleItem = new ToolStripMenuItem("Выключить");
            toggleItem.Click += delegate { host.ToggleEnabled(); };
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Выход");
            exitItem.Click += delegate { host.ExitApplication(); };

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add(showItem);
            menu.Items.Add(toggleItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            menu.Opening += delegate { toggleItem.Text = host.IsEnabled ? "Выключить" : "Включить"; };

            icon = new NotifyIcon();
            icon.Text = "Автокликер";
            icon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            icon.ContextMenuStrip = menu;
            icon.DoubleClick += delegate { host.ShowWindow(); };
            icon.Visible = true;
        }

        public void HideToTray()
        {
            form.Hide();
            NativeMethods.TrimMemory();
        }

        public void Dispose()
        {
            icon.Visible = false;
            icon.Dispose();
        }
    }
}
