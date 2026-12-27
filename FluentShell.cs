using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

// Shared Windows 11 Fluent 2 / MSIX App Installer-style theming, Mica backdrop,
// rounded corners, icon loading, and layout helpers used by SetupWizard and main app.
static class FluentShell
{
    const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    const int DWMWCP_ROUND = 2;
    const int DWMSBT_MAINWINDOW = 2; // Windows 11 Mica

    [StructLayout(LayoutKind.Sequential)]
    struct MARGINS { public int Left, Right, Top, Bottom; }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

    public static bool IsDark { get; private set; }
    static bool micaActive = false;

    static FluentShell()
    {
        IsDark = DetectWindowsDarkMode();
    }

    public static string ResText(string name)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var r = new StreamReader(s))
            return r.ReadToEnd();
    }

    public static byte[] ResBytes(string name)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            if (s == null) return null;
            using (var ms = new MemoryStream())
            {
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }
    }

    public static string ComputeSha256(byte[] data)
    {
        using (var sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(data);
            var sb = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("X2"));
            return sb.ToString();
        }
    }

    public static string FormatSize(long bytes)
    {
        if (bytes >= 1024 * 1024) return string.Format("{0:0.0} MB", bytes / (1024.0 * 1024.0));
        return string.Format("{0:0} KB", Math.Max(1, bytes / 1024));
    }

    public static bool DetectWindowsDarkMode()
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

    static void SetBrush(ResourceDictionary res, string key, string hex)
    {
        res[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }

    public static void ApplyTheme(Window w, bool dark, bool tryBackdrop)
    {
        IsDark = dark;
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
            SetBrush(res, "DangerBrush", "#FFE04F58");
            SetBrush(res, "DangerHover", "#FFE8646C");
            SetBrush(res, "DangerPressed", "#FFC93E47");
            SetBrush(res, "DangerText", "#FFFFFFFF");
            SetBrush(res, "DangerSoftBg", "#29E04F58");
            SetBrush(res, "DangerSoftBorder", "#4DE04F58");
            SetBrush(res, "TrackBg", "#2BFFFFFF");
            SetBrush(res, "SuccessBrush", "#FF6CCB5F");
            SetBrush(res, "SuccessSoftBg", "#266CCB5F");
            SetBrush(res, "ErrorBrush", "#FFFF99A4");
            SetBrush(res, "ErrorSoftBg", "#38442726");
            SetBrush(res, "ErrorBorder", "#55FF99A4");
            SetBrush(res, "CaptionHover", "#18FFFFFF");
            SetBrush(res, "CloseHover", "#FFC42B1C");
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
            SetBrush(res, "DangerBrush", "#FFC42B1C");
            SetBrush(res, "DangerHover", "#FFD13A2C");
            SetBrush(res, "DangerPressed", "#FFA92316");
            SetBrush(res, "DangerText", "#FFFFFFFF");
            SetBrush(res, "DangerSoftBg", "#14C42B1C");
            SetBrush(res, "DangerSoftBorder", "#36C42B1C");
            SetBrush(res, "TrackBg", "#22000000");
            SetBrush(res, "SuccessBrush", "#FF0F7B0F");
            SetBrush(res, "SuccessSoftBg", "#1A0F7B0F");
            SetBrush(res, "ErrorBrush", "#FFC42B1C");
            SetBrush(res, "ErrorSoftBg", "#FFFDE7E9");
            SetBrush(res, "ErrorBorder", "#44C42B1C");
            SetBrush(res, "CaptionHover", "#0F000000");
            SetBrush(res, "CloseHover", "#FFC42B1C");
            SetBrush(res, "FooterBg", "#0B000000");
            SetBrush(res, "FocusStroke", "#FF1A1A1A");
        }

        var themeBtn = w.FindName("ThemeBtn") as Button;
        if (themeBtn != null) themeBtn.Content = dark ? "\uE706" : "\uE708";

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

    public static void WireChrome(Window w, Action onThemeChanged, Func<bool> canClose)
    {
        bool startDark = DetectWindowsDarkMode();
        ApplyTheme(w, startDark, false);
        w.SourceInitialized += delegate
        {
            ApplyTheme(w, IsDark, true);
        };

        var themeBtn = w.FindName("ThemeBtn") as Button;
        var minBtn = w.FindName("MinBtn") as Button;
        var closeBtn = w.FindName("CloseBtn") as Button;

        if (themeBtn != null)
        {
            themeBtn.Click += delegate
            {
                ApplyTheme(w, !IsDark, false);
                if (onThemeChanged != null) onThemeChanged();
            };
        }
        if (minBtn != null)
            minBtn.Click += delegate { w.WindowState = WindowState.Minimized; };
        if (closeBtn != null)
            closeBtn.Click += delegate { if (canClose == null || canClose()) w.Close(); };
    }

    public static void LoadHeroIcon(Window w, string resourceName)
    {
        try
        {
            byte[] iconBytes = ResBytes(resourceName);
            if (iconBytes == null) return;
            var decoder = new IconBitmapDecoder(new MemoryStream(iconBytes), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapSource best = decoder.Frames.OrderByDescending(f => f.PixelWidth).FirstOrDefault();
            if (best != null)
            {
                best.Freeze();
                var img = w.FindName("AppIcon") as Image;
                if (img != null) img.Source = best;
                w.Icon = best;
            }
        }
        catch { }
    }

    public static void AnimateFadeIn(UIElement el)
    {
        el.Opacity = 0;
        el.Visibility = Visibility.Visible;
        var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        el.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    public static void ClampToWorkArea(Window w, ScrollViewer bodyScroll)
    {
        var wa = SystemParameters.WorkArea;
        if (bodyScroll != null)
            bodyScroll.MaxHeight = Math.Max(220, wa.Height - 250);
        w.Dispatcher.BeginInvoke((Action)delegate
        {
            double bottom = w.Top + w.ActualHeight;
            if (bottom > wa.Bottom - 16)
                w.Top = Math.Max(wa.Top + 12, wa.Bottom - w.ActualHeight - 16);
            if (w.Top < wa.Top + 8)
                w.Top = wa.Top + 8;
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    public static void SelectComboText(ComboBox box, string value)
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

    public static string GetComboText(ComboBox box, string fallback)
    {
        var item = box != null ? box.SelectedItem as ComboBoxItem : null;
        return item != null && item.Content is string ? (string)item.Content : fallback;
    }

    public static void UpdateSteps(Window w, int activeStep, bool danger)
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
        var activeBrush = (Brush)w.Resources[danger ? "DangerBrush" : "AccentBrush"];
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

    public static void SetProgressBarTone(Window w, bool danger)
    {
        var bar = w.FindName("Bar") as ProgressBar;
        var pct = w.FindName("ProgressPct") as TextBlock;
        string key = danger ? "DangerBrush" : "AccentBrush";
        if (bar != null) bar.Foreground = (Brush)w.Resources[key];
        if (pct != null) pct.Foreground = (Brush)w.Resources[key];
    }
}
