namespace FuryOptimizator;

internal sealed class Preset
{
    public string Key { get; init; } = "";
    public string Title { get; init; } = "";
    public string Short { get; init; } = "";
    public int Level { get; init; }
    public string[] Ids { get; init; } = Array.Empty<string>();
    public bool IncludeExtras { get; init; }
    public int Count => Ids.Length;
}

/// <summary>Optimization levels. Each next level is a strict superset of the previous one.</summary>
internal static class Presets
{
    private static readonly string[] MinIds =
    {
        "game_mode", "mouse_accel", "game_dvr", "visual_fx", "menu_delay",
    };

    private static readonly string[] MediumIds = MinIds.Concat(new[]
    {
        "power_plan", "power_usb_pcie", "transparency", "nagle", "net_throttling",
    }).ToArray();

    public static readonly Preset Min = new()
    {
        Key = "min", Level = 1, Title = "МИНИМАЛЬНАЯ",
        Short = "5 пунктов · без перезагрузки",
        Ids = MinIds,
    };

    public static readonly Preset Medium = new()
    {
        Key = "medium", Level = 2, Title = "СРЕДНЯЯ",
        Short = "10 пунктов · без перезагрузки",
        Ids = MediumIds,
    };

    public static readonly Preset Max = new()
    {
        Key = "max", Level = 3, Title = "МАКСИМАЛЬНАЯ",
        Short = "13 пунктов + очистка",
        Ids = Tweaks.All.Select(t => t.Id).ToArray(),
        IncludeExtras = true,
    };

    public static readonly Preset[] All = { Min, Medium, Max };
}
