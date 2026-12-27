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
using System.Windows.Markup;
using Microsoft.Win32;

[assembly: AssemblyTitle("Liquid Metal Dock Setup")]
[assembly: AssemblyDescription("Modern Windows 11 MSIX-style installer & uninstaller for Liquid Metal Dock (MIT License, open source).")]
[assembly: AssemblyCompany("Samar-019")]
[assembly: AssemblyProduct("Liquid Metal Dock Setup")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Samar-019 (MIT License)")]
[assembly: AssemblyVersion("2.4.3.0")]
[assembly: AssemblyFileVersion("2.4.3.0")]
[assembly: AssemblyInformationalVersion("2.4.3")]

static class SetupWizard
{
    static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Liquid Metal Dock");
    static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Liquid Metal Dock");
    static readonly string TargetExe = Path.Combine(InstallDir, "LiquidMetalDock.exe");
    static readonly string SettingsPath = Path.Combine(DataDir, "settings.json");
    static readonly string TaskbarMarker = Path.Combine(DataDir, "taskbar.orig");
    static readonly string CursorMarker = Path.Combine(DataDir, "cursor.on");
    static readonly string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Liquid Metal Dock";
    static readonly string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly string TaskName = "Liquid Metal Dock";
    static readonly string StartLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Liquid Metal Dock.lnk");
    static readonly string DesktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Liquid Metal Dock.lnk");

    [StructLayout(LayoutKind.Sequential)]
    struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage, uEdge; public int L, T, R, B; public IntPtr lParam; }

    [DllImport("shell32.dll")] static extern void SHChangeNotify(int what, int how, IntPtr a, IntPtr b);
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int msg, ref APPBARDATA data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint action, uint param, IntPtr pv, uint init);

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
                    if (!p.WaitForExit(3500)) p.Kill();
                    p.WaitForExit(5000);
                }
            }
            catch { }
            finally { p.Dispose(); }
        }
    }

    static void RestoreTaskbarAndCursors()
    {
        try
        {
            var bars = new List<IntPtr>();
            IntPtr h = IntPtr.Zero;
            while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_TrayWnd", null)) != IntPtr.Zero) bars.Add(h);
            h = IntPtr.Zero;
            while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) bars.Add(h);

            int origState = 0;
            bool hadState = false;
            if (File.Exists(TaskbarMarker))
            {
                int parsed = 0;
                if (int.TryParse(File.ReadAllText(TaskbarMarker).Trim(), out parsed))
                {
                    origState = parsed;
                    hadState = true;
                }
            }

            foreach (var bar in bars)
            {
                int ex = GetWindowLong(bar, -20);
                if ((ex & 0x80000) != 0)
                {
                    SetLayeredWindowAttributes(bar, 0, 255, 2);
                    SetWindowLong(bar, -20, ex & ~0x80000);
                }
                ShowWindowAsync(bar, 8);
            }

            if (hadState && bars.Count > 0)
            {
                var d = new APPBARDATA { cbSize = Marshal.SizeOf(typeof(APPBARDATA)), hWnd = bars[0], lParam = (IntPtr)origState };
                SHAppBarMessage(10, ref d);
            }
            if (File.Exists(TaskbarMarker)) File.Delete(TaskbarMarker);
        }
        catch { }

        try
        {
            if (File.Exists(CursorMarker))
            {
                SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0); // SPI_SETCURSORS
                File.Delete(CursorMarker);
            }
        }
        catch { }
    }

    static Dictionary<string, object> LoadExistingSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var js = new JavaScriptSerializer();
                return js.Deserialize<Dictionary<string, object>>(File.ReadAllText(SettingsPath));
            }
        }
        catch { }
        return null;
    }

    static string GetInstalledVersion()
    {
        try
        {
            if (File.Exists(TargetExe))
            {
                var info = FileVersionInfo.GetVersionInfo(TargetExe);
                if (!string.IsNullOrWhiteSpace(info.FileVersion)) return info.FileVersion;
            }
        }
        catch { }
        return null;
    }

    static void SaveInitialSettings(bool applyPrefs, string style, string appearance, string tone, string borderFx, bool autoHide, string city)
    {
        if (!applyPrefs && File.Exists(SettingsPath)) return;

        Directory.CreateDirectory(DataDir);
        var js = new JavaScriptSerializer();
        Dictionary<string, object> cfg = LoadExistingSettings();
        if (cfg == null) cfg = new Dictionary<string, object>();

        cfg["AskedStart"] = true;
        cfg["Style"] = style;
        cfg["Opacity"] = style == "Glass" ? 45 : style == "Midnight" ? 75 : style == "Black" ? 100 : style == "White" ? 85 : 30;
        cfg["Appearance"] = appearance;
        cfg["Tone"] = tone;
        cfg["BorderFx"] = borderFx;
        cfg["AutoHide"] = autoHide;
        if (!string.IsNullOrWhiteSpace(city)) cfg["City"] = city.Trim();
        if (!cfg.ContainsKey("Bar")) cfg["Bar"] = true;

        string tmp = SettingsPath + ".tmp";
        File.WriteAllText(tmp, js.Serialize(cfg));
        if (File.Exists(SettingsPath)) File.Replace(tmp, SettingsPath, SettingsPath + ".bak");
        else File.Move(tmp, SettingsPath);
    }

    static bool TryDelete(Action act)
    {
        for (int i = 0; i < 20; i++)
        {
            try { act(); return true; }
            catch { Thread.Sleep(200); }
        }
        return false;
    }

    static void PerformInstall(
        byte[] exeBytes,
        bool applyPrefs,
        string style,
        string appearance,
        string tone,
        string borderFx,
        bool autoStart,
        bool autoHide,
        bool startShortcut,
        bool desktopShortcut,
        string city,
        Action<int, int, string> report)
    {
        report(1, 10, "Closing any running Liquid Metal Dock instance...");
        StopExisting();

        report(2, 32, "Extracting LiquidMetalDock.exe...");
        Directory.CreateDirectory(InstallDir);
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

        report(3, 62, "Applying preferences, shortcuts & app registration...");
        SaveInitialSettings(applyPrefs, style, appearance, tone, borderFx, autoHide, city);

        try
        {
            if (applyPrefs && startShortcut) CreateShortcut(StartLink);
            if (applyPrefs && desktopShortcut) CreateShortcut(DesktopLink);
        }
        catch { }

        using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", "Liquid Metal Dock");
            k.SetValue("DisplayIcon", TargetExe);
            k.SetValue("DisplayVersion", "2.4.3");
            k.SetValue("Publisher", "Samar-019");
            k.SetValue("InstallLocation", InstallDir);
            k.SetValue("UninstallString", "\"" + TargetExe + "\" --uninstall");
            k.SetValue("NoModify", 1);
            k.SetValue("NoRepair", 1);
            k.SetValue("EstimatedSize", Math.Max(1, exeBytes.Length / 1024));
            k.SetValue("Downloaded", Assembly.GetExecutingAssembly().Location);
        }

        report(4, 86, "Configuring Windows startup option...");
        if (applyPrefs) SetAutoStart(autoStart);

        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        report(5, 100, "Installation complete!");
    }

    static bool PerformUninstall(bool keepSettings, Action<int, int, string> report)
    {
        bool clean = true;
        report(1, 15, "Closing running Liquid Metal Dock instance...");
        StopExisting();

        report(2, 40, "Restoring Windows taskbar & mouse cursors...");
        RestoreTaskbarAndCursors();

        report(3, 68, "Removing application files, shortcuts & registry...");
        SetAutoStart(false);

        string downloaded = null;
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(UninstallKey))
                if (k != null) downloaded = k.GetValue("Downloaded") as string;
        }
        catch { }

        if (File.Exists(TargetExe)) clean &= TryDelete(() => File.Delete(TargetExe));
        try
        {
            string oldExe = Path.Combine(InstallDir, "LiquidMetalDock.old.exe");
            if (File.Exists(oldExe)) File.Delete(oldExe);
            if (!string.IsNullOrEmpty(downloaded) && !string.Equals(downloaded, Assembly.GetExecutingAssembly().Location, StringComparison.OrdinalIgnoreCase))
            {
                string dlOld = Path.Combine(Path.GetDirectoryName(downloaded), "LiquidMetalDock.old.exe");
                if (File.Exists(dlOld)) File.Delete(dlOld);
            }
        }
        catch { }

        try { if (File.Exists(StartLink)) File.Delete(StartLink); } catch { }
        try { if (File.Exists(DesktopLink)) File.Delete(DesktopLink); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
        try
        {
            if (Directory.Exists(InstallDir) && !Directory.EnumerateFileSystemEntries(InstallDir).Any())
                Directory.Delete(InstallDir);
        }
        catch { }

        if (keepSettings)
        {
            report(4, 90, "Keeping your settings folder as requested...");
        }
        else
        {
            report(4, 90, "Removing saved settings & local data...");
            if (Directory.Exists(DataDir)) clean &= TryDelete(() => Directory.Delete(DataDir, true));
        }

        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        report(5, 100, clean ? "Uninstall complete!" : "Uninstall finished with a file still in use.");
        return clean;
    }

    static void SetStepLabels(Window w, string s1, string s2, string s3, string s4)
    {
        ((TextBlock)w.FindName("Step1Text")).Text = s1;
        ((TextBlock)w.FindName("Step2Text")).Text = s2;
        ((TextBlock)w.FindName("Step3Text")).Text = s3;
        ((TextBlock)w.FindName("Step4Text")).Text = s4;
    }

    [STAThread]
    static int Main(string[] args)
    {
        byte[] exeBytes = FluentShell.ResBytes("LiquidMetalDock.exe");
        bool silent = args.Any(a => a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
        bool startUninstall = args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase) || a.Equals("/U", StringComparison.OrdinalIgnoreCase));
        bool silentKeep = args.Any(a => a.Equals("--keep-settings", StringComparison.OrdinalIgnoreCase) || a.Equals("--keep", StringComparison.OrdinalIgnoreCase));

        if (silent)
        {
            try
            {
                if (startUninstall) return PerformUninstall(silentKeep, (st, p, s) => { }) ? 0 : 1;
                PerformInstall(exeBytes, true, "Glass", "Auto", "Vivid", "Rainbow", true, false, true, true, "", (st, p, s) => { });
                Process.Start(new ProcessStartInfo(TargetExe, "--after 0 new") { UseShellExecute = false });
                return 0;
            }
            catch { return 1; }
        }

        var app = new Application();
        var w = (Window)XamlReader.Parse(FluentShell.ResText("SetupWizard.xaml"));

        bool busy = false;
        bool busyIsUninstall = false;
        bool launched = false;
        bool isDoneUninstall = false;
        int currentStep = 0;

        Action onThemeRefresh = null;
        FluentShell.WireChrome(w, delegate
        {
            if (onThemeRefresh != null) onThemeRefresh();
        }, delegate { return !busy; });
        FluentShell.LoadHeroIcon(w, "LiquidMetalDock.ico");

        // Controls
        var closeBtn = (Button)w.FindName("CloseBtn");
        var titleGlyph = (TextBlock)w.FindName("TitleGlyph");
        var titleLabel = (TextBlock)w.FindName("TitleLabel");
        var headline = (TextBlock)w.FindName("Headline");
        var sizeText = (TextBlock)w.FindName("SizeText");
        var installedBadge = (Border)w.FindName("InstalledBadge");
        var installedBadgeText = (TextBlock)w.FindName("InstalledBadgeText");
        var installPath = (TextBlock)w.FindName("InstallPath");
        var payloadHashText = (TextBlock)w.FindName("PayloadHash");
        var copyHashBtn = (Button)w.FindName("CopyHashBtn");
        var copyHashIcon = (TextBlock)w.FindName("CopyHashIcon");
        var copyHashLabel = (TextBlock)w.FindName("CopyHashLabel");

        var bodyScroll = (ScrollViewer)w.FindName("BodyScroll");
        var capExpander = (Expander)w.FindName("CapExpander");

        var readyView = (StackPanel)w.FindName("ReadyView");
        var uninstallView = (StackPanel)w.FindName("UninstallView");
        var progressView = (StackPanel)w.FindName("ProgressView");
        var doneView = (StackPanel)w.FindName("DoneView");

        var readyFooter = (DockPanel)w.FindName("ReadyFooter");
        var uninstallFooter = (DockPanel)w.FindName("UninstallFooter");
        var progressFooter = (DockPanel)w.FindName("ProgressFooter");
        var doneFooter = (DockPanel)w.FindName("DoneFooter");

        var errorBar = (Border)w.FindName("ErrorBar");
        var errorText = (TextBlock)w.FindName("ErrorText");
        var uninstallErrorBar = (Border)w.FindName("UninstallErrorBar");
        var uninstallErrorText = (TextBlock)w.FindName("UninstallErrorText");

        var goUninstallBtn = (Button)w.FindName("GoUninstallBtn");
        var toggleCustomBtn = (Button)w.FindName("ToggleCustomBtn");
        var customBtnLabel = (TextBlock)w.FindName("CustomBtnLabel");
        var customChev = (TextBlock)w.FindName("CustomChev");
        var customPanel = (Border)w.FindName("CustomPanel");
        var quickSummary = (TextBlock)w.FindName("QuickSummary");

        var styles = (ComboBox)w.FindName("Styles");
        var appearanceBox = (ComboBox)w.FindName("AppearanceBox");
        var toneBox = (ComboBox)w.FindName("ToneBox");
        var glowBox = (ComboBox)w.FindName("GlowBox");
        var city = (TextBox)w.FindName("City");
        var cityHint = (TextBlock)w.FindName("CityHint");
        var autoStart = (CheckBox)w.FindName("AutoStart");
        var autoHide = (CheckBox)w.FindName("AutoHide");
        var startShortcut = (CheckBox)w.FindName("StartShortcut");
        var desktopShortcut = (CheckBox)w.FindName("DesktopShortcut");
        var applyPrefs = (CheckBox)w.FindName("ApplyPrefs");
        var launchNow = (CheckBox)w.FindName("LaunchNow");
        var keepSettings = (CheckBox)w.FindName("KeepSettings");

        var installBtn = (Button)w.FindName("InstallBtn");
        var backToUpdateBtn = (Button)w.FindName("BackToUpdateBtn");
        var confirmUninstallBtn = (Button)w.FindName("ConfirmUninstallBtn");

        var statusText = (TextBlock)w.FindName("StatusText");
        var progressPct = (TextBlock)w.FindName("ProgressPct");
        var bar = (ProgressBar)w.FindName("Bar");

        var doneTitle = (TextBlock)w.FindName("DoneTitle");
        var doneSubtitle = (TextBlock)w.FindName("DoneSubtitle");
        var doneNote = (TextBlock)w.FindName("DoneNote");
        var doneSecondaryBtn = (Button)w.FindName("DoneSecondaryBtn");
        var donePrimaryBtn = (Button)w.FindName("DonePrimaryBtn");

        // Dynamic metadata
        sizeText.Text = "~" + FluentShell.FormatSize(exeBytes.Length);
        installPath.Text = "Location: " + InstallDir;
        string fullHash = FluentShell.ComputeSha256(exeBytes);
        payloadHashText.Text = "SHA-256: " + fullHash.Substring(0, 12) + "\u2026" + fullHash.Substring(fullHash.Length - 8);
        payloadHashText.ToolTip = fullHash;

        copyHashBtn.Click += async delegate
        {
            try
            {
                Clipboard.SetText(fullHash);
                copyHashIcon.Text = "\uE73E";
                copyHashLabel.Text = "Copied";
                await Task.Delay(1600);
                copyHashIcon.Text = "\uE8C8";
                copyHashLabel.Text = "Copy";
            }
            catch { }
        };

        string existingVer = GetInstalledVersion();
        bool isUpdate = existingVer != null;

        Action<bool> refreshInstallModeUI = delegate(bool installedNow)
        {
            isUpdate = installedNow;
            if (isUpdate)
            {
                string ver = GetInstalledVersion();
                headline.Text = "Update Liquid Metal Dock?";
                installBtn.Content = "Update";
                installedBadgeText.Text = "Installed: " + (ver ?? "Unknown");
                installedBadge.Visibility = Visibility.Visible;
                applyPrefs.Visibility = Visibility.Visible;
                applyPrefs.IsChecked = false;
                goUninstallBtn.Visibility = Visibility.Visible;
            }
            else
            {
                headline.Text = "Install Liquid Metal Dock?";
                installBtn.Content = "Install";
                installedBadge.Visibility = Visibility.Collapsed;
                applyPrefs.Visibility = Visibility.Collapsed;
                applyPrefs.IsChecked = true;
                goUninstallBtn.Visibility = Visibility.Collapsed;
            }
        };

        refreshInstallModeUI(isUpdate);

        var existingCfg = LoadExistingSettings();
        if (existingCfg != null)
        {
            object v;
            if (existingCfg.TryGetValue("Style", out v) && v is string) FluentShell.SelectComboText(styles, (string)v);
            if (existingCfg.TryGetValue("Appearance", out v) && v is string) FluentShell.SelectComboText(appearanceBox, (string)v);
            if (existingCfg.TryGetValue("Tone", out v) && v is string) FluentShell.SelectComboText(toneBox, (string)v);
            if (existingCfg.TryGetValue("BorderFx", out v) && v is string) FluentShell.SelectComboText(glowBox, (string)v);
            if (existingCfg.TryGetValue("City", out v) && v is string) city.Text = (string)v;
            if (existingCfg.TryGetValue("AutoHide", out v) && v is bool) autoHide.IsChecked = (bool)v;
        }

        Action refreshSummary = delegate
        {
            if (isUpdate && applyPrefs.IsChecked != true)
            {
                quickSummary.Text = "Preserves your current dock style, theme & settings";
                return;
            }
            string st = FluentShell.GetComboText(styles, "Glass");
            string ap = FluentShell.GetComboText(appearanceBox, "Auto");
            string startPart = autoStart.IsChecked == true ? "Start with Windows" : "Manual launch";
            quickSummary.Text = st + " style  \u00B7  " + ap + " appearance  \u00B7  " + startPart;
        };
        Action refreshCityHint = delegate
        {
            cityHint.Visibility = string.IsNullOrEmpty(city.Text) ? Visibility.Visible : Visibility.Collapsed;
        };

        city.TextChanged += delegate { refreshCityHint(); };
        styles.SelectionChanged += delegate { refreshSummary(); };
        appearanceBox.SelectionChanged += delegate { refreshSummary(); };
        autoStart.Checked += delegate { refreshSummary(); };
        autoStart.Unchecked += delegate { refreshSummary(); };
        applyPrefs.Checked += delegate { refreshSummary(); };
        applyPrefs.Unchecked += delegate { refreshSummary(); };
        refreshCityHint();
        refreshSummary();

        FluentShell.ClampToWorkArea(w, bodyScroll);
        w.SizeChanged += delegate { FluentShell.ClampToWorkArea(w, bodyScroll); };

        Action hideAllViews = delegate
        {
            readyView.Visibility = Visibility.Collapsed;
            uninstallView.Visibility = Visibility.Collapsed;
            progressView.Visibility = Visibility.Collapsed;
            doneView.Visibility = Visibility.Collapsed;
            readyFooter.Visibility = Visibility.Collapsed;
            uninstallFooter.Visibility = Visibility.Collapsed;
            progressFooter.Visibility = Visibility.Collapsed;
            doneFooter.Visibility = Visibility.Collapsed;
        };

        Action<bool> setTitleMode = delegate(bool uninstallMode)
        {
            if (uninstallMode)
            {
                w.Title = "Liquid Metal Dock Uninstaller";
                titleLabel.Text = "Liquid Metal Dock Uninstaller";
                titleGlyph.Text = "\uE74D";
                titleGlyph.Foreground = (System.Windows.Media.Brush)w.Resources["DangerBrush"];
            }
            else
            {
                w.Title = "Liquid Metal Dock Installer";
                titleLabel.Text = "Liquid Metal Dock Installer";
                titleGlyph.Text = "\uE7B8";
                titleGlyph.Foreground = (System.Windows.Media.Brush)w.Resources["AccentBrush"];
            }
        };

        Action<bool> showUninstallConfirm = delegate(bool allowBack)
        {
            uninstallErrorBar.Visibility = Visibility.Collapsed;
            setTitleMode(true);
            headline.Text = "Uninstall Liquid Metal Dock?";
            backToUpdateBtn.Visibility = allowBack ? Visibility.Visible : Visibility.Collapsed;
            hideAllViews();
            FluentShell.AnimateFadeIn(uninstallView);
            uninstallFooter.Visibility = Visibility.Visible;
            FluentShell.ClampToWorkArea(w, bodyScroll);
        };

        onThemeRefresh = delegate
        {
            setTitleMode(uninstallView.Visibility == Visibility.Visible || (busy && busyIsUninstall) || isDoneUninstall);
            if (busy)
            {
                FluentShell.SetProgressBarTone(w, busyIsUninstall);
                FluentShell.UpdateSteps(w, currentStep, busyIsUninstall);
            }
        };

        // Enter uninstall mode directly when invoked with --uninstall or /U
        if (startUninstall) showUninstallConfirm(false);

        // Toggle Customize drawer
        toggleCustomBtn.Click += delegate
        {
            bool open = customPanel.Visibility != Visibility.Visible;
            if (open)
            {
                if (capExpander != null) capExpander.IsExpanded = false;
                FluentShell.AnimateFadeIn(customPanel);
                customBtnLabel.Text = "Hide options";
                customChev.Text = "\uE70E";
            }
            else
            {
                customPanel.Visibility = Visibility.Collapsed;
                customBtnLabel.Text = "Customize";
                customChev.Text = "\uE70D";
            }
            FluentShell.ClampToWorkArea(w, bodyScroll);
        };

        if (capExpander != null)
        {
            capExpander.Expanded += delegate
            {
                if (customPanel.Visibility == Visibility.Visible)
                {
                    customPanel.Visibility = Visibility.Collapsed;
                    customBtnLabel.Text = "Customize";
                    customChev.Text = "\uE70D";
                }
                FluentShell.ClampToWorkArea(w, bodyScroll);
            };
        }

        goUninstallBtn.Click += delegate { showUninstallConfirm(true); };
        backToUpdateBtn.Click += delegate
        {
            hideAllViews();
            setTitleMode(false);
            refreshInstallModeUI(GetInstalledVersion() != null);
            refreshSummary();
            FluentShell.AnimateFadeIn(readyView);
            readyFooter.Visibility = Visibility.Visible;
        };

        // Install / Update action
        installBtn.Click += async delegate
        {
            if (busy) return;
            busy = true;
            busyIsUninstall = false;
            isDoneUninstall = false;
            errorBar.Visibility = Visibility.Collapsed;
            closeBtn.IsEnabled = false;
            headline.Text = isUpdate ? "Updating Liquid Metal Dock\u2026" : "Installing Liquid Metal Dock\u2026";
            SetStepLabels(w,
                "Close any running instance",
                "Extract LiquidMetalDock.exe",
                "Apply preferences, shortcuts & app registration",
                "Configure Windows startup task");
            FluentShell.SetProgressBarTone(w, false);

            hideAllViews();
            bar.Value = 0;
            progressPct.Text = "0%";
            FluentShell.AnimateFadeIn(progressView);
            progressFooter.Visibility = Visibility.Visible;
            currentStep = 1;
            FluentShell.UpdateSteps(w, 1, false);

            bool optApply = !isUpdate || applyPrefs.IsChecked == true;
            string selStyle = FluentShell.GetComboText(styles, "Glass");
            string selApp = FluentShell.GetComboText(appearanceBox, "Auto");
            string selTone = FluentShell.GetComboText(toneBox, "Vivid");
            string selGlow = FluentShell.GetComboText(glowBox, "Rainbow");
            bool optAuto = autoStart.IsChecked == true;
            bool optHide = autoHide.IsChecked == true;
            bool optStart = startShortcut.IsChecked == true;
            bool optDesk = desktopShortcut.IsChecked == true;
            bool optLaunch = launchNow.IsChecked == true;
            string optCity = city.Text;

            try
            {
                await Task.Run(() => PerformInstall(
                    exeBytes, optApply, selStyle, selApp, selTone, selGlow,
                    optAuto, optHide, optStart, optDesk, optCity,
                    (step, pct, msg) =>
                    {
                        w.Dispatcher.BeginInvoke((Action)delegate
                        {
                            currentStep = step;
                            bar.Value = pct;
                            progressPct.Text = pct + "%";
                            statusText.Text = msg;
                            FluentShell.UpdateSteps(w, step, false);
                        });
                    }));

                await Task.Delay(260);
                busy = false;
                closeBtn.IsEnabled = true;

                hideAllViews();
                headline.Text = isUpdate ? "Liquid Metal Dock updated" : "Liquid Metal Dock installed";
                doneTitle.Text = isUpdate ? "Updated to version 2.4.3" : "Installed and ready to use";
                doneSubtitle.Text = InstallDir;
                doneSecondaryBtn.Content = "Open folder";
                doneSecondaryBtn.Visibility = Visibility.Visible;

                if (optLaunch)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo(TargetExe, "--after 0 new") { UseShellExecute = false });
                        launched = true;
                        doneNote.Text = "Liquid Metal Dock has been launched.";
                        donePrimaryBtn.Content = "Close";
                    }
                    catch
                    {
                        launched = false;
                        doneNote.Text = "Ready to launch whenever you like.";
                        donePrimaryBtn.Content = "Launch";
                    }
                }
                else
                {
                    launched = false;
                    doneNote.Text = "Ready to launch whenever you like.";
                    donePrimaryBtn.Content = "Launch";
                }

                FluentShell.AnimateFadeIn(doneView);
                doneFooter.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                busy = false;
                closeBtn.IsEnabled = true;
                refreshInstallModeUI(isUpdate);
                hideAllViews();
                errorText.Text = ex.Message;
                errorBar.Visibility = Visibility.Visible;
                installBtn.Content = "Retry";
                FluentShell.AnimateFadeIn(readyView);
                readyFooter.Visibility = Visibility.Visible;
            }
        };

        // Uninstall action
        confirmUninstallBtn.Click += async delegate
        {
            if (busy) return;
            busy = true;
            busyIsUninstall = true;
            isDoneUninstall = true;
            bool keep = keepSettings.IsChecked == true;
            uninstallErrorBar.Visibility = Visibility.Collapsed;
            closeBtn.IsEnabled = false;
            headline.Text = "Uninstalling Liquid Metal Dock\u2026";
            SetStepLabels(w,
                "Close running Liquid Metal Dock instance",
                "Restore Windows taskbar & mouse cursors",
                "Remove app files, shortcuts & registration",
                keep ? "Keep settings folder as requested" : "Remove saved settings & local data");
            FluentShell.SetProgressBarTone(w, true);

            hideAllViews();
            bar.Value = 0;
            progressPct.Text = "0%";
            FluentShell.AnimateFadeIn(progressView);
            progressFooter.Visibility = Visibility.Visible;
            currentStep = 1;
            FluentShell.UpdateSteps(w, 1, true);

            try
            {
                bool clean = await Task.Run(() => PerformUninstall(keep, (step, pct, msg) =>
                {
                    w.Dispatcher.BeginInvoke((Action)delegate
                    {
                        currentStep = step;
                        bar.Value = pct;
                        progressPct.Text = pct + "%";
                        statusText.Text = msg;
                        FluentShell.UpdateSteps(w, step, true);
                    });
                }));

                await Task.Delay(260);
                busy = false;
                closeBtn.IsEnabled = true;

                hideAllViews();
                headline.Text = "Liquid Metal Dock uninstalled";
                doneTitle.Text = clean ? "Removed cleanly" : "Removed (restart to finish cleanup)";
                doneSubtitle.Text = keep
                    ? "Your normal Windows taskbar is back. Settings were kept at: " + DataDir
                    : "Your normal Windows taskbar is back. Your personal files were not touched.";
                doneNote.Text = "You can reinstall anytime from this package.";
                doneSecondaryBtn.Content = "Reinstall";
                doneSecondaryBtn.Visibility = Visibility.Visible;
                donePrimaryBtn.Content = "Close";
                FluentShell.AnimateFadeIn(doneView);
                doneFooter.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                busy = false;
                closeBtn.IsEnabled = true;
                headline.Text = "Uninstall Liquid Metal Dock?";
                hideAllViews();
                uninstallErrorText.Text = ex.Message;
                uninstallErrorBar.Visibility = Visibility.Visible;
                FluentShell.AnimateFadeIn(uninstallView);
                uninstallFooter.Visibility = Visibility.Visible;
            }
        };

        doneSecondaryBtn.Click += delegate
        {
            if (isDoneUninstall)
            {
                isDoneUninstall = false;
                launched = false;
                hideAllViews();
                setTitleMode(false);
                refreshInstallModeUI(false);
                refreshSummary();
                FluentShell.AnimateFadeIn(readyView);
                readyFooter.Visibility = Visibility.Visible;
            }
            else
            {
                try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + InstallDir + "\"") { UseShellExecute = true }); } catch { }
            }
        };

        donePrimaryBtn.Click += delegate
        {
            if (!isDoneUninstall && !launched)
            {
                try { Process.Start(new ProcessStartInfo(TargetExe, "--after 0 new") { UseShellExecute = false }); } catch { }
            }
            w.Close();
        };

        w.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
        {
            if (busy) e.Cancel = true;
        };

        app.Run(w);
        return 0;
    }
}
