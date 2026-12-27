using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("Liquid Metal Dock Setup")]
[assembly: AssemblyDescription("Installer wizard for Liquid Metal Dock (MIT License, open source).")]
[assembly: AssemblyCompany("Samar-019")]
[assembly: AssemblyProduct("Liquid Metal Dock Setup")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Samar-019 (MIT License)")]
[assembly: AssemblyVersion("2.4.0.0")]
[assembly: AssemblyFileVersion("2.4.0.0")]
[assembly: AssemblyInformationalVersion("2.4.0")]

static class SetupWizard
{
    static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Liquid Metal Dock");
    static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Liquid Metal Dock");
    static readonly string TargetExe = Path.Combine(InstallDir, "LiquidMetalDock.exe");
    static readonly string SettingsPath = Path.Combine(DataDir, "settings.json");
    static readonly string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Liquid Metal Dock";
    static readonly string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly string TaskName = "Liquid Metal Dock";
    static readonly string StartLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Liquid Metal Dock.lnk");
    static readonly string DesktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Liquid Metal Dock.lnk");

    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    [DllImport("shell32")] static extern void SHChangeNotify(int what, int how, IntPtr a, IntPtr b);

    static string ResText(string name)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var r = new StreamReader(s))
            return r.ReadToEnd();
    }

    static byte[] ResBytes(string name)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var ms = new MemoryStream())
        {
            s.CopyTo(ms);
            return ms.ToArray();
        }
    }

    static string SignInXml(string exe, string user)
    {
        Func<string, string> esc = SecurityElement.Escape;
        return "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Triggers><LogonTrigger><UserId>" + esc(user) + "</UserId></LogonTrigger></Triggers>" +
            "<Principals><Principal id=\"A\"><UserId>" + esc(user) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>" +
            "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings>" +
            "<Actions Context=\"A\"><Exec><Command>" + esc(exe) + "</Command><Arguments>--boot</Arguments></Exec></Actions></Task>";
    }

    static void SetAutoStart(bool enable)
    {
        bool taskOk = false;
        try
        {
            dynamic svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            svc.Connect();
            dynamic folder = svc.GetFolder("\\");
            if (enable)
            {
                folder.RegisterTask(TaskName, SignInXml(TargetExe, System.Security.Principal.WindowsIdentity.GetCurrent().Name), 6, null, null, 3, null);
                taskOk = true;
            }
            else
            {
                folder.DeleteTask(TaskName, 0);
            }
        }
        catch { }

        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (enable && !taskOk) k.SetValue("LiquidMetalDock", "\"" + TargetExe + "\" --boot");
            else k.DeleteValue("LiquidMetalDock", false);
        }
    }

    static void CreateShortcut(string path)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link = shell.CreateShortcut(path);
        link.TargetPath = TargetExe;
        link.WorkingDirectory = InstallDir;
        link.IconLocation = TargetExe + ",0";
        link.Description = "Liquid Metal Dock \u2014 dock, live wallpapers, cursor & click sounds";
        link.Save();
    }

    static void StopExisting()
    {
        foreach (var p in Process.GetProcessesByName("LiquidMetalDock"))
        {
            try
            {
                string file = "";
                try { file = p.MainModule.FileName; } catch { }
                if (string.Equals(file, TargetExe, StringComparison.OrdinalIgnoreCase))
                {
                    p.CloseMainWindow();
                    if (!p.WaitForExit(2000)) p.Kill();
                    p.WaitForExit(5000);
                }
            }
            catch { }
            finally { p.Dispose(); }
        }
    }

    static void SaveInitialSettings(string style, bool autoHide, string city)
    {
        Directory.CreateDirectory(DataDir);
        var js = new JavaScriptSerializer();
        Dictionary<string, object> cfg = null;
        if (File.Exists(SettingsPath))
        {
            try { cfg = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(SettingsPath)); } catch { }
        }
        if (cfg == null) cfg = new Dictionary<string, object>();

        cfg["AskedStart"] = true;
        cfg["Style"] = style;
        cfg["Opacity"] = style == "Glass" ? 45 : style == "Midnight" ? 75 : style == "Black" ? 100 : style == "White" ? 85 : 30;
        cfg["AutoHide"] = autoHide;
        if (!string.IsNullOrWhiteSpace(city)) cfg["City"] = city.Trim();
        if (!cfg.ContainsKey("Bar")) cfg["Bar"] = true;

        string tmp = SettingsPath + ".tmp";
        File.WriteAllText(tmp, js.Serialize(cfg));
        if (File.Exists(SettingsPath)) File.Replace(tmp, SettingsPath, SettingsPath + ".bak");
        else File.Move(tmp, SettingsPath);
    }

    static void PerformInstall(string style, bool autoStart, bool autoHide, bool startShortcut, bool desktopShortcut, string city, Action<int, string> report)
    {
        report(10, "Closing any running Liquid Metal Dock instance...");
        StopExisting();

        report(30, "Extracting LiquidMetalDock.exe...");
        Directory.CreateDirectory(InstallDir);
        byte[] exeBytes = ResBytes("LiquidMetalDock.exe");
        Exception lastErr = null;
        for (int i = 0; i < 12; i++)
        {
            try
            {
                File.WriteAllBytes(TargetExe, exeBytes);
                lastErr = null;
                break;
            }
            catch (Exception ex)
            {
                lastErr = ex;
                Thread.Sleep(300);
            }
        }
        if (lastErr != null) throw lastErr;

        report(55, "Configuring settings...");
        SaveInitialSettings(style, autoHide, city);

        report(70, "Creating shortcuts and registering app...");
        try
        {
            if (startShortcut) CreateShortcut(StartLink);
            if (desktopShortcut) CreateShortcut(DesktopLink);
        }
        catch { }

        using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", "Liquid Metal Dock");
            k.SetValue("DisplayIcon", TargetExe);
            k.SetValue("DisplayVersion", "2.4.0");
            k.SetValue("Publisher", "Samar-019");
            k.SetValue("InstallLocation", InstallDir);
            k.SetValue("UninstallString", "\"" + TargetExe + "\" --uninstall");
            k.SetValue("NoModify", 1);
            k.SetValue("NoRepair", 1);
            k.SetValue("EstimatedSize", Math.Max(1, exeBytes.Length / 1024));
            k.SetValue("Downloaded", Assembly.GetExecutingAssembly().Location);
        }

        report(88, "Configuring startup option...");
        SetAutoStart(autoStart);

        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        report(100, "Installation complete!");
    }

    [STAThread]
    static int Main(string[] args)
    {
        bool silent = args.Any(a => a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
        if (silent)
        {
            try
            {
                PerformInstall("Glass", true, false, true, true, "", (p, s) => { });
                Process.Start(new ProcessStartInfo(TargetExe, "--after 0 new") { UseShellExecute = false });
                return 0;
            }
            catch { return 1; }
        }

        var app = new Application();
        app.Resources = (ResourceDictionary)XamlReader.Parse(ResText("Styles.xaml"));
        app.Resources["AccentBrush"] = new SolidColorBrush(Color.FromRgb(0x34, 0xC7, 0x59));
        app.Resources["TrackBrush"] = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF));

        var w = (Window)XamlReader.Parse(ResText("SetupWizard.xaml"));
        w.SourceInitialized += delegate
        {
            int on = 1;
            DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 20, ref on, 4);
        };

        try
        {
            var iconBytes = ResBytes("LiquidMetalDock.ico");
            var bmp = new BitmapImage();
            bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.StreamSource = new MemoryStream(iconBytes); bmp.EndInit(); bmp.Freeze();
            ((Image)w.FindName("AppIcon")).Source = bmp;
            w.Icon = bmp;
        }
        catch { }

        ((TextBlock)w.FindName("InstallPath")).Text = "Installs to: " + InstallDir;

        var styles = (ListBox)w.FindName("Styles");
        var autoStart = (CheckBox)w.FindName("AutoStart");
        var autoHide = (CheckBox)w.FindName("AutoHide");
        var startShortcut = (CheckBox)w.FindName("StartShortcut");
        var desktopShortcut = (CheckBox)w.FindName("DesktopShortcut");
        var launchNow = (CheckBox)w.FindName("LaunchNow");
        var city = (TextBox)w.FindName("City");
        var progressPanel = (StackPanel)w.FindName("ProgressPanel");
        var statusText = (TextBlock)w.FindName("StatusText");
        var bar = (ProgressBar)w.FindName("Bar");
        var installBtn = (Button)w.FindName("InstallBtn");
        var cancelBtn = (Button)w.FindName("CancelBtn");
        if (File.Exists(TargetExe)) installBtn.Content = "Update / Reinstall";

        bool installing = false;
        installBtn.Click += async delegate
        {
            if (installing) return;
            installing = true;
            installBtn.IsEnabled = cancelBtn.IsEnabled = false;
            styles.IsEnabled = autoStart.IsEnabled = autoHide.IsEnabled = startShortcut.IsEnabled = desktopShortcut.IsEnabled = launchNow.IsEnabled = city.IsEnabled = false;
            progressPanel.Visibility = Visibility.Visible;

            string selStyle = styles.SelectedItem is ListBoxItem ? (string)((ListBoxItem)styles.SelectedItem).Content : "Glass";
            bool optAuto = autoStart.IsChecked == true;
            bool optHide = autoHide.IsChecked == true;
            bool optStart = startShortcut.IsChecked == true;
            bool optDesk = desktopShortcut.IsChecked == true;
            bool optLaunch = launchNow.IsChecked == true;
            string optCity = city.Text;

            try
            {
                await Task.Run(() => PerformInstall(selStyle, optAuto, optHide, optStart, optDesk, optCity, (pct, msg) =>
                {
                    w.Dispatcher.BeginInvoke((Action)delegate { bar.Value = pct; statusText.Text = msg; });
                }));
                if (optLaunch)
                {
                    Process.Start(new ProcessStartInfo(TargetExe, "--after 0 new") { UseShellExecute = false });
                }
                MessageBox.Show("Liquid Metal Dock has been installed successfully!\n\nLocation: " + TargetExe, "Liquid Metal Dock Setup", MessageBoxButton.OK, MessageBoxImage.Information);
                w.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Installation failed:\n" + ex.Message, "Liquid Metal Dock Setup", MessageBoxButton.OK, MessageBoxImage.Error);
                installing = false;
                installBtn.IsEnabled = cancelBtn.IsEnabled = true;
                styles.IsEnabled = autoStart.IsEnabled = autoHide.IsEnabled = startShortcut.IsEnabled = desktopShortcut.IsEnabled = launchNow.IsEnabled = city.IsEnabled = true;
            }
        };

        app.Run(w);
        return 0;
    }
}
