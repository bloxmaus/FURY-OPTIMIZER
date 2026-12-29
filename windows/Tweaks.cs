namespace FuryOptimizator;

internal sealed class Tweak
{
    public string Id { get; init; } = "";
    public string Group { get; init; } = "";
    public string Title { get; init; } = "";
    public string Desc { get; init; } = "";
    public bool DefaultOn { get; init; }
    public bool Reboot { get; init; }
    public Action<Engine, Action<string>> Apply { get; init; }
}

internal static class Tweaks
{
    public const string GroupPower = "Питание и производительность";
    public const string GroupInput = "Ввод и задержка";
    public const string GroupSystem = "Система и отзывчивость";
    public const string GroupNet = "Сеть (онлайн-игры)";

    private const string UltimatePerf = "e9a42b02-d5df-448d-aa00-03f14749eb61";
    private const string HighPerf = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

    private const string UsbSub = "2a737441-1930-4402-8d77-b2bebba308a3";
    private const string UsbSet = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226";
    private const string PcieSub = "501a4d13-42af-4429-9fd1-a8218c268e20";
    private const string PcieSet = "ee12f906-d277-404b-b6da-e5fa1a576df5";

    public static readonly List<Tweak> All = new()
    {
        new Tweak
        {
            Id = "power_plan", Group = GroupPower, DefaultOn = true,
            Title = "План питания «Максимальная производительность»",
            Desc = "Создаёт и включает схему Ultimate Performance (или High Performance, если первая недоступна). Процессор не сбрасывает частоты, меньше микрофризов.",
            Apply = (e, log) =>
            {
                if (string.IsNullOrEmpty(e.Backup.PowerScheme))
                {
                    e.Backup.PowerScheme = e.GetActiveScheme();
                    log("Текущая схема питания сохранена в резервную копию");
                }
                string guid = null;
                foreach (var tpl in new[] { UltimatePerf, HighPerf })
                {
                    var (code, outp) = Exec.Run("powercfg", $"-duplicatescheme {tpl}");
                    guid = code == 0 ? Exec.FindGuid(outp) : null;
                    if (guid != null)
                    {
                        log(tpl == UltimatePerf ? "Создана схема «Максимальная производительность»" : "Создана схема «Высокая производительность»");
                        break;
                    }
                }
                guid ??= HighPerf;
                var (c2, o2) = Exec.Run("powercfg", $"/setactive {guid}");
                if (c2 != 0) throw new InvalidOperationException("powercfg /setactive: " + o2.Trim());
                log("Активный план питания переключён на максимальную производительность");
            }
        },
        new Tweak
        {
            Id = "power_usb_pcie", Group = GroupPower, DefaultOn = true,
            Title = "Запрет энергосбережения USB и PCI Express",
            Desc = "Отключает «Выборочную приостановку USB» и энергосбережение линии PCIe (ASPM) в активной схеме питания — меньше задержек на мышке/клавиатуре и стабильнее частота видеокарты.",
            Apply = (e, log) =>
            {
                e.EnsurePowerValue(UsbSub, UsbSet);
                e.EnsurePowerValue(PcieSub, PcieSet);
                e.SetPowerValue(UsbSub, UsbSet, 0, 0);
                e.SetPowerValue(PcieSub, PcieSet, 0, 0);
                Exec.Run("powercfg", "/setactive SCHEME_CURRENT");
                log("USB selective suspend и PCIe ASPM отключены (AC/DC)");
            }
        },
        new Tweak
        {
            Id = "win32_prio", Group = GroupPower, DefaultOn = true,
            Title = "Агрессивное распределение процессора в пользу активного приложения",
            Desc = "Win32PrioritySeparation = 38 (0x26): короткие кванты для окна игры и длинные — для фоновых задач. Применяется сразу, действует до перезагрузки.",
            Apply = (e, log) =>
            {
                e.SetDword(@"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38);
                log("Win32PrioritySeparation = 38");
            }
        },
        new Tweak
        {
            Id = "game_mode", Group = GroupPower, DefaultOn = true,
            Title = "Игровой режим Windows",
            Desc = "Включает Game Mode: Windows приостанавливает фоновые задачи и обновления, пока вы играете.",
            Apply = (e, log) =>
            {
                e.SetDword(@"HKCU\Software\Microsoft\GameBar", "AutoGameModeEnabled", 1);
                e.SetDword(@"HKCU\Software\Microsoft\GameBar", "AllowAutoGameMode", 1);
                log("Игровой режим включён");
            }
        },
        new Tweak
        {
            Id = "hw_sched", Group = GroupPower, DefaultOn = false, Reboot = true,
            Title = "Аппаратное планирование GPU (HAGS) — нужна перезагрузка",
            Desc = "HwSchMode = 2: очередь GPU обрабатывается силами видеокарты, а не планировщиком Windows. Снижает задержку вывода кадров. Требуется перезагрузка ПК.",
            Apply = (e, log) =>
            {
                if (Environment.OSVersion.Version.Build < 19041) { log("HAGS: требуется Windows 10 2004+ — пропущено"); return; }
                e.SetDword(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2);
                log("HAGS включён (перезагрузите ПК для применения)");
            }
        },

        new Tweak
        {
            Id = "mouse_accel", Group = GroupInput, DefaultOn = true,
            Title = "Отключить ускорение мыши",
            Desc = "Убирает «повышенную точность указателя»: движение мыши 1:1, предсказуемый прицел. Применяется сразу, без перезахода в систему.",
            Apply = (e, log) =>
            {
                e.SetString(@"HKCU\Control Panel\Mouse", "MouseSpeed", "0");
                e.SetString(@"HKCU\Control Panel\Mouse", "MouseThreshold1", "0");
                e.SetString(@"HKCU\Control Panel\Mouse", "MouseThreshold2", "0");
                Native.SystemParametersInfo(Native.SPI_SETMOUSE, 0, new[] { 0, 0, 0 }, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
                Native.SystemParametersInfo(Native.SPI_SETMOUSESPEED, 10, IntPtr.Zero, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
                log("Ускорение мыши отключено");
            }
        },
        new Tweak
        {
            Id = "game_dvr", Group = GroupInput, DefaultOn = true,
            Title = "Отключить Game DVR / фоновую запись и оптимизации полного экрана",
            Desc = "Фоновая запись Xbox Game DVR съедает FPS и добавляет лаг. Также включается прямой полноэкранный вывод (FSE) для игр — минимальная задержка кадра.",
            Apply = (e, log) =>
            {
                const string gc = @"HKCU\System\GameConfigStore";
                e.SetDword(gc, "GameDVR_Enabled", 0);
                e.SetDword(gc, "GameDVR_FSEBehaviorMode", 2);
                e.SetDword(gc, "GameDVR_HonorUserFSEBehaviorMode", 1);
                e.SetDword(gc, "GameDVR_DXGIHonorFSEWindowsCompatible", 1);
                e.SetDword(gc, "GameDVR_FSEBehavior", 2);
                const string gd = @"HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR";
                e.SetDword(gd, "AppCaptureEnabled", 0);
                e.SetDword(gd, "HistoricalCaptureEnabled", 0);
                e.SetDword(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0);
                log("Game DVR и фоновая запись отключены, игры в режиме прямого полного экрана");
            }
        },

        new Tweak
        {
            Id = "visual_fx", Group = GroupSystem, DefaultOn = true,
            Title = "Визуальные эффекты: «Обеспечить наилучшее быстродействие»",
            Desc = "Отключает анимации окон, тени и сглаживание шрифтов. Рабочий стол и проводник реагируют заметно быстрее, ресурсы уходят игре.",
            Apply = (e, log) =>
            {
                e.SetDword(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2);
                Native.SystemParametersInfo(Native.SPI_SETUIEFFECTS, 0, IntPtr.Zero, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
                log("Визуальные эффекты переведены в режим максимального быстродействия");
            }
        },
        new Tweak
        {
            Id = "menu_delay", Group = GroupSystem, DefaultOn = true,
            Title = "Мгновенное открытие меню (задержка 0 мс)",
            Desc = "MenuShowDelay = 0: меню и подменю раскрываются без задержки в 400 мс.",
            Apply = (e, log) =>
            {
                e.SetString(@"HKCU\Control Panel\Desktop", "MenuShowDelay", "0");
                log("Задержка меню = 0 мс");
            }
        },
        new Tweak
        {
            Id = "transparency", Group = GroupSystem, DefaultOn = true,
            Title = "Отключить прозрачность окон",
            Desc = "Убирает размытие фона (Mica/Acrylic) — видеокарта не тратит ресурсы на интерфейс. Применится после перезапуска проводника или повторного входа.",
            Apply = (e, log) =>
            {
                e.SetDword(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0);
                log("Прозрачность Windows отключена");
            }
        },
        new Tweak
        {
            Id = "telemetry", Group = GroupSystem, DefaultOn = false,
            Title = "Отключить службу телеметрии (DiagTrack)",
            Desc = "Служба «Обмен данными с пользователем и телеметрия» постоянно пишет статистику на диск. Отключается и останавливается; фоновые службы Windows продолжат работать.",
            Apply = (e, log) =>
            {
                const string svc = @"HKLM\SYSTEM\CurrentControlSet\Services\DiagTrack";
                if (!Reg.ReadState(svc, "Start").Exists)
                {
                    log("Служба телеметрии DiagTrack отсутствует в этой сборке Windows — пропущено");
                    return;
                }
                e.SetDword(svc, "Start", 4);
                Exec.Run("sc", "stop DiagTrack");
                log("Служба телеметрии DiagTrack отключена");
            }
        },

        new Tweak
        {
            Id = "nagle", Group = GroupNet, DefaultOn = true,
            Title = "Отключить алгоритм Нейгла (TCP NoDelay) на всех интерфейсах",
            Desc = "Пакеты игры отправляются сразу, а не накапливаются. Снижает сетевую задержку (ping) в онлайн-играх. Действует после перезагрузки или переподключения сети.",
            Apply = (e, log) =>
            {
                const string root = @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
                int count = 0;
                foreach (var sub in Reg.GetSubKeyNames(root))
                {
                    string p = root + "\\" + sub;
                    e.SetDword(p, "TcpAckFrequency", 1);
                    e.SetDword(p, "TCPNoDelay", 1);
                    e.SetDword(p, "TcpDelAckTicks", 0);
                    count++;
                }
                log($"Nagle отключён на {count} сетевых интерфейс(ах)");
            }
        },
        new Tweak
        {
            Id = "net_throttling", Group = GroupNet, DefaultOn = true,
            Title = "Снять троттлинг сети и поднять приоритет игр в планировщике MMCSS",
            Desc = "NetworkThrottlingIndex отключает ограничение сети для мультимедиа, SystemResponsiveness отдаёт играм 90% ресурсов планировщика, задаче «Games» выставляется высокий приоритет GPU/CPU.",
            Apply = (e, log) =>
            {
                const string sp = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
                e.SetDword(sp, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF));
                e.SetDword(sp, "SystemResponsiveness", 10);
                const string games = sp + @"\Tasks\Games";
                e.SetDword(games, "GPU Priority", 8);
                e.SetDword(games, "Priority", 6);
                e.SetString(games, "Scheduling Category", "High");
                e.SetString(games, "SFIO Priority", "High");
                log("Сетевой троттлинг снят, приоритет игр MMCSS повышен");
            }
        },
    };

    public static string[] Groups => new[] { GroupPower, GroupInput, GroupSystem, GroupNet };

    public static Tweak Get(string id) => All.First(t => t.Id == id);
}
