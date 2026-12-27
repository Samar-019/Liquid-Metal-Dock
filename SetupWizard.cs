using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("Liquid Metal Dock Setup")]
[assembly: AssemblyDescription("Modern Windows 11 package-style installer for Liquid Metal Dock (MIT License, open source).")]
[assembly: AssemblyCompany("Samar-019")]
[assembly: AssemblyProduct("Liquid Metal Dock Setup")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Samar-019 (MIT License)")]
[assembly: AssemblyVersion("2.4.2.0")]
[assembly: AssemblyFileVersion("2.4.2.0")]
[assembly: AssemblyInformationalVersion("2.4.2")]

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

    const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    const int DWMWCP_ROUND = 2;
    const int DWMSBT_MAINWINDOW = 2; // Windows 11 Mica

    [StructLayout(LayoutKind.Sequential)]
    struct MARGINS { public int Left, Right, Top, Bottom; }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int what, int how, IntPtr a, IntPtr b);

    static bool isDarkTheme = true;
    static bool micaActive = false;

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

    static string ComputeSha256(byte[] data)
    {
        using (var sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(data);
            var sb = new System.Text.StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("X2"));
            return sb.ToString();
        }
    }

    static string FormatSize(long bytes)
    {
        if (bytes >= 1024 * 1024) return string.Format("{0:0.0} MB", bytes / (1024.0 * 1024.0));
        return string.Format("{0:0} KB", Math.Max(1, bytes / 1024));
    }

    static bool DetectWindowsDarkMode()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                if (k != null)
                {
                    object v = k.GetValue("AppsUseLightTheme");
                    if (v is int) return (int)v == 0;
                }
            }
        }
        catch { }
        return true;
    }

    static bool IsTransparencyEnabled()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                if (k != null)
                {
                    object v = k.GetValue("EnableTransparency");
                    if (v is int) return (int)v != 0;
                }
            }
        }
        catch { }
        return true;
    }

    static bool IsWindows11MicaSupported()
    {
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                if (k != null)
                {
                    object b = k.GetValue("CurrentBuildNumber");
                    int build = 0;
                    if (b != null && int.TryParse(b.ToString(), out build))
                        return build >= 22621 && IsTransparencyEnabled();
                }
            }
        }
        catch { }
        return false;
    }

    static Color ParseColor(string hex)
    {
        return (Color)ColorConverter.ConvertFromString(hex);
    }

    static void SetBrush(ResourceDictionary res, string key, string hex)
    {
        res[key] = new SolidColorBrush(ParseColor(hex));
    }

    static void ApplyTheme(Window w, bool dark, bool tryBackdrop)
    {
        isDarkTheme = dark;
        var res = w.Resources;

        if (dark)
        {
            SetBrush(res, "WindowFallbackBg", "#FF202020");
            SetBrush(res, "MicaTintBg", micaActive ? "#60202020" : "#FF202020");
            SetBrush(res, "CardBg", "#0FFFFFFF");
            SetBrush(res, "CardBgAlt", "#0AFFFFFF");
            SetBrush(res, "CardBorder", "#19FFFFFF");
            SetBrush(res, "DividerBrush", "#15FFFFFF");
            SetBrush(res, "TextPrimary", "#FFFFFFFF");
            SetBrush(res, "TextSecondary", "#C6FFFFFF");
            SetBrush(res, "TextTertiary", "#90FFFFFF");
            SetBrush(res, "ControlBg", "#12FFFFFF");
            SetBrush(res, "ControlHover", "#1BFFFFFF");
            SetBrush(res, "ControlPressed", "#0CFFFFFF");
            SetBrush(res, "ControlBorder", "#1FFFFFFF");
            SetBrush(res, "ControlBottomBorder", "#90FFFFFF");
            SetBrush(res, "PopupBg", "#FF2C2C2C");
            SetBrush(res, "PopupBorder", "#24FFFFFF");
            SetBrush(res, "BadgeBg", "#14FFFFFF");
            SetBrush(res, "BadgeBorder", "#1BFFFFFF");
            SetBrush(res, "AccentBrush", "#FF60CDFF");
            SetBrush(res, "AccentHover", "#FF54BBE8");
            SetBrush(res, "AccentPressed", "#FF46A7D1");
            SetBrush(res, "AccentText", "#FF000000");
            SetBrush(res, "TrackBg", "#2BFFFFFF");
            SetBrush(res, "SuccessBrush", "#FF6CCB5F");
            SetBrush(res, "SuccessSoftBg", "#266CCB5F");
            SetBrush(res, "ErrorBrush", "#FFFF99A4");
            SetBrush(res, "ErrorSoftBg", "#38442726");
            SetBrush(res, "ErrorBorder", "#55FF99A4");
            SetBrush(res, "CaptionHover", "#18FFFFFF");
            SetBrush(res, "CloseHover", "#FFC42B1C");
            SetBrush(res, "IconTileBg", "#14FFFFFF");
            SetBrush(res, "IconTileBorder", "#22FFFFFF");
            SetBrush(res, "FooterBg", "#26000000");
            SetBrush(res, "FocusStroke", "#FFFFFFFF");
        }
        else
        {
            SetBrush(res, "WindowFallbackBg", "#FFF3F3F3");
            SetBrush(res, "MicaTintBg", micaActive ? "#70F3F3F3" : "#FFF3F3F3");
            SetBrush(res, "CardBg", "#CCFFFFFF");
            SetBrush(res, "CardBgAlt", "#99FFFFFF");
            SetBrush(res, "CardBorder", "#14000000");
            SetBrush(res, "DividerBrush", "#12000000");
            SetBrush(res, "TextPrimary", "#FF1A1A1A");
            SetBrush(res, "TextSecondary", "#B3000000");
            SetBrush(res, "TextTertiary", "#85000000");
            SetBrush(res, "ControlBg", "#CCFFFFFF");
            SetBrush(res, "ControlHover", "#E6FFFFFF");
            SetBrush(res, "ControlPressed", "#B0F0F0F0");
            SetBrush(res, "ControlBorder", "#1F000000");
            SetBrush(res, "ControlBottomBorder", "#75000000");
            SetBrush(res, "PopupBg", "#FFF9F9F9");
            SetBrush(res, "PopupBorder", "#1F000000");
            SetBrush(res, "BadgeBg", "#0B000000");
            SetBrush(res, "BadgeBorder", "#14000000");
            SetBrush(res, "AccentBrush", "#FF0067C0");
            SetBrush(res, "AccentHover", "#FF1975C5");
            SetBrush(res, "AccentPressed", "#FF3183CA");
            SetBrush(res, "AccentText", "#FFFFFFFF");
            SetBrush(res, "TrackBg", "#22000000");
            SetBrush(res, "SuccessBrush", "#FF0F7B0F");
            SetBrush(res, "SuccessSoftBg", "#1A0F7B0F");
            SetBrush(res, "ErrorBrush", "#FFC42B1C");
            SetBrush(res, "ErrorSoftBg", "#FFFDE7E9");
            SetBrush(res, "ErrorBorder", "#44C42B1C");
            SetBrush(res, "CaptionHover", "#0F000000");
            SetBrush(res, "CloseHover", "#FFC42B1C");
            SetBrush(res, "IconTileBg", "#E6FFFFFF");
            SetBrush(res, "IconTileBorder", "#17000000");
            SetBrush(res, "FooterBg", "#0B000000");
            SetBrush(res, "FocusStroke", "#FF1A1A1A");
        }

        var themeBtn = w.FindName("ThemeBtn") as Button;
        if (themeBtn != null) themeBtn.Content = dark ? "\uE706" : "\uE708"; // Sun in dark mode, Moon in light mode

        var hwnd = new WindowInteropHelper(w).Handle;
        if (hwnd != IntPtr.Zero)
        {
            int darkFlag = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkFlag, 4);

            if (tryBackdrop)
            {
                int round = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, 4);

                if (IsWindows11MicaSupported())
                {
                    var src = HwndSource.FromHwnd(hwnd);
                    if (src != null && src.CompositionTarget != null)
                    {
                        src.CompositionTarget.BackgroundColor = Colors.Transparent;
                        var margins = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                        int ext = DwmExtendFrameIntoClientArea(hwnd, ref margins);
                        int mica = DWMSBT_MAINWINDOW;
                        int hr = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref mica, 4);
                        micaActive = (ext == 0 && hr == 0);
                    }
                }
                else
                {
                    micaActive = false;
                }
                SetBrush(res, "MicaTintBg", micaActive
                    ? (dark ? "#60202020" : "#70F3F3F3")
                    : (dark ? "#FF202020" : "#FFF3F3F3"));
            }
        }
    }

    static void AnimateFadeIn(UIElement el)
    {
        el.Opacity = 0;
        el.Visibility = Visibility.Visible;
        var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        el.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    static void SelectComboText(ComboBox box, string value)
    {
        if (box == null || string.IsNullOrEmpty(value)) return;
        for (int i = 0; i < box.Items.Count; i++)
        {
            var item = box.Items[i] as ComboBoxItem;
            if (item != null && string.Equals(item.Content as string, value, StringComparison.OrdinalIgnoreCase))
            {
                box.SelectedIndex = i;
                return;
            }
        }
    }

    static string GetComboText(ComboBox box, string fallback)
    {
        var item = box != null ? box.SelectedItem as ComboBoxItem : null;
        return item != null && item.Content is string ? (string)item.Content : fallback;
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
            k.SetValue("DisplayVersion", "2.4.2");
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

    static void UpdateStepIndicators(Window w, int activeStep)
    {
        var icons = new[] {
            w.FindName("Step1Icon") as TextBlock,
            w.FindName("Step2Icon") as TextBlock,
            w.FindName("Step3Icon") as TextBlock,
            w.FindName("Step4Icon") as TextBlock
        };
        var labels = new[] {
            w.FindName("Step1Text") as TextBlock,
            w.FindName("Step2Text") as TextBlock,
            w.FindName("Step3Text") as TextBlock,
            w.FindName("Step4Text") as TextBlock
        };
        var doneBrush = (Brush)w.Resources["SuccessBrush"];
        var activeBrush = (Brush)w.Resources["AccentBrush"];
        var textPrimary = (Brush)w.Resources["TextPrimary"];
        var textMuted = (Brush)w.Resources["TextTertiary"];

        for (int i = 0; i < 4; i++)
        {
            int stepNum = i + 1;
            if (icons[i] == null || labels[i] == null) continue;
            if (stepNum < activeStep)
            {
                icons[i].Text = "\uE73E";
                icons[i].Foreground = doneBrush;
                labels[i].Foreground = textPrimary;
                labels[i].FontWeight = FontWeights.Normal;
            }
            else if (stepNum == activeStep)
            {
                icons[i].Text = "\uE768";
                icons[i].Foreground = activeBrush;
                labels[i].Foreground = textPrimary;
                labels[i].FontWeight = FontWeights.SemiBold;
            }
            else
            {
                icons[i].Text = "\uEA3A";
                icons[i].Foreground = textMuted;
                labels[i].Foreground = textMuted;
                labels[i].FontWeight = FontWeights.Normal;
            }
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        byte[] exeBytes = ResBytes("LiquidMetalDock.exe");

        bool silent = args.Any(a => a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
        if (silent)
        {
            try
            {
                PerformInstall(exeBytes, true, "Glass", "Auto", "Vivid", "Rainbow", true, false, true, true, "", (st, p, s) => { });
                Process.Start(new ProcessStartInfo(TargetExe, "--after 0 new") { UseShellExecute = false });
                return 0;
            }
            catch { return 1; }
        }

        var app = new Application();
        var w = (Window)XamlReader.Parse(ResText("SetupWizard.xaml"));

        // Apply initial theme before showing
        bool startDark = DetectWindowsDarkMode();
        ApplyTheme(w, startDark, false);

        w.SourceInitialized += delegate
        {
            ApplyTheme(w, isDarkTheme, true);
        };

        // Load high-DPI app icon (largest frame from ICO)
        try
        {
            var iconBytes = ResBytes("LiquidMetalDock.ico");
            var decoder = new IconBitmapDecoder(new MemoryStream(iconBytes), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapSource best = decoder.Frames.OrderByDescending(f => f.PixelWidth).FirstOrDefault();
            if (best != null)
            {
                best.Freeze();
                ((Image)w.FindName("AppIcon")).Source = best;
                w.Icon = best;
            }
        }
        catch { }

        // Title bar buttons
        var themeBtn = (Button)w.FindName("ThemeBtn");
        var minBtn = (Button)w.FindName("MinBtn");
        var closeBtn = (Button)w.FindName("CloseBtn");

        bool installing = false;
        bool installed = false;
        bool launched = false;
        int currentStep = 0;

        themeBtn.Click += delegate
        {
            ApplyTheme(w, !isDarkTheme, false);
            if (installing) UpdateStepIndicators(w, currentStep);
        };
        minBtn.Click += delegate { w.WindowState = WindowState.Minimized; };
        closeBtn.Click += delegate { if (!installing) w.Close(); };

        // Controls
        var headline = (TextBlock)w.FindName("Headline");
        var sizeText = (TextBlock)w.FindName("SizeText");
        var installedBadge = (Border)w.FindName("InstalledBadge");
        var installedBadgeText = (TextBlock)w.FindName("InstalledBadgeText");
        var installPath = (TextBlock)w.FindName("InstallPath");
        var payloadHashText = (TextBlock)w.FindName("PayloadHash");
        var copyHashBtn = (Button)w.FindName("CopyHashBtn");
        var copyHashIcon = (TextBlock)w.FindName("CopyHashIcon");
        var copyHashLabel = (TextBlock)w.FindName("CopyHashLabel");

        var readyView = (StackPanel)w.FindName("ReadyView");
        var progressView = (StackPanel)w.FindName("ProgressView");
        var doneView = (StackPanel)w.FindName("DoneView");
        var readyFooter = (DockPanel)w.FindName("ReadyFooter");
        var progressFooter = (DockPanel)w.FindName("ProgressFooter");
        var doneFooter = (DockPanel)w.FindName("DoneFooter");

        var errorBar = (Border)w.FindName("ErrorBar");
        var errorText = (TextBlock)w.FindName("ErrorText");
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

        var installBtn = (Button)w.FindName("InstallBtn");
        var cancelBtn = (Button)w.FindName("CancelBtn");
        var statusText = (TextBlock)w.FindName("StatusText");
        var progressPct = (TextBlock)w.FindName("ProgressPct");
        var bar = (ProgressBar)w.FindName("Bar");

        var doneTitle = (TextBlock)w.FindName("DoneTitle");
        var doneSubtitle = (TextBlock)w.FindName("DoneSubtitle");
        var doneNote = (TextBlock)w.FindName("DoneNote");
        var openFolderBtn = (Button)w.FindName("OpenFolderBtn");
        var donePrimaryBtn = (Button)w.FindName("DonePrimaryBtn");

        // Dynamic metadata
        sizeText.Text = "~" + FormatSize(exeBytes.Length);
        installPath.Text = "Location: " + InstallDir;
        string fullHash = ComputeSha256(exeBytes);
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

        // Detect existing installation (Update mode just like Windows App Installer)
        string existingVer = GetInstalledVersion();
        bool isUpdate = existingVer != null;
        if (isUpdate)
        {
            headline.Text = "Update Liquid Metal Dock?";
            installBtn.Content = "Update";
            installedBadgeText.Text = "Installed: " + existingVer;
            installedBadge.Visibility = Visibility.Visible;
            applyPrefs.Visibility = Visibility.Visible;
            applyPrefs.IsChecked = false;
        }
        else
        {
            applyPrefs.IsChecked = true;
        }

        // Pre-populate controls from existing settings.json if present
        var existingCfg = LoadExistingSettings();
        if (existingCfg != null)
        {
            object v;
            if (existingCfg.TryGetValue("Style", out v) && v is string) SelectComboText(styles, (string)v);
            if (existingCfg.TryGetValue("Appearance", out v) && v is string) SelectComboText(appearanceBox, (string)v);
            if (existingCfg.TryGetValue("Tone", out v) && v is string) SelectComboText(toneBox, (string)v);
            if (existingCfg.TryGetValue("BorderFx", out v) && v is string) SelectComboText(glowBox, (string)v);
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
            string st = GetComboText(styles, "Glass");
            string ap = GetComboText(appearanceBox, "Auto");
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

        var bodyScroll = (ScrollViewer)w.FindName("BodyScroll");
        var capExpander = (Expander)w.FindName("CapExpander");

        // Keep window cleanly within screen work area when drawers expand
        Action clampWindowHeight = delegate
        {
            var wa = SystemParameters.WorkArea;
            if (bodyScroll != null)
            {
                double maxBody = Math.Max(220, wa.Height - 250);
                bodyScroll.MaxHeight = maxBody;
            }
            w.Dispatcher.BeginInvoke((Action)delegate
            {
                double bottom = w.Top + w.ActualHeight;
                if (bottom > wa.Bottom - 16)
                    w.Top = Math.Max(wa.Top + 12, wa.Bottom - w.ActualHeight - 16);
                if (w.Top < wa.Top + 8)
                    w.Top = wa.Top + 8;
            }, System.Windows.Threading.DispatcherPriority.Loaded);
        };
        clampWindowHeight();
        w.SizeChanged += delegate { clampWindowHeight(); };

        // Toggle Customize drawer (auto-collapse Capabilities so UI stays sleek & compact)
        toggleCustomBtn.Click += delegate
        {
            bool open = customPanel.Visibility != Visibility.Visible;
            if (open)
            {
                if (capExpander != null) capExpander.IsExpanded = false;
                AnimateFadeIn(customPanel);
                customBtnLabel.Text = "Hide options";
                customChev.Text = "\uE70E";
            }
            else
            {
                customPanel.Visibility = Visibility.Collapsed;
                customBtnLabel.Text = "Customize";
                customChev.Text = "\uE70D";
            }
            clampWindowHeight();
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
                clampWindowHeight();
            };
        }

        // Install / Update flow
        installBtn.Click += async delegate
        {
            if (installing || installed) return;
            installing = true;
            errorBar.Visibility = Visibility.Collapsed;
            closeBtn.IsEnabled = false;
            headline.Text = isUpdate ? "Updating Liquid Metal Dock\u2026" : "Installing Liquid Metal Dock\u2026";

            readyView.Visibility = Visibility.Collapsed;
            readyFooter.Visibility = Visibility.Collapsed;
            AnimateFadeIn(progressView);
            progressFooter.Visibility = Visibility.Visible;
            currentStep = 1;
            UpdateStepIndicators(w, 1);

            bool optApply = !isUpdate || applyPrefs.IsChecked == true;
            string selStyle = GetComboText(styles, "Glass");
            string selApp = GetComboText(appearanceBox, "Auto");
            string selTone = GetComboText(toneBox, "Vivid");
            string selGlow = GetComboText(glowBox, "Rainbow");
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
                            UpdateStepIndicators(w, step);
                        });
                    }));

                await Task.Delay(260); // brief beat so user sees 100% checkmarks
                installed = true;
                installing = false;
                closeBtn.IsEnabled = true;

                progressView.Visibility = Visibility.Collapsed;
                progressFooter.Visibility = Visibility.Collapsed;

                headline.Text = isUpdate ? "Liquid Metal Dock updated" : "Liquid Metal Dock installed";
                doneTitle.Text = isUpdate ? "Updated to version 2.4.2" : "Installed and ready to use";
                doneSubtitle.Text = InstallDir;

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
                        doneNote.Text = "Ready to launch whenever you like.";
                        donePrimaryBtn.Content = "Launch";
                    }
                }
                else
                {
                    doneNote.Text = "Ready to launch whenever you like.";
                    donePrimaryBtn.Content = "Launch";
                }

                AnimateFadeIn(doneView);
                doneFooter.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                installing = false;
                closeBtn.IsEnabled = true;
                headline.Text = isUpdate ? "Update Liquid Metal Dock?" : "Install Liquid Metal Dock?";
                progressView.Visibility = Visibility.Collapsed;
                progressFooter.Visibility = Visibility.Collapsed;
                errorText.Text = ex.Message;
                errorBar.Visibility = Visibility.Visible;
                installBtn.Content = "Retry";
                AnimateFadeIn(readyView);
                readyFooter.Visibility = Visibility.Visible;
            }
        };

        openFolderBtn.Click += delegate
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + InstallDir + "\"") { UseShellExecute = true }); } catch { }
        };

        donePrimaryBtn.Click += delegate
        {
            if (!launched)
            {
                try { Process.Start(new ProcessStartInfo(TargetExe, "--after 0 new") { UseShellExecute = false }); } catch { }
            }
            w.Close();
        };

        w.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
        {
            if (installing) e.Cancel = true;
        };

        app.Run(w);
        return 0;
    }
}
