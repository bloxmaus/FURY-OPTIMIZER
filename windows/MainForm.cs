using System.Drawing.Drawing2D;
using System.Reflection;

namespace FuryOptimizator;

internal sealed partial class MainForm : Form
{
    private readonly Engine _engine = new();
    private Dictionary<string, bool> _ui = new();
    private readonly Panel _content = new();
    private readonly Panel _pageDash = new();
    private readonly Panel _pageOpt = new();
    private readonly Panel _pageStartup = new();
    private readonly Panel _pageProc = new();
    private readonly Panel _pageLog = new();
    private NavButton[] _navs = Array.Empty<NavButton>();
    private Control[] _pages = Array.Empty<Control>();
    private readonly List<TweakRow> _tweakRows = new();
    private TextBox _logBox;

    // dashboard
    private StatCard[] _stats = Array.Empty<StatCard>();
    private Chip _chipPower, _chipTimer, _chipBackup;
    private CardPanel _cardBoost, _cardMore;
    private FuryButton _btnBoost, _btnRevert, _btnApply, _btnOptRevert, _btnLogOpen, _btnLogCopy;
    private PresetButton[] _presetBtns = Array.Empty<PresetButton>();
    private CheckRow _chkTimer, _chkClean, _chkBin;
    private Label _dashStatus, _boostTitle, _boostDesc, _boostHint, _moreTitle, _sideBackup;
    private bool _timerOn, _busy;

    // optimize page
    private Panel _optHeader, _optList;
    private Label _optTitle, _optSub;
    private readonly List<(CardPanel Card, int HeaderH, int Rows)> _optCards = new();

    public MainForm()
    {
        Text = "FURY OPTIMIZATOR";
        BackColor = Ui.Bg;
        ForeColor = Ui.Text;
        Font = Ui.Body(9.5f);
        ClientSize = new Size(1180, 730);
        MinimumSize = new Size(1080, 690);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        try
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("FuryOptimizator.app.ico");
            if (s != null) Icon = new Icon(s);
        }
        catch { }

        _ui = _engine.LoadUiSettings();

        BuildSidebar();
        BuildPages();
        _engine.OnLog += AppendLog;

        if (_ui.TryGetValue("timer", out bool timerWasOn) && timerWasOn) _chkTimer.Checked = true;
        _engine.Log("FURY OPTIMIZATOR запущен" + (Engine.IsAdmin() ? " (права администратора)" : " (БЕЗ прав администратора)"));
        ShowPage(0);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int on = 1;
            Native.DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
            int corner = 2;
            Native.DwmSetWindowAttribute(Handle, 33, ref corner, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE
        }
        catch { }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        RefreshStatus();
        LayoutDashboard();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_timerOn)
        {
            Native.TimeEndPeriod(1);
            _timerOn = false;
        }
        _engine.SaveUiSettings(_ui);
        base.OnFormClosing(e);
    }

    private static Label Lbl(string text, Font f, Color c, Color bg) => new()
    {
        Text = text, Font = f, ForeColor = c, BackColor = bg,
        AutoSize = false, UseMnemonic = false,
    };

    // =====================================================================
    //  Sidebar
    // =====================================================================
    private void BuildSidebar()
    {
        var side = new Panel { Dock = DockStyle.Left, Width = 236, BackColor = Color.FromArgb(9, 11, 16) };
        side.Paint += (s, e) =>
        {
            using var p = new Pen(Ui.Border);
            e.Graphics.DrawLine(p, side.Width - 1, 0, side.Width - 1, side.Height);
        };

        var logo = new LogoPanel { Bounds = new Rectangle(0, 0, 236, 112) };
        side.Controls.Add(logo);

        string[] glyphs = { "◉", "⚡", "↗", "▤", "≡" };
        string[] titles = { "ПАНЕЛЬ", "ОПТИМИЗАЦИЯ", "АВТОЗАГРУЗКА", "ПРОЦЕССЫ", "ЖУРНАЛ" };
        _navs = new NavButton[titles.Length];
        for (int i = 0; i < titles.Length; i++)
        {
            int idx = i;
            var b = new NavButton { Glyph = glyphs[i], Text = titles[i], Bounds = new Rectangle(12, 128 + i * 49, 212, 44) };
            b.Click += (s, e) => ShowPage(idx);
            side.Controls.Add(b);
            _navs[i] = b;
        }

        var hint = Lbl("FURY BOOST откатывается одной кнопкой:\nвсе изменения сохраняются в резервной копии.", Ui.Body(8f), Ui.Muted, side.BackColor);
        hint.Bounds = new Rectangle(20, 410, 198, 44);
        side.Controls.Add(hint);

        var ver = Lbl("FURY OPTIMIZATOR  v1.1.0", Ui.Body(8f), Ui.Muted, side.BackColor);
        var admin = Lbl(Engine.IsAdmin() ? "● ПРАВА АДМИНИСТРАТОРА" : "● БЕЗ ПРАВ АДМИНИСТРАТОРА", Ui.Body(8f, FontStyle.Bold),
            Engine.IsAdmin() ? Ui.Good : Ui.Warn, side.BackColor);
        _sideBackup = Lbl("Резервная копия пуста", Ui.Body(8f), Ui.Muted, side.BackColor);
        side.Controls.AddRange(new Control[] { ver, admin, _sideBackup });

        side.Resize += (s, e) =>
        {
            ver.Top = side.Height - 28;
            admin.Top = side.Height - 48;
            _sideBackup.Top = side.Height - 68;
        };
        ver.Bounds = new Rectangle(20, side.Height - 28, 200, 18);
        admin.Bounds = new Rectangle(20, side.Height - 48, 210, 18);
        _sideBackup.Bounds = new Rectangle(20, side.Height - 68, 200, 18);

        Controls.Add(side);
        _content.Dock = DockStyle.Fill;
        _content.BackColor = Ui.Bg;
        Controls.Add(_content);
        _content.BringToFront();
    }

    // =====================================================================
    //  Pages
    // =====================================================================
    private void BuildPages()
    {
        BuildDashboard();
        BuildOptimizePage();
        BuildStartupPage();
        BuildProcessesPage();
        BuildLogPage();

        _pages = new Control[] { _pageDash, _pageOpt, _pageStartup, _pageProc, _pageLog };
        foreach (var p in _pages)
        {
            p.Dock = DockStyle.Fill;
            p.Visible = false;
            _content.Controls.Add(p);
        }
    }

    private void ShowPage(int i)
    {
        for (int n = 0; n < _pages.Length; n++)
        {
            _navs[n].Active = n == i;
            _navs[n].Invalidate();
            _pages[n].Visible = n == i;
        }
        _pages[i].BringToFront();
        if (i == 0) { RefreshStatus(); LayoutDashboard(); }
        else if (i == 2) ReloadStartup();
        else if (i == 3) RefreshProcesses();
    }

    // =====================================================================
    //  Dashboard
    // =====================================================================
    private void BuildDashboard()
    {
        _pageDash.BackColor = Ui.Bg;

        Color[] accents = { Ui.Accent, Ui.Blue, Ui.Good, Ui.Warn };
        _stats = new StatCard[4];
        for (int i = 0; i < 4; i++)
        {
            _stats[i] = new StatCard { Accent = accents[i], BackColor = Ui.Bg };
            _pageDash.Controls.Add(_stats[i]);
        }

        _chipPower = new Chip { Title = "ПЛАН ПИТАНИЯ", Value = "…", DotColor = Ui.Accent2, BackColor = Ui.Bg };
        _chipTimer = new Chip { Title = "ТАЙМЕР РАЗРЕШЕНИЯ 1 мс", Value = "ВЫКЛ", DotColor = Ui.Muted, BackColor = Ui.Bg };
        _chipBackup = new Chip { Title = "РЕЗЕРВНАЯ КОПИЯ", Value = "пусто", DotColor = Ui.Muted, BackColor = Ui.Bg };
        _pageDash.Controls.AddRange(new Control[] { _chipPower, _chipTimer, _chipBackup });

        _cardBoost = new CardPanel { Radius = 16, Stroke = Color.FromArgb(90, 48, 28), Fill = Ui.Panel };
        _boostTitle = Lbl("FURY BOOST", Ui.Header(17f), Ui.Text, Ui.Panel);
        _boostDesc = Lbl("Минимальная — интерфейс и ввод · средняя — плюс питание и сеть · максимальная — все 13 пунктов (+ очистка).\nВсё обратимо кнопкой «Откатить всё»: резервная копия создаётся при первом применении.",
            Ui.Body(8.75f), Ui.Muted, Ui.Panel);

        Color[] presetAccents = { Ui.Blue, Ui.Accent2, Ui.Accent };
        _presetBtns = new PresetButton[Presets.All.Length];
        for (int i = 0; i < Presets.All.Length; i++)
        {
            var p = Presets.All[i];
            var pb = new PresetButton
            {
                Level = p.Level, Text = p.Title, Sub = p.Short,
                AccentColor = presetAccents[i % presetAccents.Length],
            };
            pb.Click += async (s, e) => await RunPreset(p);
            _presetBtns[i] = pb;
        }

        _btnBoost = new FuryButton { Text = "FURY BOOST", Glyph = "⚡", Kind = FuryButtonKind.Primary, TextFont = Ui.Header(12.5f, FontStyle.Bold), Radius = 12 };
        _btnBoost.Click += async (s, e) => await RunBoost(true);
        _btnRevert = new FuryButton { Text = "ОТКАТИТЬ ВСЁ", Glyph = "↺", Kind = FuryButtonKind.Danger, TextFont = Ui.Body(10f, FontStyle.Bold), Radius = 12 };
        _btnRevert.Click += async (s, e) => await RunRevert();
        _boostHint = Lbl("FURY BOOST — применить отмеченное вручную", Ui.Body(8.25f), Ui.Muted, Ui.Panel);
        _boostHint.AutoEllipsis = true;
        _boostHint.TextAlign = ContentAlignment.MiddleLeft;
        _cardBoost.Controls.AddRange(new Control[] { _boostTitle, _boostDesc, _boostHint, _btnBoost, _btnRevert });
        _cardBoost.Controls.AddRange(_presetBtns);
        _pageDash.Controls.Add(_cardBoost);

        _cardMore = new CardPanel { Radius = 16, Fill = Ui.Panel };
        _moreTitle = Lbl("ДОПОЛНИТЕЛЬНО", Ui.Body(8.25f, FontStyle.Bold), Ui.Accent2, Ui.Panel);
        _chkTimer = new CheckRow { Text = "Таймер разрешения 1 мс — снижает задержку ввода, пока открыт FURY OPTIMIZATOR", BackColor = Ui.Panel, Height = 38 };
        _chkTimer.CheckedChanged += (s, e) => SetTimer(_chkTimer.Checked);
        _chkClean = new CheckRow { Text = "Очищать временные файлы и отчёты об ошибках при FURY BOOST", BackColor = Ui.Panel, Height = 38 };
        _chkClean.CheckedChanged += (s, e) => { _ui["clean_temp"] = _chkClean.Checked; _engine.SaveUiSettings(_ui); };
        _chkBin = new CheckRow { Text = "Очищать корзину при FURY BOOST", BackColor = Ui.Panel, Height = 38 };
        _chkBin.CheckedChanged += (s, e) => { _ui["clean_bin"] = _chkBin.Checked; _engine.SaveUiSettings(_ui); };
        _dashStatus = Lbl("", Ui.Body(9f, FontStyle.Bold), Ui.Muted, Ui.Panel);
        _dashStatus.AutoEllipsis = true;
        _cardMore.Controls.AddRange(new Control[] { _moreTitle, _chkTimer, _chkClean, _chkBin, _dashStatus });
        _pageDash.Controls.Add(_cardMore);

        _pageDash.Resize += (s, e) => LayoutDashboard();

        if (_ui.TryGetValue("clean_temp", out bool ct)) _chkClean.Checked = ct;
        if (_ui.TryGetValue("clean_bin", out bool cb)) _chkBin.Checked = cb;
    }

    private void LayoutDashboard()
    {
        int W = _pageDash.ClientSize.Width, H = _pageDash.ClientSize.Height;
        if (W < 300 || H < 240) return;
        int pad = 28, gap = 14;

        int cw = (W - pad * 2 - gap * 3) / 4;
        for (int i = 0; i < 4; i++)
            _stats[i].Bounds = new Rectangle(pad + i * (cw + gap), 24, cw, 96);

        int y = 24 + 96 + gap;
        int backupW = 236, timerW = 196;
        int powerW = W - pad * 2 - backupW - timerW - gap * 2;
        _chipPower.Bounds = new Rectangle(pad, y, powerW, 62);
        _chipTimer.Bounds = new Rectangle(pad + powerW + gap, y, timerW, 62);
        _chipBackup.Bounds = new Rectangle(pad + powerW + gap + timerW + gap, y, backupW, 62);

        y += 62 + gap;
        const int boostH = 204;
        _cardBoost.Bounds = new Rectangle(pad, y, W - pad * 2, boostH);
        int bw = _cardBoost.Width;
        _boostTitle.Bounds = new Rectangle(24, 10, bw - 48, 28);
        _boostDesc.Bounds = new Rectangle(25, 38, bw - 50, 38);

        int pgap = 10;
        int pw = (bw - 48 - pgap * 2) / 3;
        for (int i = 0; i < _presetBtns.Length; i++)
            _presetBtns[i].Bounds = new Rectangle(24 + i * (pw + pgap), 80, pw, 48);

        _btnBoost.Bounds = new Rectangle(24, 136, 300, 48);
        _btnRevert.Bounds = new Rectangle(24 + 300 + 12, 136, 196, 48);
        int hintX = 24 + 300 + 12 + 196 + 16;
        _boostHint.Bounds = new Rectangle(hintX, 136, Math.Max(10, bw - hintX - 24), 48);

        y += boostH + gap;
        int mh = Math.Max(208, H - y - pad);
        _cardMore.Bounds = new Rectangle(pad, y, W - pad * 2, mh);
        int mw = _cardMore.Width;
        _moreTitle.Bounds = new Rectangle(25, 14, mw - 50, 18);
        _chkTimer.Bounds = new Rectangle(22, 42, mw - 44, 38);
        _chkClean.Bounds = new Rectangle(22, 84, mw - 44, 38);
        _chkBin.Bounds = new Rectangle(22, 126, mw - 44, 38);
        _dashStatus.Bounds = new Rectangle(25, mh - 34, mw - 50, 22);
    }

    private void SetDashStatus(string text, Color color)
    {
        _dashStatus.Text = text;
        _dashStatus.ForeColor = color;
    }

    private void SetTimer(bool on)
    {
        if (_timerOn == on) return;
        _timerOn = on;
        if (on)
        {
            Native.TimeBeginPeriod(1);
            _engine.Log("Таймер разрешения 1 мс включён");
        }
        else
        {
            Native.TimeEndPeriod(1);
            _engine.Log("Таймер разрешения 1 мс выключен");
        }
        _chipTimer.Value = on ? "ВКЛ · 1 мс" : "ВЫКЛ";
        _chipTimer.DotColor = on ? Ui.Good : Ui.Muted;
        _chipTimer.Invalidate();
        _ui["timer"] = on;
        _engine.SaveUiSettings(_ui);
    }

    private void RefreshStatus()
    {
        if (IsDisposed || _stats.Length == 0) return;

        _stats[0].Title = "ПРОЦЕССОР";
        _stats[0].Value = SysInfo.CpuName();
        _stats[0].Sub = $"{SysInfo.CpuThreads} потоков · {Environment.MachineName}";
        _stats[0].Invalidate();

        var (tot, free) = SysInfo.Ram();
        _stats[1].Title = "ОПЕРАТИВНАЯ ПАМЯТЬ";
        _stats[1].Value = tot > 0 ? $"{tot / 1024.0:0.0} ГБ" : "н/д";
        _stats[1].Sub = $"{free} МБ свободно";
        _stats[1].Invalidate();

        _stats[2].Title = "ВИДЕОКАРТА";
        _stats[2].Value = SysInfo.GpuName();
        _stats[2].Sub = "Графический адаптер";
        _stats[2].Invalidate();

        _stats[3].Title = "ОПЕРАЦИОННАЯ СИСТЕМА";
        _stats[3].Value = SysInfo.OsName();
        _stats[3].Sub = Engine.IsAdmin() ? "Права администратора" : "Ограниченные права";
        _stats[3].Invalidate();

        _chipPower.Value = SysInfo.PowerPlanName(_engine);
        _chipPower.Invalidate();

        int n = _engine.Backup.Reg.Count + _engine.Backup.PowerValues.Count;
        _chipBackup.Value = n > 0 ? $"{n} параметров" : "пусто";
        _chipBackup.DotColor = n > 0 ? Ui.Good : Ui.Muted;
        _chipBackup.Invalidate();
        _sideBackup.Text = n > 0 ? $"В резервной копии: {n}" : "Резервная копия пуста";

        bool canRevert = _engine.HasBackupData && !_busy;
        _btnRevert.Enabled = canRevert;
        if (_btnOptRevert != null) _btnOptRevert.Enabled = canRevert;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _btnBoost.Enabled = !busy;
        _btnBoost.Text = busy ? "ВЫПОЛНЯЕТСЯ…" : "FURY BOOST";
        _btnBoost.Invalidate();
        foreach (var pb in _presetBtns)
        {
            pb.Enabled = !busy;
            pb.Invalidate();
        }
        if (_btnApply != null)
        {
            _btnApply.Enabled = !busy;
            _btnApply.Text = busy ? "ВЫПОЛНЯЕТСЯ…" : "ПРИМЕНИТЬ ВЫБРАННОЕ";
            _btnApply.Invalidate();
        }
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        RefreshStatus();
    }

    // =====================================================================
    //  Optimize page
    // =====================================================================
    private void BuildOptimizePage()
    {
        _pageOpt.BackColor = Ui.Bg;

        _optHeader = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Ui.Bg };
        _optHeader.Paint += (s, e) =>
        {
            using var pen = new Pen(Ui.Border);
            e.Graphics.DrawLine(pen, 0, _optHeader.Height - 1, _optHeader.Width, _optHeader.Height - 1);
        };
        _pageOpt.Controls.Add(_optHeader);

        _optTitle = Lbl("ОПТИМИЗАЦИЯ", Ui.Header(18f), Ui.Text, Ui.Bg);
        _optTitle.Bounds = new Rectangle(28, 16, 400, 34);
        _optHeader.Controls.Add(_optTitle);

        _optSub = Lbl("Отметьте нужное и нажмите «Применить выбранное».",
            Ui.Body(8.75f), Ui.Muted, Ui.Bg);
        _optSub.Bounds = new Rectangle(29, 54, 600, 20);
        _optSub.AutoEllipsis = true;
        _optHeader.Controls.Add(_optSub);

        _btnApply = new FuryButton { Text = "ПРИМЕНИТЬ ВЫБРАННОЕ", Glyph = "⚡", Kind = FuryButtonKind.Primary, TextFont = Ui.Body(9.5f, FontStyle.Bold), Size = new Size(258, 46) };
        _btnApply.Click += async (s, e) => await RunBoost(false);
        _optHeader.Controls.Add(_btnApply);

        _btnOptRevert = new FuryButton { Text = "ОТКАТ", Glyph = "↺", Kind = FuryButtonKind.Danger, TextFont = Ui.Body(9.5f, FontStyle.Bold), Size = new Size(120, 46) };
        _btnOptRevert.Click += async (s, e) => await RunRevert();
        _optHeader.Controls.Add(_btnOptRevert);

        _optHeader.Resize += (s, e) =>
        {
            _btnOptRevert.Location = new Point(_optHeader.Width - 28 - _btnOptRevert.Width, 23);
            _btnApply.Location = new Point(_btnOptRevert.Left - 12 - _btnApply.Width, 23);
            _optSub.Width = Math.Max(120, _btnApply.Left - 48);
        };

        _optList = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Bg, AutoScroll = true };
        _optList.Resize += (s, e) => LayoutOptimize();
        _pageOpt.Controls.Add(_optList);
        _optList.BringToFront();

        foreach (var group in Tweaks.Groups)
        {
            var groupTweaks = Tweaks.All.Where(t => t.Group == group).ToList();
            if (groupTweaks.Count == 0) continue;
            const int headerH = 52;
            string groupName = group;
            int count = groupTweaks.Count;

            var card = new CardPanel { Radius = 14, Fill = Ui.Panel, Stroke = Ui.Border, Clipped = true };
            card.Paint += (s, e) =>
            {
                var gr = e.Graphics;
                gr.SmoothingMode = SmoothingMode.AntiAlias;
                using (var lb = new LinearGradientBrush(new Rectangle(20, 22, 4, 20), Ui.Accent2, Ui.Accent, 90f))
                using (var p = Ui.RoundRect(new RectangleF(20, 16, 4, 20), 2f))
                    gr.FillPath(lb, p);
                using var hf = Ui.Header(12f, FontStyle.Bold);
                TextRenderer.DrawText(gr, groupName, hf, new Rectangle(34, 14, card.Width - 190, 24), Ui.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                using var cf = Ui.Body(7.75f, FontStyle.Bold);
                TextRenderer.DrawText(gr, $"ПУНКТОВ: {count}", cf, new Rectangle(card.Width - 160, 14, 140, 24), Ui.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };

            foreach (var t in groupTweaks)
            {
                bool on = _ui.TryGetValue("t." + t.Id, out bool saved) ? saved : t.DefaultOn;
                var row = new TweakRow
                {
                    Title = t.Title, Desc = t.Desc, Reboot = t.Reboot, Checked = on, Tag2 = t,
                    BackColor = Ui.Panel, Height = 80,
                };
                row.CheckedChanged += (s2, e2) =>
                {
                    var tr = (TweakRow)s2;
                    var tw = (Tweak)tr.Tag2;
                    _ui["t." + tw.Id] = tr.Checked;
                    _engine.SaveUiSettings(_ui);
                };
                card.Controls.Add(row);
                _tweakRows.Add(row);
            }

            _optCards.Add((card, headerH, count));
            _optList.Controls.Add(card);
        }
        LayoutOptimize();
    }

    private void LayoutOptimize()
    {
        if (_optList == null) return;
        int w = Math.Max(420, _optList.ClientSize.Width - 16);
        int y = 14;
        foreach (var (card, headerH, rows) in _optCards)
        {
            card.Location = new Point(8, y);
            card.Size = new Size(w, headerH + rows * 80 + 12);
            int i = 0;
            foreach (Control c in card.Controls)
            {
                if (c is TweakRow row)
                {
                    row.Location = new Point(0, headerH + i * 80);
                    row.Size = new Size(w, 80);
                    i++;
                }
            }
            y += card.Height + 14;
        }
        _optList.AutoScrollMinSize = new Size(0, y);
    }

    // =====================================================================
    //  Actions
    // =====================================================================
    /// <summary>Checks exactly the tweaks of the chosen level (visible on the "Оптимизация" page).</summary>
    private void ApplyPresetToRows(Preset p)
    {
        var set = new HashSet<string>(p.Ids, StringComparer.OrdinalIgnoreCase);
        foreach (var row in _tweakRows)
        {
            var t = (Tweak)row.Tag2;
            row.Checked = set.Contains(t.Id);
        }
        _engine.SaveUiSettings(_ui);
    }

    private async Task RunPreset(Preset p)
    {
        if (_busy) return;
        ApplyPresetToRows(p);
        await RunBoost(p.IncludeExtras, "FURY BOOST · " + p.Title);
    }

    private async Task RunBoost(bool includeExtras, string label = "FURY BOOST")
    {
        if (_busy) return;
        var selected = _tweakRows.Where(r => r.Checked).Select(r => (Tweak)r.Tag2).ToList();
        bool doClean = includeExtras && _chkClean.Checked;
        bool doBin = includeExtras && _chkBin.Checked;
        if (selected.Count == 0 && !doClean && !doBin)
        {
            SetDashStatus("Отметьте хотя бы один пункт на вкладке «ОПТИМИЗАЦИЯ» или выберите уровень.", Ui.Warn);
            return;
        }

        SetBusy(true);
        SetDashStatus($"Выполняется: {label}…", Ui.Accent2);
        _engine.Log($"════════ {label}: старт ════════");
        int ok = 0, fail = 0;
        await Task.Run(() =>
        {
            foreach (var t in selected)
            {
                try
                {
                    t.Apply(_engine, m => _engine.Log("    " + m));
                    _engine.Log("✔ " + t.Title);
                    ok++;
                }
                catch (Exception ex)
                {
                    _engine.Log("✘ " + t.Title + ": " + ex.Message);
                    fail++;
                }
            }
            if (doClean) Cleanup.CleanTemp(m => _engine.Log("    " + m));
            if (doBin) Cleanup.EmptyRecycleBin(m => _engine.Log("    " + m));
            _engine.SaveBackup();
        });

        SetBusy(false);
        string reboot = selected.Any(t => t.Reboot) ? " Часть настроек вступит в силу после перезагрузки ПК." : "";
        if (fail == 0)
            SetDashStatus($"Готово: применено пунктов — {ok}.{reboot}", Ui.Good);
        else
            SetDashStatus($"Применено {ok}, ошибок {fail}. Подробности — в журнале.{reboot}", Ui.Warn);
        _engine.Log($"════════ {label}: завершено (успешно {ok}, ошибок {fail}) ════════");
        RefreshStatus();
    }

    private async Task RunRevert()
    {
        if (_busy) return;
        if (!_engine.HasBackupData)
        {
            SetDashStatus("Резервная копия пуста — откатывать нечего.", Ui.Muted);
            return;
        }
        var r = MessageBox.Show(this,
            "Откатить ВСЕ изменения FURY OPTIMIZATOR к состоянию до первого запуска?\n\nБудут восстановлены параметры реестра, схема питания, настройки питания USB/PCIe и сетевые параметры.",
            "FURY OPTIMIZATOR — откат", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (r != DialogResult.Yes) return;

        SetBusy(true);
        SetDashStatus("Выполняется откат…", Ui.Accent2);
        _engine.Log("════════ ОТКАТ: старт ════════");
        var res = await Task.Run(() =>
        {
            var x = _engine.RestoreAll();
            Engine.ApplyRestoredRuntimeSettings();
            return x;
        });
        SetBusy(false);
        _engine.Log($"════════ ОТКАТ: восстановлено {res.Restored}, ошибок {res.Failed} ════════");
        if (res.Failed == 0)
            SetDashStatus($"Откат выполнен: восстановлено параметров — {res.Restored}. Рекомендуется перезагрузка ПК.", Ui.Good);
        else
            SetDashStatus($"Откат выполнен: восстановлено {res.Restored}, ошибок {res.Failed}. Подробности — в журнале.", Ui.Warn);
        RefreshStatus();
    }

    /// <summary>Debug helper: renders every page to PNG (used by --shots).</summary>
    public async Task CapturePagesAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        for (int i = 0; i < _pages.Length; i++)
        {
            ShowPage(i);
            if (i == 3) await Task.Delay(2500);
            await Task.Delay(400);
            Application.DoEvents();
            using var bmp = new Bitmap(ClientSize.Width, ClientSize.Height);
            DrawToBitmap(bmp, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height));
            bmp.Save(Path.Combine(dir, $"page{i}.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    // =====================================================================
    //  Log
    // =====================================================================
    private void AppendLog(string line)
    {
        if (IsDisposed || _logBox == null) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(AppendLog), line); } catch { }
            return;
        }
        _logBox.AppendText(line + Environment.NewLine);
        if (_logBox.TextLength > 300_000)
            _logBox.Text = _logBox.Text[^150_000..];
        _logBox.SelectionStart = _logBox.TextLength;
        _logBox.ScrollToCaret();
    }
}
