using System.Diagnostics;
using System.Text;

namespace FuryOptimizator;

internal static class SysInfo
{
    public static string CpuName()
    {
        try
        {
            var v = Reg.GetValue(@"HKLM\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString") as string;
            return (v ?? "Неизвестный процессор").Trim();
        }
        catch { return "Неизвестный процессор"; }
    }

    public static int CpuThreads => Environment.ProcessorCount;

    public static (ulong TotalMb, ulong FreeMb) Ram()
    {
        var m = new Native.MEMORYSTATUSEX { dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Native.MEMORYSTATUSEX>() };
        if (Native.GlobalMemoryStatusEx(ref m))
            return (m.ullTotalPhys / 1024 / 1024, m.ullAvailPhys / 1024 / 1024);
        return (0, 0);
    }

    public static string GpuName()
    {
        try
        {
            const string root = @"HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
            var names = new List<string>();
            foreach (var sub in Reg.GetSubKeyNames(root))
            {
                if (sub.Length != 4 || !sub.All(char.IsDigit)) continue;
                var d = Reg.GetValue(root + "\\" + sub, "DriverDesc") as string;
                if (!string.IsNullOrWhiteSpace(d) && !names.Contains(d)) names.Add(d);
            }
            return names.Count > 0 ? string.Join(" / ", names) : "Видеокарта не определена";
        }
        catch { return "Видеокарта не определена"; }
    }

    public static string OsName()
    {
        try
        {
            string product = Reg.GetValue(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName") as string ?? "Windows";
            string build = Reg.GetValue(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber") as string ?? Environment.OSVersion.Version.Build.ToString();
            string disp = Reg.GetValue(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion") as string;
            string ubr = Reg.GetValue(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "UBR")?.ToString();
            if (int.TryParse(build, out int b) && b >= 22000 && product.Contains("Windows 10"))
                product = product.Replace("Windows 10", "Windows 11");
            return $"{product} {(string.IsNullOrEmpty(disp) ? "" : disp)} (сборка {build}{(string.IsNullOrEmpty(ubr) ? "" : "." + ubr)})".Trim();
        }
        catch { return Environment.OSVersion.VersionString; }
    }

    public static string PowerPlanName(Engine e)
    {
        var guid = e.GetActiveScheme();
        if (guid == null) return "неизвестно";
        var (_, outp) = Exec.Run("powercfg", "/list");
        foreach (var line in outp.Split('\n'))
        {
            if (line.Contains(guid, StringComparison.OrdinalIgnoreCase))
            {
                // format: Power Scheme GUID: xxxx  (Name)
                int a = line.IndexOf('(');
                int b = line.LastIndexOf(')');
                if (a >= 0 && b > a) return line[(a + 1)..b].Trim();
            }
        }
        return guid;
    }
}

internal static class Cleanup
{
    public static long CalcTempSize()
    {
        long total = 0;
        foreach (var dir in TempDirs())
        {
            try
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                {
                    try { total += new FileInfo(f).Length; } catch { }
                }
            }
            catch { }
        }
        return total;
    }

    private static IEnumerable<string> TempDirs()
    {
        yield return Path.GetTempPath();
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps");
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "Windows", "WER", "ReportQueue");
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "Windows", "WER", "ReportArchive");
    }

    public static (long Freed, int Files) CleanTemp(Action<string> log)
    {
        long freed = 0;
        int files = 0;
        string self = Path.GetDirectoryName(Environment.ProcessPath ?? "") ?? "";
        foreach (var dir in TempDirs())
        {
            if (!Directory.Exists(dir)) continue;
            if (string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                // keep our own running directory intact (single-file extraction)
                if (!string.IsNullOrEmpty(self) && self.StartsWith(Path.GetFullPath(dir), StringComparison.OrdinalIgnoreCase)) continue;
            }
            try
            {
                foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).ToList())
                {
                    // never touch the .NET single-file extraction folder (%TEMP%\.net\...)
                    if (f.IndexOf("\\.net\\", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    try
                    {
                        long len = new FileInfo(f).Length;
                        File.SetAttributes(f, FileAttributes.Normal);
                        File.Delete(f);
                        freed += len;
                        files++;
                    }
                    catch { }
                }
                // remove empty subdirectories
                try
                {
                    foreach (var d in Directory.EnumerateDirectories(dir, "*", SearchOption.AllDirectories).OrderByDescending(x => x.Length).ToList())
                    {
                        try { if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch { }
                    }
                }
                catch { }
            }
            catch { }
        }
        log($"Очистка временных файлов: удалено {files} файл(ов), освобождено {Fmt.Size(freed)}");
        return (freed, files);
    }

    public static void EmptyRecycleBin(Action<string> log)
    {
        uint r = Native.SHEmptyRecycleBin(IntPtr.Zero, null, 0x1 | 0x2 | 0x4);
        log(r == 0 ? "Корзина очищена" : "Корзина уже пуста или недоступна");
    }
}

internal static class Fmt
{
    public static string Size(long bytes)
    {
        if (bytes < 1024) return bytes + " Б";
        if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " КБ";
        if (bytes < 1024L * 1024 * 1024) return (bytes / 1024.0 / 1024.0).ToString("0.0") + " МБ";
        return (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.00") + " ГБ";
    }
}

internal sealed class StartupItem
{
    public string Name { get; set; } = "";
    public string Command { get; set; } = "";
    public string Source { get; set; } = "";       // "HKCU Run", "HKLM Run", "Папка автозагрузки"
    public string RegPath { get; set; } = "";      // registry key path (without name) for run items
    public string FilePath { get; set; } = "";     // file path for startup-folder items
    public string ApprovedKey { get; set; } = "";  // StartupApproved subkey full path
    public bool Enabled { get; set; }
}

internal static class StartupManager
{
    private const string ApprovedRoot = @"\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

    public static List<StartupItem> Load()
    {
        var list = new List<StartupItem>();

        AddRun(list, @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "HKCU\\...\\Run", @"HKCU" + ApprovedRoot + "Run");
        AddRun(list, @"HKLM\Software\Microsoft\Windows\CurrentVersion\Run", "HKLM\\...\\Run", @"HKLM" + ApprovedRoot + "Run");
        AddRun(list, @"HKLM\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "HKLM\\...\\Run (32)", @"HKLM" + ApprovedRoot + "Run32");

        AddFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Автозагрузка (польз.)", @"HKCU" + ApprovedRoot + "StartupFolder");
        AddFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Автозагрузка (общая)", @"HKLM" + ApprovedRoot + "StartupFolder");

        return list.OrderBy(i => i.Source).ThenBy(i => i.Name).ToList();
    }

    private static void AddRun(List<StartupItem> list, string runKey, string source, string approvedKey)
    {
        try
        {
            using var key = Reg.OpenKey(runKey, false);
            if (key == null) return;
            foreach (var name in key.GetValueNames())
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                string cmd = key.GetValue(name)?.ToString() ?? "";
                var item = new StartupItem
                {
                    Name = name,
                    Command = cmd,
                    Source = source,
                    RegPath = runKey,
                    ApprovedKey = approvedKey,
                    Enabled = IsEnabled(approvedKey, name),
                };
                list.Add(item);
            }
        }
        catch { }
    }

    private static void AddFolder(List<StartupItem> list, string folder, string source, string approvedKey)
    {
        try
        {
            if (!Directory.Exists(folder)) return;
            foreach (var f in Directory.GetFiles(folder))
            {
                string name = Path.GetFileName(f);
                if (name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                list.Add(new StartupItem
                {
                    Name = name,
                    Command = f,
                    Source = source,
                    FilePath = f,
                    ApprovedKey = approvedKey,
                    Enabled = IsEnabled(approvedKey, name),
                });
            }
        }
        catch { }
    }

    private static bool IsEnabled(string approvedKey, string name)
    {
        try
        {
            using var k = Reg.OpenKey(approvedKey, false);
            if (k == null) return true;
            if (k.GetValue(name) is byte[] b && b.Length >= 1)
                return (b[0] & 1) == 0; // 0x02 = enabled, 0x03 = disabled
            return true;
        }
        catch { return true; }
    }

    public static void SetEnabled(StartupItem item, bool enabled)
    {
        var st = Reg.ReadState(item.ApprovedKey, item.Name);
        byte[] data;
        if (st.Exists && st.Kind == "Binary")
        {
            data = Convert.FromBase64String(st.Data);
            if (data.Length < 12) data = new byte[12];
            // keep original FILETIME bytes in the tail, only flip the flag
        }
        else
        {
            data = new byte[12];
            if (enabled)
            {
                // absent value = enabled; store explicit enabled marker to be safe
                data[0] = 0x02;
            }
        }
        data[0] = (byte)(enabled ? 0x02 : 0x03);
        Reg.WriteState(item.ApprovedKey, item.Name, new RegValueState
        {
            Exists = true,
            Kind = "Binary",
            Data = Convert.ToBase64String(data),
        });
        item.Enabled = enabled;
    }
}

internal static class ProcTools
{
    private static readonly HashSet<string> Protected = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Idle", "Registry", "Memory Compression", "smss", "csrss", "wininit", "winlogon",
        "services", "lsass", "lsaiso", "svchost", "fontdrvhost", "dwm", "explorer", "msmpeng",
        "securityhealthservice", "audiodg", "sihost", "ctfmon", "taskhostw", "runtimebroker",
        "startmenuexperiencehost", "searchhost", "shellexperiencehost", "textinputhost",
        "applicationframehost", "dllhost", "conhost", "wudfhost", "spoolsv", "powershell", "pwsh",
        "conhost", "logs", "dllhst3g",
    };

    public static bool CanTouch(string processName) => !Protected.Contains(processName);

    public static void RestartExplorer(Action<string> log)
    {
        try
        {
            foreach (var p in Process.GetProcessesByName("explorer"))
            {
                try { p.Kill(); } catch { }
            }
            log("Проводник перезапущен");
        }
        catch (Exception ex) { log("Не удалось перезапустить проводник: " + ex.Message); }
    }
}
