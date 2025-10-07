using System;
using System.IO;
using System.Windows;
using System.Windows.Resources;
using WF = System.Windows.Forms;            // alias WinForms
using SD = System.Drawing;

namespace StickyTimers
{
  public partial class App : System.Windows.Application
  {
    private WF.NotifyIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
      base.OnStartup(e);
      SetupTrayIcon();
      MainWindow = new MainWindow();
      MainWindow.Show(); // MainWindow hides itself on Loaded
    }

    private void SetupTrayIcon()
    {
      _tray = new WF.NotifyIcon
      {
        Visible = true,
        Text = "StickyTimers"
      };

      StreamResourceInfo? sri = GetResourceStream(new Uri("app.ico", UriKind.Relative));
      if (sri?.Stream != null)
        _tray.Icon = new SD.Icon(sri.Stream);

      var menu = new WF.ContextMenuStrip();
      menu.Items.Add("Show/Hide", null, (_, __) => ToggleWindow());
      menu.Items.Add("Add New", null, (_, __) => AddNewRow());
      menu.Items.Add(new WF.ToolStripSeparator());
      menu.Items.Add("Exit", null, (_, __) => ExitApp());
      _tray.ContextMenuStrip = menu;

      _tray.DoubleClick += (_, __) => ToggleWindow();
    }

    private void ToggleWindow()
    {
      if (Current.MainWindow is not MainWindow w) return;
      if (w.IsVisible) w.Hide();
      else { w.Show(); w.Activate(); }
    }

    private void AddNewRow()
    {
      if (Current.MainWindow is not MainWindow w) return;
      w.Show(); w.Activate();
      typeof(MainWindow).GetMethod("AddNew", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
        .Invoke(w, new object?[] { this, new RoutedEventArgs() });
    }

    private void ExitApp()
    {
      if (Current.MainWindow is MainWindow w) { w.AllowClose = true; w.Close(); }
      if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
      Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
      _tray?.Dispose();
      base.OnExit(e);
    }
  }
}
