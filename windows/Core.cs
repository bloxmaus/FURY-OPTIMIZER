using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace FuryOptimizator;

internal static class Native
{
    [DllImport("dwmapi.dll", PreserveSig = true)]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
    public static extern uint TimeBeginPeriod(uint ms);

    [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
    public static extern uint TimeEndPeriod(uint ms);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfo(uint action, uint uiParam, IntPtr pvParam, uint winIni);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfo(uint action, uint uiParam, int[] pvParam, uint winIni);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfo(uint action, uint uiParam, ref int pvParam, uint winIni);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern uint SHEmptyRecycleBin(IntPtr hwnd, string rootPath, uint flags);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    public const uint SPIF_UPDATEINIFILE = 0x01;
    public const uint SPIF_SENDCHANGE = 0x02;
    public const uint SPI_GETMOUSE = 0x0003;
    public const uint SPI_SETMOUSE = 0x0004;
    public const uint SPI_SETMOUSESPEED = 0x0070;
    public const uint SPI_SETUIEFFECTS = 0x103F;

    [StructLayout(LayoutKind.Sequential)]
    public struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}

internal static class Exec
{
    public static (int Code, string Output) Run(string file, string args, int timeoutMs = 30000)
    {
        try
        {
            var psi = new ProcessStartInfo(file, args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            using var p = Process.Start(psi);
            if (p == null) return (-1, "");
            var outTask = p.StandardOutput.ReadToEndAsync();
            var errTask = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(true); } catch { }
                return (-2, "timeout");
            }
            string text = outTask.GetAwaiter().GetResult() + "\n" + errTask.GetAwaiter().GetResult();
            return (p.ExitCode, text);
        }
        catch (Exception ex)
        {
            return (-1, ex.Message);
        }
    }

    private static readonly Regex GuidRx = new("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}", RegexOptions.Compiled);

    public static string FindGuid(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var m = GuidRx.Match(text);
        return m.Success ? m.Value.ToLowerInvariant() : null;
    }

    public static readonly Regex Hex8Rx = new(@"0x([0-9a-fA-F]{8})", RegexOptions.Compiled);
}

internal enum RegRoot { HKLM, HKCU, HKCR, HKU }

internal static class Reg
{
    public static (RegistryHive Hive, string SubKey) Split(string fullPath)
    {
        int i = fullPath.IndexOf('\\');
        string root = i < 0 ? fullPath : fullPath[..i];
        string rest = i < 0 ? "" : fullPath[(i + 1)..];
        RegistryHive hive = root switch
        {
            "HKLM" => RegistryHive.LocalMachine,
            "HKCU" => RegistryHive.CurrentUser,
            "HKCR" => RegistryHive.ClassesRoot,
            "HKU" => RegistryHive.Users,
            _ => throw new ArgumentException("Unknown registry root: " + root),
        };
        return (hive, rest);
    }

    public static RegistryKey OpenKey(string fullPath, bool writable, bool create = false)
    {
        var (hive, sub) = Split(fullPath);
        var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        if (string.IsNullOrEmpty(sub)) return baseKey;
        if (create) return baseKey.CreateSubKey(sub, writable);
        var k = baseKey.OpenSubKey(sub, writable);
        return k;
    }

    /// <summary>Reads a raw value state (type + data) or null if the value does not exist.</summary>
    public static RegValueState ReadState(string fullPath, string name)
    {
        try
        {
            using var key = OpenKey(fullPath, false);
            if (key == null) return new RegValueState { Exists = false };
            var names = key.GetValueNames();
            if (!names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
                return new RegValueState { Exists = false };
            var kind = key.GetValueKind(name);
            object raw = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            var st = new RegValueState { Exists = true };
            switch (kind)
            {
                case RegistryValueKind.DWord:
                    st.Kind = "DWord";
                    st.Data = raw is int iv ? iv.ToString() : unchecked((int)Convert.ToInt64(raw)).ToString();
                    break;
                case RegistryValueKind.QWord:
                    st.Kind = "QWord";
                    st.Data = Convert.ToUInt64(raw).ToString();
                    break;
                case RegistryValueKind.ExpandString:
                    st.Kind = "ExpandString";
                    st.Data = raw as string ?? "";
                    break;
                case RegistryValueKind.String:
                    st.Kind = "String";
                    st.Data = raw as string ?? "";
                    break;
                case RegistryValueKind.MultiString:
                    st.Kind = "MultiString";
                    st.Data = string.Join("\n", (string[])raw ?? Array.Empty<string>());
                    break;
                case RegistryValueKind.Binary:
                    st.Kind = "Binary";
                    st.Data = Convert.ToBase64String((byte[])raw ?? Array.Empty<byte>());
                    break;
                default:
                    st.Kind = kind.ToString();
                    st.Data = raw?.ToString() ?? "";
                    break;
            }
            return st;
        }
        catch
        {
            return new RegValueState { Exists = false };
        }
    }

    public static void WriteState(string fullPath, string name, RegValueState st)
    {
        if (!st.Exists)
        {
            DeleteValue(fullPath, name);
            return;
        }
        using var key = OpenKey(fullPath, true, create: true);
        if (key == null) throw new InvalidOperationException("Cannot open key " + fullPath);
        object value;
        RegistryValueKind kind;
        switch (st.Kind)
        {
            case "DWord":
                value = int.Parse(st.Data);
                kind = RegistryValueKind.DWord;
                break;
            case "QWord":
                value = ulong.Parse(st.Data);
                kind = RegistryValueKind.QWord;
                break;
            case "ExpandString":
                value = st.Data ?? "";
                kind = RegistryValueKind.ExpandString;
                break;
            case "MultiString":
                value = (st.Data ?? "").Split('\n');
                kind = RegistryValueKind.MultiString;
                break;
            case "Binary":
                value = Convert.FromBase64String(st.Data ?? "");
                kind = RegistryValueKind.Binary;
                break;
            default:
                value = st.Data ?? "";
                kind = RegistryValueKind.String;
                break;
        }
        key.SetValue(name, value, kind);
    }

    public static void DeleteValue(string fullPath, string name)
    {
        try
        {
            using var key = OpenKey(fullPath, true);
            if (key == null) return;
            key.DeleteValue(name, throwOnMissingValue: false);
        }
        catch { }
    }

    public static void DeleteKeyIfEmpty(string fullPath)
    {
        try
        {
            using var key = OpenKey(fullPath, true);
            if (key == null) return;
            if (key.ValueCount == 0 && key.SubKeyCount == 0)
            {
                key.Close();
                var (hive, sub) = Split(fullPath);
                using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
                baseKey.DeleteSubKey(sub, throwOnMissingSubKey: false);
            }
        }
        catch { }
    }

    public static string[] GetSubKeyNames(string fullPath)
    {
        try
        {
            using var key = OpenKey(fullPath, false);
            return key?.GetSubKeyNames() ?? Array.Empty<string>();
        }
        catch { return Array.Empty<string>(); }
    }

    public static string[] GetValueNames(string fullPath)
    {
        try
        {
            using var key = OpenKey(fullPath, false);
            return key?.GetValueNames() ?? Array.Empty<string>();
        }
        catch { return Array.Empty<string>(); }
    }

    public static object GetValue(string fullPath, string name)
    {
        try
        {
            using var key = OpenKey(fullPath, false);
            return key?.GetValue(name);
        }
        catch { return null; }
    }
}

internal sealed class RegValueState
{
    public bool Exists { get; set; }
    public string Kind { get; set; } = "String";
    public string Data { get; set; } = "";
}
