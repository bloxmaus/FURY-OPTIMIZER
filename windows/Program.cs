using System.Text;

namespace FuryOptimizator;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        Application.ThreadException += (s, e) =>
        {
            LogError(e.Exception);
            MessageBox.Show("Произошла непредвиденная ошибка:\n" + e.Exception.Message, "FURY OPTIMIZATOR",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            if (e.ExceptionObject is Exception ex) LogError(ex);
        };

        if (args.Contains("--selftest"))
        {
            string outFile = ArgAfter(args, "--selftest") ?? Path.Combine(Path.GetTempPath(), "fury_selftest.txt");
            Environment.ExitCode = RunSelfTest(outFile);
            return;
        }

        var form = new MainForm();
        if (args.Contains("--shots"))
        {
            string dir = ArgAfter(args, "--shots") ?? Path.Combine(Path.GetTempPath(), "fury_shots");
            form.Shown += async (s, e) =>
            {
                try
                {
                    await Task.Delay(700);
                    await form.CapturePagesAsync(dir);
                }
                catch (Exception ex) { LogError(ex); }
                form.Close();
            };
        }
        Application.Run(form);
    }

    private static string ArgAfter(string[] args, string flag)
    {
        int i = Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static int RunSelfTest(string outFile)
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== FURY OPTIMIZATOR SELFTEST ===");
        sb.AppendLine("Admin: " + Engine.IsAdmin());
        sb.AppendLine("OS: " + SysInfo.OsName());
        sb.AppendLine("CPU: " + SysInfo.CpuName());
        sb.AppendLine("GPU: " + SysInfo.GpuName());
        var (tot, free) = SysInfo.Ram();
        sb.AppendLine($"RAM: {tot} MB total, {free} MB free");
        var e = new Engine();
        sb.AppendLine("Power before: " + SysInfo.PowerPlanName(e) + " [" + e.GetActiveScheme() + "]");

        int ok = 0, fail = 0;
        foreach (var t in Tweaks.All)
        {
            try
            {
                t.Apply(e, m => sb.AppendLine("    " + m));
                sb.AppendLine("OK   " + t.Id);
                ok++;
            }
            catch (Exception ex)
            {
                sb.AppendLine("FAIL " + t.Id + ": " + ex.Message);
                fail++;
            }
        }
        e.SaveBackup();
        sb.AppendLine($"Applied ok={ok} fail={fail}");
        sb.AppendLine("Backup: reg=" + e.Backup.Reg.Count + ", powerValues=" + e.Backup.PowerValues.Count + ", scheme=" + e.Backup.PowerScheme);
        sb.AppendLine("=== PRESETS ===");
        foreach (var p in Presets.All)
        {
            var unknown = p.Ids.Where(id => Tweaks.All.All(t => t.Id != id)).ToArray();
            sb.AppendLine($"  {p.Key,-6} level={p.Level} count={p.Ids.Length} unknown={unknown.Length} extras={p.IncludeExtras}");
        }
        static bool IsSubset(Preset a, Preset b) => a.Ids.All(id => b.Ids.Contains(id));
        sb.AppendLine("  nesting min<=medium=" + IsSubset(Presets.Min, Presets.Medium) + " medium<=max=" + IsSubset(Presets.Medium, Presets.Max) + " max==all=" + (Presets.Max.Ids.Length == Tweaks.All.Count));
        var origReg = e.Backup.Reg.ToDictionary(k => k.Key, v => new RegValueState { Exists = v.Value.Exists, Kind = v.Value.Kind, Data = v.Value.Data });
        string origScheme = e.Backup.PowerScheme;
        sb.AppendLine("=== BACKUP START ===");
        foreach (var kv in origReg)
        {
            int si = kv.Key.LastIndexOf('\u0001');
            sb.AppendLine($"  {kv.Key[..si]} | {kv.Key[(si + 1)..]} = {(kv.Value.Exists ? kv.Value.Data : "<absent>")}");
        }
        sb.AppendLine("=== BACKUP END ===");
        sb.AppendLine("Power during: " + SysInfo.PowerPlanName(e));
        sb.AppendLine("Check after apply:");
        sb.AppendLine("  Win32PrioritySeparation=" + e.GetDword(@"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation"));
        sb.AppendLine("  MouseSpeed=" + e.GetString(@"HKCU\Control Panel\Mouse", "MouseSpeed"));
        sb.AppendLine("  GameDVR_Enabled=" + e.GetDword(@"HKCU\System\GameConfigStore", "GameDVR_Enabled"));
        sb.AppendLine("  VisualFXSetting=" + e.GetDword(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting"));
        sb.AppendLine("  HwSchMode=" + e.GetDword(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode"));
        sb.AppendLine("  NetworkThrottlingIndex=" + e.GetDword(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex"));
        sb.AppendLine("  SystemResponsiveness=" + e.GetDword(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness"));
        sb.AppendLine("  DiagTrack Start=" + e.GetDword(@"HKLM\SYSTEM\CurrentControlSet\Services\DiagTrack", "Start"));
        sb.AppendLine("  Startup items: " + StartupManager.Load().Count);
        sb.AppendLine("  Processes: " + System.Diagnostics.Process.GetProcesses().Length);

        var (rok, rfail) = e.RestoreAll();
        Engine.ApplyRestoredRuntimeSettings();
        sb.AppendLine($"Restore: ok={rok} fail={rfail}");
        sb.AppendLine("Backup after restore: reg=" + e.Backup.Reg.Count + ", powerValues=" + e.Backup.PowerValues.Count + ", scheme=" + (e.Backup.PowerScheme ?? "null"));
        sb.AppendLine("Power after: " + SysInfo.PowerPlanName(e));
        int mismatches = 0;
        foreach (var kv in origReg)
        {
            int si = kv.Key.LastIndexOf('\u0001');
            string path = kv.Key[..si], name = kv.Key[(si + 1)..];
            var cur = Reg.ReadState(path, name);
            bool same = cur.Exists == kv.Value.Exists && (!cur.Exists || (string.Equals(cur.Kind, kv.Value.Kind, StringComparison.OrdinalIgnoreCase) && cur.Data == kv.Value.Data));
            if (!same)
            {
                mismatches++;
                sb.AppendLine($"MISMATCH {path} | {name}: orig={(kv.Value.Exists ? kv.Value.Data : "<absent>")} now={(cur.Exists ? cur.Data : "<absent>")}");
            }
        }
        string schemeNow = e.GetActiveScheme();
        sb.AppendLine("Restore verify: mismatches=" + mismatches + ", scheme restored=" + (origScheme == null || string.Equals(origScheme, schemeNow, StringComparison.OrdinalIgnoreCase)));
        sb.AppendLine("=== END ===");
        try { File.WriteAllText(outFile, sb.ToString(), Encoding.UTF8); } catch { }
        return fail == 0 ? 0 : 2;
    }

    private static void LogError(Exception ex)
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "FuryOptimizator");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "errors.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\n\n");
        }
        catch { }
    }
}
