using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KalyxCare;

public partial class MainWindow : Window
{
    private bool _isGerman = true;
    private bool _animating = true;
    private bool _reallyClose = false;
    private NotifyIcon? _notifyIcon;

    // DWM corner radius support struct and declaration - must be at class level for sizeof
    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS
    {
        public int leftWidth;
        public int rightWidth;
        public int topHeight;
        public int bottomHeight;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, uint dwAttribute, ref MARGINS pMarInset, int cMarInset);

    private const uint DWMWA_EXTENDED_FRAME_ATTRIBUTES = 20;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => StartAnim();
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized) PauseAnim(); else if (_animating) StartAnim(); };
        this.Closing += Window_Closing;
        InitializeComponent2();
    }

    private void InitializeComponent2()
    {
        try { InitializeTray(); }
        catch { }
    }

    private void InitializeTray()
    {
        // Wrap entire tray init so a crash in Icon loading never kills the app
        try
        {
            _notifyIcon = new NotifyIcon();
            try
            {
                // Preferred: load the .ico directly from WPF resource via Icon(stream) - safe & lossless
                _notifyIcon.Icon = LoadIconFromResource("pack://application:,,,/Assets/kalyxcare.ico");
            }
            catch
            {
                // Fall back to ExtractAssociatedIcon with the running EXE path
                try
                {
                    string processPath = Environment.ProcessPath ?? "";
                    if (!string.IsNullOrEmpty(processPath) && File.Exists(processPath))
                    {
                        _notifyIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(processPath);
                    }
                    else
                    {
                        throw new FileNotFoundException();
                    }
                }
                catch
                {
                    _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
                }
            }
            _notifyIcon.Text = "KalyxCare";

            // Context menu
            var contextMenu = new ContextMenuStrip();
            var openItem = new ToolStripMenuItem("Öffnen");
            openItem.Click += (_, _) => ShowMainWindow();
            var exitItem = new ToolStripMenuItem("Beenden");
            exitItem.Click += (_, _) =>
            {
                _reallyClose = true;
                if (_notifyIcon != null)
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                    _notifyIcon = null;
                }
                Close();
            };
            contextMenu.Items.Add(openItem);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add(exitItem);
            _notifyIcon.ContextMenuStrip = contextMenu;

            // Double-click on tray icon reopens window
            _notifyIcon.DoubleClick += (_, _) => ShowMainWindow();

            _notifyIcon.Visible = true;
        }
        catch
        {
            // Never let tray initialization kill the app - fail silently
            _notifyIcon = null;
        }
    }

    private void ShowMainWindow()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        ShowInTaskbar = true;
    }

    private static System.Drawing.Icon LoadIconFromResource(string uri)
    {
        var uriObj = new Uri(uri, UriKind.Absolute);
        using var stream = System.Windows.Application.GetResourceStream(uriObj).Stream;
        // For .ico files, construct Icon directly from the stream - safe & lossless
        return new System.Drawing.Icon(stream);
    }

    private void StartAnim()
    {
        if (!_animating) return;
        var sb = new Storyboard { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true };
        // placeholder: real transforms would animate Ellipse children; keep lightweight
    }

    private void PauseAnim() { }

    private void TitleBar_MouseDown(object s, MouseButtonEventArgs e) { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); }
    private void Min_Click(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Max_Click(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object s, RoutedEventArgs e) => Close();
    private void Lang_Click(object s, RoutedEventArgs e) { _isGerman = !_isGerman; ApplyLang(); }
    private void Settings_Click(object s, RoutedEventArgs e) { System.Windows.MessageBox.Show(_isGerman ? "Design & Assets (folgt)" : "Design & Assets (coming soon)"); }
    private void CopyLog_Click(object s, RoutedEventArgs e) { System.Windows.Clipboard.SetText(LogBox.Text); }
    private void Reset_Click(object s, RoutedEventArgs e) { LogBox.Clear(); Progress.Value = 0; }

    private void ApplyLang()
    {
        RunBtn.Content = _isGerman ? "Rundum-Pflege starten" : "Start full care";
        SmartBanner.Text = _isGerman
            ? "SmartScreen-Hinweis: Da die .exe nicht code-signiert ist, kann Windows SmartScreen erscheinen. Klicken Sie auf 'Weitere Informationen' -> 'Trotzdem ausführen'."
            : "SmartScreen notice: as the .exe is not code-signed, Windows SmartScreen may appear. Click 'More info' -> 'Run anyway'.";
    }

    private void Run_Click(object sender, RoutedEventArgs e)
    {
        RunBtn.IsEnabled = false;
        LogBox.Clear();
        Progress.Value = 0;
        RunCmd("dism.exe", "/Online /Cleanup-Image /RestoreHealth");
        RunCmd("sfc.exe", "/scannow");
        RunCmd("dism.exe", "/Online /Cleanup-Image /StartComponentCleanup");
        RunCmd("chkdsk.exe", "C: /scan");
        RunCmd("ipconfig.exe", "/flushdns");
        if (Cb6.IsChecked == true)
        {
            Log("cleanmgr.exe (GUI) wird separat gestartet...");
            try { Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cleanmgr.exe")) { UseShellExecute = true }); } catch (Exception ex) { Log("Fehler: " + ex.Message); }
        }
        Log(_isGerman ? "Fertig." : "Done.");
        RunBtn.IsEnabled = true;
    }

    private void RunCmd(string exe, string args)
    {
        try
        {
            var systemExe = Path.Combine(Environment.SystemDirectory, exe);
            var psi = new ProcessStartInfo(systemExe, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.GetEncoding(850),
                StandardErrorEncoding = Encoding.GetEncoding(850),
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi)!;
            string output = p.StandardOutput.ReadToEnd();
            string error = p.StandardError.ReadToEnd();
            p.WaitForExit();
            var text = output + error;
            foreach (var line in text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
                if (!string.IsNullOrWhiteSpace(line)) Log(line);
        }
        catch (Exception ex) { Log("Fehler: " + ex.Message); }
    }

    private void Log(string msg)
    {
        Dispatcher.Invoke(() =>
        {
            LogBox.AppendText(msg + Environment.NewLine);
            LogBox.ScrollToEnd();
        });
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        // DWM Corners Radius aktivieren f³r modernes Windows-Fenster
        try
        {
            var helper = new System.Windows.Interop.WindowInteropHelper(this);
            IntPtr handle = helper.Handle;

            var margins = new MARGINS
            {
                leftWidth = 0,
                rightWidth = 0,
                topHeight = 0,
                bottomHeight = 0
            };

            int hr = DwmSetWindowAttribute(handle, DWMWA_EXTENDED_FRAME_ATTRIBUTES, ref margins, Marshal.SizeOf<MARGINS>());
        }
        catch (Exception)
        {
            // Fehler still behandeln - Fenster funktioniert auch ohne DWM-Einstellungen
        }
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        // _reallyClose: Context menu "Beenden" -> close directly, remove tray icon.
        if (_reallyClose)
        {
            e.Cancel = false;
            CleanupTray();
            return;
        }

        var result = System.Windows.MessageBox.Show(
            _isGerman ? "Wollen Sie die Anwendung wirklich schlie\u00dfen?" : "Do you really want to exit the application?",
            _isGerman ? "Frage" : "Question",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            // Dispose tray icon and close the app completely.
            e.Cancel = false;
            CleanupTray();
        }
        else if (result == MessageBoxResult.No)
        {
            // Minimize to system tray: hide window, remove from taskbar.
            e.Cancel = true;
            ShowInTaskbar = false;
            Hide();
        }
        else
        {
            // Cancel -> window stays open.
            e.Cancel = true;
        }
    }

    private void CleanupTray()
    {
        try
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                _notifyIcon = null;
            }
        }
        catch { }
    }
}