using System.Text;
using System.Text.Json;

namespace FuryOptimizator;

internal sealed class BackupStore
{
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public Dictionary<string, RegValueState> Reg { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string PowerScheme { get; set; }
    /// <summary>key = "subgroup|setting" -> [ac, dc]</summary>
    public Dictionary<string, int[]> PowerValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> AppliedTweaks { get; set; } = new();
}

internal sealed class Engine
{
    private const char Sep = '\u0001';

    public BackupStore Backup { get; private set; } = new();
    public string DataDir { get; }
    public string BackupFile => Path.Combine(DataDir, "backup.json");
    public string LogFile => Path.Combine(DataDir, "fury.log");
    public string ConfigDir { get; }
    public string ConfigFile => Path.Combine(ConfigDir, "settings.json");
    public event Action<string> OnLog;
    private readonly object _logLock = new();

    public Engine()
    {
        DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "FuryOptimizator");
        ConfigDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FuryOptimizator");
        try { Directory.CreateDirectory(DataDir); } catch { }
        try { Directory.CreateDirectory(ConfigDir); } catch { }
        LoadBackup();
    }

    public static bool IsAdmin()
    {
        try
        {
            using var id = System.Security.Principal.WindowsIdentity.GetCurrent();
            var p = new System.Security.Principal.WindowsPrincipal(id);
            return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    public void Log(string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        lock (_logLock)
        {
            try { File.AppendAllText(LogFile, line + Environment.NewLine, Encoding.UTF8); } catch { }
            OnLog?.Invoke(line);
        }
    }

    public void LoadBackup()
    {
        try
        {
            if (File.Exists(BackupFile))
            {
                var b = JsonSerializer.Deserialize<BackupStore>(File.ReadAllText(BackupFile));
                if (b != null) Backup = b;
            }
        }
        catch { Backup = new BackupStore(); }
        Backup.Reg ??= new(StringComparer.OrdinalIgnoreCase);
        Backup.PowerValues ??= new(StringComparer.OrdinalIgnoreCase);
        Backup.AppliedTweaks ??= new();
    }

    public void SaveBackup()
    {
        try
        {
            var json = JsonSerializer.Serialize(Backup, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(BackupFile, json);
        }
        catch (Exception ex) { Log("Не удалось сохранить резервную копию: " + ex.Message); }
    }

    // ---------------- Registry helpers with backup ----------------

    private static string Key(string path, string name) => path + Sep + name;

    public void EnsureReg(string path, string name)
    {
        string k = Key(path, name);
        if (Backup.Reg.ContainsKey(k)) return;
        Backup.Reg[k] = Reg.ReadState(path, name);
    }

    public void SetDword(string path, string name, int value)
    {
        EnsureReg(path, name);
        Reg.WriteState(path, name, new RegValueState { Exists = true, Kind = "DWord", Data = value.ToString() });
    }

    public void SetString(string path, string name, string value, bool expand = false)
    {
        EnsureReg(path, name);
        Reg.WriteState(path, name, new RegValueState { Exists = true, Kind = expand ? "ExpandString" : "String", Data = value ?? "" });
    }

    public int? GetDword(string path, string name)
    {
        var st = Reg.ReadState(path, name);
        if (!st.Exists || st.Kind != "DWord") return null;
        return int.TryParse(st.Data, out int v) ? v : null;
    }

    public string GetString(string path, string name)
    {
        var st = Reg.ReadState(path, name);
        return st.Exists ? st.Data : null;
    }

    // ---------------- Power helpers ----------------

    public string GetActiveScheme()
    {
        var (_, outp) = Exec.Run("powercfg", "/getactivescheme");
        return Exec.FindGuid(outp);
    }

    public int[] QueryPowerValue(string subgroup, string setting)
    {
        var (_, outp) = Exec.Run("powercfg", $"/query SCHEME_CURRENT {subgroup} {setting}");
        var m = Exec.Hex8Rx.Matches(outp);
        if (m.Count < 2) return null;
        return new[]
        {
            Convert.ToInt32(m[0].Groups[1].Value, 16),
            Convert.ToInt32(m[1].Groups[1].Value, 16),
        };
    }

    public void EnsurePowerValue(string subgroup, string setting)
    {
        string k = subgroup + "|" + setting;
        if (Backup.PowerValues.ContainsKey(k)) return;
        var v = QueryPowerValue(subgroup, setting);
        if (v != null) Backup.PowerValues[k] = v;
    }

    public void SetPowerValue(string subgroup, string setting, int ac, int dc)
    {
        Exec.Run("powercfg", $"/setacvalueindex SCHEME_CURRENT {subgroup} {setting} {ac}");
        Exec.Run("powercfg", $"/setdcvalueindex SCHEME_CURRENT {subgroup} {setting} {dc}");
    }

    // ---------------- Full restore ----------------

    public (int Restored, int Failed) RestoreAll()
    {
        int ok = 0, fail = 0;

        // 1) Power values on the currently active scheme (which is the scheme they were applied to)
        if (Backup.PowerValues.Count > 0)
        {
            foreach (var kv in Backup.PowerValues.ToList())
            {
                try
                {
                    var parts = kv.Key.Split('|');
                    int ac = kv.Value.Length > 0 ? kv.Value[0] : 0;
                    int dc = kv.Value.Length > 1 ? kv.Value[1] : 0;
                    Exec.Run("powercfg", $"/setacvalueindex SCHEME_CURRENT {parts[0]} {parts[1]} {ac}");
                    Exec.Run("powercfg", $"/setdcvalueindex SCHEME_CURRENT {parts[0]} {parts[1]} {dc}");
                    ok++;
                }
                catch { fail++; }
            }
            Exec.Run("powercfg", "/setactive SCHEME_CURRENT");
            Backup.PowerValues.Clear();
        }

        // 2) Original power scheme
        if (!string.IsNullOrEmpty(Backup.PowerScheme))
        {
            var (code, _) = Exec.Run("powercfg", $"/setactive {Backup.PowerScheme}");
            if (code == 0) ok++; else fail++;
            Backup.PowerScheme = null;
        }

        // 3) Registry values
        var servicesToStart = new List<string>();
        foreach (var kv in Backup.Reg.ToList())
        {
            try
            {
                int idx = kv.Key.LastIndexOf(Sep);
                if (idx <= 0) continue;
                string path = kv.Key[..idx];
                string name = kv.Key[(idx + 1)..];
                // skip values that already match the backup (e.g. a tweak failed and never changed anything)
                if (!StatesEqual(Reg.ReadState(path, name), kv.Value))
                    Reg.WriteState(path, name, kv.Value);
                ok++;
                if (name == "Start" && path.StartsWith("HKLM\\SYSTEM\\CurrentControlSet\\Services\\", StringComparison.OrdinalIgnoreCase)
                    && kv.Value.Exists && kv.Value.Data == "2")
                {
                    string svc = path["HKLM\\SYSTEM\\CurrentControlSet\\Services\\".Length..];
                    if (!svc.Contains('\\')) servicesToStart.Add(svc);
                }
            }
            catch (Exception ex)
            {
                fail++;
                Log("Ошибка отката: " + ex.Message);
            }
        }
        Backup.Reg.Clear();

        foreach (var svc in servicesToStart.Distinct(StringComparer.OrdinalIgnoreCase))
            Exec.Run("sc", $"start \"{svc}\"");

        Backup.AppliedTweaks.Clear();
        Backup.CreatedAt = DateTime.Now;
        SaveBackup();
        return (ok, fail);
    }

    public bool HasBackupData =>
        Backup.Reg.Count > 0 || Backup.PowerValues.Count > 0 || !string.IsNullOrEmpty(Backup.PowerScheme);

    private static bool StatesEqual(RegValueState a, RegValueState b)
    {
        if (a.Exists != b.Exists) return false;
        if (!a.Exists) return true;
        return string.Equals(a.Kind, b.Kind, StringComparison.OrdinalIgnoreCase)
            && string.Equals(a.Data, b.Data, StringComparison.Ordinal);
    }

    /// <summary>Re-applies restored mouse / visual-effects values at runtime (no re-login needed).</summary>
    public static void ApplyRestoredRuntimeSettings()
    {
        try
        {
            var t1 = Reg.ReadState(@"HKCU\Control Panel\Mouse", "MouseThreshold1");
            var t2 = Reg.ReadState(@"HKCU\Control Panel\Mouse", "MouseThreshold2");
            var sp = Reg.ReadState(@"HKCU\Control Panel\Mouse", "MouseSpeed");
            int v1 = t1.Exists && int.TryParse(t1.Data, out int a) ? a : 6;
            int v2 = t2.Exists && int.TryParse(t2.Data, out int b) ? b : 10;
            int accel = sp.Exists ? (sp.Data == "1" ? 1 : 0) : 1;
            Native.SystemParametersInfo(Native.SPI_SETMOUSE, 0, new[] { v1, v2, accel }, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
            Native.SystemParametersInfo(Native.SPI_SETMOUSESPEED, 10, IntPtr.Zero, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);

            var vfx = Reg.ReadState(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting");
            bool bestPerf = vfx.Exists && vfx.Kind == "DWord" && vfx.Data == "2";
            Native.SystemParametersInfo(Native.SPI_SETUIEFFECTS, bestPerf ? 0u : 1u, IntPtr.Zero, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
        }
        catch { }
    }

    // ---------------- UI settings (non-critical) ----------------

    public Dictionary<string, bool> LoadUiSettings()
    {
        try
        {
            if (File.Exists(ConfigFile))
                return JsonSerializer.Deserialize<Dictionary<string, bool>>(File.ReadAllText(ConfigFile)) ?? new();
        }
        catch { }
        return new();
    }

    public void SaveUiSettings(Dictionary<string, bool> data)
    {
        try { File.WriteAllText(ConfigFile, JsonSerializer.Serialize(data)); } catch { }
    }
}
