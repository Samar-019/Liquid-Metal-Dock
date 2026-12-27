using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

// The one file people download puts itself in place, and takes everything away again.
public static class Setup
{
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool MoveFileEx(string existingFileName, string newFileName, int flags);
    const int MOVEFILE_DELAY_UNTIL_REBOOT = 4;

    static readonly string Mark = Settings.Testing ? " test" : "", Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Liquid Metal Dock" + Mark;
    public static readonly string Folder = Settings.Testing ? Path.Combine(Settings.Dir, "program") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Liquid Metal Dock");
    static readonly string Link = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Liquid Metal Dock" + Mark + ".lnk");
    static readonly string Me = Assembly.GetExecutingAssembly().Location;
    public static readonly string Exe = Path.Combine(Folder, "LiquidMetalDock.exe");
    public static bool Here { get { return Same(Me, Exe); } }
    static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    static bool Ours(string file) { return File.Exists(file) && FileVersionInfo.GetVersionInfo(file).ProductName == "Liquid Metal Dock"; }
    public static bool Current { get { try { return Ours(Exe) && AssemblyName.GetAssemblyName(Exe).Version >= Update.Mine; } catch (Exception) { return false; } } }
    static string Downloaded { get { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k == null ? null : k.GetValue("Downloaded") as string; } }
    public static string OldDownload { get { string f = Downloaded == null ? null : Path.Combine(Path.GetDirectoryName(Downloaded), "LiquidMetalDock.old.exe"); return f != null && Ours(f) ? f : null; } }
    public static void Start(string args) { Process.Start(new ProcessStartInfo(Exe, args) { UseShellExecute = false }); }

    public static bool Install()
    {
        for (int i = 0; ; i++)
            try
            {
                Directory.CreateDirectory(Folder); File.WriteAllBytes(Exe, File.ReadAllBytes(Me));
                using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Downloaded", Me); Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
                return true;
            }
            catch (Exception e) { if (i < 10) { Thread.Sleep(300); continue; } App.Log(e); return false; }
    }
    public static void Register()
    {
        try
        {
            if (!Here) return;
            dynamic l = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(Link); l.TargetPath = Exe; l.Description = "Liquid Metal Dock \u2014 dock, cursor, click sounds and live wallpapers"; l.Save();
            using (var k = Registry.CurrentUser.CreateSubKey(Key))
            {
                k.SetValue("DisplayName", "Liquid Metal Dock"); k.SetValue("DisplayIcon", Exe); k.SetValue("DisplayVersion", Update.Name(Update.Mine)); k.SetValue("Publisher", "Samar-019"); k.SetValue("InstallLocation", Folder);
                k.SetValue("UninstallString", "\"" + Exe + "\" --uninstall"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024));
            }
        }
        catch (Exception e) { App.Log(e); }
    }

    public static bool Confirm() { bool dummy; return Confirm(out dummy); }

    public static bool Confirm(out bool keepSettings)
    {
        var w = (Window)XamlReader.Parse(App.Res("Uninstall.xaml"));
        bool yes = false;
        bool keep = false;
        FluentShell.WireChrome(w, null, null);
        FluentShell.LoadHeroIcon(w, "LiquidMetalDock.ico");
        var ver = w.FindName("VersionText") as TextBlock;
        if (ver != null) ver.Text = Update.Mine.ToString();
        var keepBox = w.FindName("KeepSettings") as CheckBox;
        ((Button)w.FindName("Yes")).Click += delegate
        {
            yes = true;
            keep = keepBox != null && keepBox.IsChecked == true;
            w.Close();
        };
        w.ShowDialog();
        keepSettings = keep;
        return yes;
    }

    public static void Leave() { Leave(false); }

    public static void Leave(bool keepSettings)
    {
        string to = Path.Combine(Path.GetTempPath(), "LiquidMetalDock-uninstall-" + Process.GetCurrentProcess().Id + ".exe");
        File.WriteAllBytes(to, File.ReadAllBytes(Me));
        Dock.StartsWithWindows = false;
        string args = "--remove " + Process.GetCurrentProcess().Id + " \"" + Me + "\"" + (keepSettings ? " --keep" : "");
        Process.Start(new ProcessStartInfo(to, args) { UseShellExecute = false });
    }

    static bool Try(Action a) { for (int i = 0; i < 40; i++) { try { a(); return true; } catch (Exception) { Thread.Sleep(250); } } return false; }

    static bool DoRemove(int pid, string exe, bool keepSettings, Action<int, int, string> report)
    {
        report(1, 15, "Waiting for Liquid Metal Dock to close...");
        Update.After(pid);
        for (int i = 0; i < 60 && Process.GetProcesses().Any(p => Same(Native.ExeOf(p.Id), exe)); i++) Thread.Sleep(250);

        report(2, 42, "Restoring Windows taskbar & mouse cursors...");
        for (int i = 0; i < 60 && File.Exists(Taskbar.Marker); i++)
        {
            using (App.Turn()) Taskbar.Restore();
            if (File.Exists(Taskbar.Marker)) Thread.Sleep(250);
        }
        Pointer.Undo();

        report(3, 70, "Removing app files, shortcuts & registration...");
        bool clean = true;
        foreach (var f in new[] { exe, Exe, Downloaded, OldDownload, Path.Combine(Path.GetDirectoryName(exe), "LiquidMetalDock.old.exe") }.Where(f => f != null).Distinct(StringComparer.OrdinalIgnoreCase))
            if (Ours(f)) clean &= Try(() => File.Delete(f));
        string desktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Liquid Metal Dock" + Mark + ".lnk");
        try { if (File.Exists(Link)) File.Delete(Link); } catch { }
        try { if (File.Exists(desktopLink)) File.Delete(desktopLink); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(Key, false); } catch { }
        try { if (Directory.Exists(Folder) && !Directory.EnumerateFileSystemEntries(Folder).Any()) Directory.Delete(Folder); } catch { }

        if (keepSettings)
        {
            report(4, 92, "Keeping your settings folder as requested...");
        }
        else
        {
            report(4, 92, "Removing saved settings & local data...");
            clean &= Try(() => { if (Directory.Exists(Settings.Dir)) Directory.Delete(Settings.Dir, true); });
        }

        Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        report(5, 100, clean ? "Uninstall complete!" : "Uninstall finished with a file still in use.");
        return clean;
    }

    public static int Remove(int pid, string exe) { return Remove(pid, exe, false); }

    public static int Remove(int pid, string exe, bool keepSettings)
    {
        if (Settings.Testing)
        {
            bool ok = DoRemove(pid, exe, keepSettings, (st, p, s) => { });
            try { MoveFileEx(Me, null, MOVEFILE_DELAY_UNTIL_REBOOT); } catch (Exception) { }
            return ok ? 0 : 1;
        }

        bool clean = true;
        var app = new Application();
        var w = (Window)XamlReader.Parse(App.Res("Uninstall.xaml"));
        bool busy = true;
        int currentStep = 1;

        FluentShell.WireChrome(w, delegate
        {
            if (busy)
            {
                FluentShell.SetProgressBarTone(w, true);
                FluentShell.UpdateSteps(w, currentStep, true);
            }
        }, delegate { return !busy; });
        FluentShell.LoadHeroIcon(w, "LiquidMetalDock.ico");

        var ver = (TextBlock)w.FindName("VersionText");
        ver.Text = Update.Mine.ToString();
        var headline = (TextBlock)w.FindName("Headline");
        var closeBtn = (Button)w.FindName("CloseBtn");
        var confirmView = (StackPanel)w.FindName("ConfirmView");
        var confirmFooter = (DockPanel)w.FindName("ConfirmFooter");
        var progressView = (StackPanel)w.FindName("ProgressView");
        var progressFooter = (DockPanel)w.FindName("ProgressFooter");
        var doneView = (StackPanel)w.FindName("DoneView");
        var doneFooter = (DockPanel)w.FindName("DoneFooter");
        var statusText = (TextBlock)w.FindName("StatusText");
        var progressPct = (TextBlock)w.FindName("ProgressPct");
        var bar = (ProgressBar)w.FindName("Bar");
        var step4Text = (TextBlock)w.FindName("Step4Text");
        var doneTitle = (TextBlock)w.FindName("DoneTitle");
        var doneSubtitle = (TextBlock)w.FindName("DoneSubtitle");
        var doneNote = (TextBlock)w.FindName("DoneNote");
        var doneBadge = (Border)w.FindName("DoneBadge");
        var doneIcon = (TextBlock)w.FindName("DoneIcon");
        var openDataBtn = (Button)w.FindName("OpenDataBtn");
        var doneCloseBtn = (Button)w.FindName("DoneCloseBtn");

        headline.Text = "Uninstalling Liquid Metal Dock\u2026";
        step4Text.Text = keepSettings ? "Keep settings folder as requested" : "Remove saved settings & local data";
        confirmView.Visibility = Visibility.Collapsed;
        confirmFooter.Visibility = Visibility.Collapsed;
        progressView.Visibility = Visibility.Visible;
        progressFooter.Visibility = Visibility.Visible;
        closeBtn.IsEnabled = false;
        FluentShell.SetProgressBarTone(w, true);
        FluentShell.UpdateSteps(w, 1, true);

        w.Loaded += async delegate
        {
            clean = await Task.Run(() => DoRemove(pid, exe, keepSettings, (step, pct, msg) =>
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

            progressView.Visibility = Visibility.Collapsed;
            progressFooter.Visibility = Visibility.Collapsed;
            headline.Text = "Liquid Metal Dock uninstalled";

            if (clean)
            {
                doneTitle.Text = "Uninstalled cleanly";
                doneSubtitle.Text = keepSettings
                    ? "Your normal Windows taskbar is back. Your settings were kept at: " + Settings.Dir
                    : "Your normal Windows taskbar is back. Your personal apps and files were not touched.";
                doneNote.Text = "Thanks for trying Liquid Metal Dock.";
                if (keepSettings && Directory.Exists(Settings.Dir)) openDataBtn.Visibility = Visibility.Visible;
            }
            else
            {
                doneBadge.Background = (Brush)w.Resources["ErrorSoftBg"];
                doneIcon.Text = "\uEA39";
                doneIcon.Foreground = (Brush)w.Resources["ErrorBrush"];
                doneTitle.Text = "Uninstalled (file still in use)";
                doneSubtitle.Text = "After restarting Windows, you can delete: " + Settings.Dir;
                doneNote.Text = "Your normal Windows taskbar is back.";
                if (Directory.Exists(Settings.Dir)) openDataBtn.Visibility = Visibility.Visible;
            }

            FluentShell.AnimateFadeIn(doneView);
            doneFooter.Visibility = Visibility.Visible;
        };

        openDataBtn.Click += delegate
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Settings.Dir + "\"") { UseShellExecute = true }); } catch { }
        };
        doneCloseBtn.Click += delegate { w.Close(); };
        w.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (busy) e.Cancel = true; };

        app.Run(w);
        try { MoveFileEx(Me, null, MOVEFILE_DELAY_UNTIL_REBOOT); } catch (Exception) { }
        return clean ? 0 : 1;
    }
}
