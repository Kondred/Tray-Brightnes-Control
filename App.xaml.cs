using System.Drawing;
using Forms = System.Windows.Forms;

namespace BrightnessControl;

public partial class App : System.Windows.Application
{
    private Forms.NotifyIcon? _trayIcon;
    private MainWindow? _mainWindow;

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        _mainWindow = new MainWindow();

        _trayIcon = new Forms.NotifyIcon
        {
            Icon = CreateBrightnessIcon(),
            Visible = true,
            Text = "Brightness Control"
        };

        _trayIcon.Click += (s, args) =>
        {
            if (args is System.Windows.Forms.MouseEventArgs me && me.Button == Forms.MouseButtons.Right)
                return;

            if (_mainWindow.IsVisible)
                _mainWindow.Hide();
            else
            {
                _mainWindow.LoadMonitors();
                _mainWindow.ShowAtTray();
            }
        };

        var contextMenu = new Forms.ContextMenuStrip();
        contextMenu.Items.Add("Refresh monitors", null, (s, args) =>
        {
            if (_mainWindow.IsVisible)
            {
                _mainWindow.LoadMonitors();
            }
        });
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add("Exit", null, (s, args) =>
        {
            _trayIcon.Visible = false;
            Shutdown();
        });
        _trayIcon.ContextMenuStrip = contextMenu;
    }

    protected override void OnExit(System.Windows.ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }

    private static Icon CreateBrightnessIcon()
    {
        var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using var brush = new SolidBrush(Color.White);
        g.FillEllipse(brush, 8, 8, 16, 16);

        using var pen = new Pen(Color.White, 2);
        int cx = 16, cy = 16;
        int inner = 12, outer = 15;
        for (int i = 0; i < 8; i++)
        {
            double angle = i * Math.PI / 4;
            int x1 = cx + (int)(inner * Math.Cos(angle));
            int y1 = cy + (int)(inner * Math.Sin(angle));
            int x2 = cx + (int)(outer * Math.Cos(angle));
            int y2 = cy + (int)(outer * Math.Sin(angle));
            g.DrawLine(pen, x1, y1, x2, y2);
        }

        var handle = bmp.GetHicon();
        return Icon.FromHandle(handle);
    }
}
