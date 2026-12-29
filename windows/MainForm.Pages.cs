using System.Diagnostics;

namespace FuryOptimizator;

internal sealed partial class MainForm
{
    // ---------------------------------------------------------------------
    //  Shared page header
    // ---------------------------------------------------------------------
    private Panel MakePageHeader(string title, string subtitle, out Label subLabel)
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Ui.Bg };
        header.Paint += (s, e) =>
        {
            using var pen = new Pen(Ui.Border);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };
        var t = Lbl(title, Ui.Header(18f), Ui.Text, Ui.Bg);
        t.Bounds = new Rectangle(28, 16, 500, 34);
        subLabel = Lbl(subtitle, Ui.Body(8.75f), Ui.Muted, Ui.Bg);
        subLabel.Bounds = new Rectangle(29, 54, 600, 20);
        subLabel.AutoEllipsis = true;
        header.Controls.Add(t);
        header.Controls.Add(subLabel);
        return header;
    }

    // =====================================================================
    //  Startup page
    // =====================================================================
    private Panel _startupList;
    private CardPanel _startupCard;
    private readonly List<StartupRow> _startupRows = new();

    private sealed class StartupRow : Panel
    {
        public readonly Label NameLbl, CmdLbl, SrcLbl;
        public readonly PillSwitch Sw;
        public readonly StartupItem Item;
        public bool Suppress;
        private readonly Action<StartupRow, bool> _onToggle;

        public StartupRow(StartupItem item, Action<StartupRow, bool> onToggle)
        {
            Item = item;
            _onToggle = onToggle;
            BackColor = Ui.Panel;
            Height = 64;
            NameLbl = new Label { Text = item.Name, Font = Ui.Body(10f, FontStyle.Bold), ForeColor = Ui.Text, BackColor = Ui.Panel, AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
            CmdLbl = new Label { Text = item.Command, Font = Ui.Body(8.25f), ForeColor = Ui.Muted, BackColor = Ui.Panel, AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
            SrcLbl = new Label { Text = item.Source, Font = Ui.Body(7.5f, FontStyle.Bold), ForeColor = Ui.Accent2, BackColor = Ui.Panel, AutoSize = false, TextAlign = ContentAlignment.MiddleRight, AutoEllipsis = true, UseMnemonic = false };
            Sw = new PillSwitch { Checked = item.Enabled, Size = new Size(54, 28) };
            Sw.CheckedChanged += (s, e) => { if (!Suppress) _onToggle(this, Sw.Checked); };
            Controls.AddRange(new Control[] { NameLbl, CmdLbl, SrcLbl, Sw });
            Paint += (s, e) =>
            {
                using var p = new Pen(Color.FromArgb(22, 28, 38));
                e.Graphics.DrawLine(p, 18, Height - 1, Width - 18, Height - 1);
            };
        }

        public void LayoutRow(int w)
        {
            NameLbl.Bounds = new Rectangle(18, 9, w - 250, 22);
            CmdLbl.Bounds = new Rectangle(18, 32, w - 250, 18);
            SrcLbl.Bounds = new Rectangle(w - 240, 10, 160, 20);
            Sw.Location = new Point(w - 66, 18);
        }
    }

    private void BuildStartupPage()
    {
        _pageStartup.BackColor = Ui.Bg;

        var header = MakePageHeader("АВТОЗАГРУЗКА",
            "Лишние программы, стартующие с Windows. Всё обратимо (как в Диспетчере задач).",
            out var sub);
        var btnRefresh = new FuryButton { Text = "ОБНОВИТЬ", Kind = FuryButtonKind.Subtle, TextFont = Ui.Body(9f, FontStyle.Bold), Size = new Size(120, 40) };
        btnRefresh.Click += (s, e) => ReloadStartup();
        header.Controls.Add(btnRefresh);
        header.Resize += (s, e) =>
        {
            btnRefresh.Location = new Point(header.Width - 28 - btnRefresh.Width, 26);
            sub.Width = Math.Max(120, btnRefresh.Left - 48);
        };
        _pageStartup.Controls.Add(header);

        _startupList = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Bg, AutoScroll = true };
        _startupList.Resize += (s, e) => LayoutStartup();
        _pageStartup.Controls.Add(_startupList);
        _startupList.BringToFront();
    }

    private void ReloadStartup()
    {
        if (_startupList == null) return;
        _startupList.SuspendLayout();
        _startupList.Controls.Clear();
        _startupRows.Clear();

        _startupCard = new CardPanel { Radius = 14, Fill = Ui.Panel, Stroke = Ui.Border };
        var items = StartupManager.Load();
        foreach (var item in items)
        {
            var row = new StartupRow(item, OnStartupToggle);
            _startupCard.Controls.Add(row);
            _startupRows.Add(row);
        }
        if (items.Count == 0)
        {
            var empty = Lbl("Автозагрузка пуста — отключать нечего.", Ui.Body(10f), Ui.Muted, Ui.Panel);
            empty.Bounds = new Rectangle(20, 20, 500, 24);
            _startupCard.Controls.Add(empty);
        }
        _startupList.Controls.Add(_startupCard);
        _startupList.ResumeLayout();
        LayoutStartup();
    }

    private void LayoutStartup()
    {
        if (_startupList == null || _startupCard == null) return;
        int w = Math.Max(480, _startupList.ClientSize.Width - 16);
        _startupCard.Location = new Point(8, 14);
        int y = 10;
        foreach (var row in _startupRows)
        {
            row.Location = new Point(1, y);
            row.Size = new Size(w - 2, 64);
            row.LayoutRow(w - 2);
            y += 64;
        }
        if (_startupRows.Count == 0) y += 60;
        _startupCard.Size = new Size(w, y + 10);
        _startupList.AutoScrollMinSize = new Size(0, _startupCard.Bottom + 16);
    }

    private void OnStartupToggle(StartupRow row, bool value)
    {
        try
        {
            StartupManager.SetEnabled(row.Item, value);
            _engine.Log((value ? "Автозагрузка включена: " : "Автозагрузка отключена: ") + row.Item.Name);
        }
        catch (Exception ex)
        {
            row.Suppress = true;
            row.Sw.Checked = !value;
            row.Suppress = false;
            MessageBox.Show(this, "Не удалось изменить автозагрузку:\n" + ex.Message, "FURY OPTIMIZATOR", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // =====================================================================
    //  Processes page
    // =====================================================================
    private DataGridView _procGrid;
    private TextBox _procSearch;
    private Label _procCount;
    private FuryButton _btnProcHigh, _btnProcNormal, _btnProcKill, _btnProcRefresh;
    private Panel _procToolbar;
    private List<ProcRow> _procRows = new();

    private sealed class ProcRow
    {
        public string Name { get; init; } = "";
        public int Pid { get; init; }
        public long MemMb { get; init; }
        public string Priority { get; init; } = "";
        public bool Protected { get; init; }
    }

    private static string MapPriority(string s) => s switch
    {
        "Idle" => "Низкий",
        "BelowNormal" => "Ниже среднего",
        "Normal" => "Обычный",
        "AboveNormal" => "Выше среднего",
        "High" => "Высокий",
        "RealTime" => "Реальное время",
        _ => "—",
    };

    private void BuildProcessesPage()
    {
        _pageProc.BackColor = Ui.Bg;

        var header = MakePageHeader("ПРОЦЕССЫ",
            "Поднимите приоритет процесса игры. Системные процессы защищены.",
            out var sub);
        _procCount = Lbl("", Ui.Body(8.5f, FontStyle.Bold), Ui.Muted, Ui.Bg);
        _procCount.Bounds = new Rectangle(header.Width - 300, 24, 272, 20);
        _procCount.TextAlign = ContentAlignment.MiddleRight;
        header.Controls.Add(_procCount);
        header.Resize += (s, e) => { _procCount.Left = header.Width - 28 - _procCount.Width; sub.Width = Math.Max(120, _procCount.Left - 48); };
        _pageProc.Controls.Add(header);

        _procToolbar = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Ui.Bg };
        _procSearch = new TextBox
        {
            BackColor = Ui.Panel2, ForeColor = Ui.Text, BorderStyle = BorderStyle.FixedSingle,
            Font = Ui.Body(10f), PlaceholderText = "Поиск по имени процесса…", Width = 260, Height = 36, AutoSize = false,
        };
        _procSearch.TextChanged += (s, e) => FillProcGrid();
        _procToolbar.Controls.Add(_procSearch);

        _btnProcHigh = new FuryButton { Text = "ВЫСОКИЙ ПРИОРИТЕТ", Glyph = "↑", Kind = FuryButtonKind.Primary, TextFont = Ui.Body(8.75f, FontStyle.Bold), Size = new Size(210, 38), Radius = 9 };
        _btnProcHigh.Click += (s, e) => SetProcPriority(ProcessPriorityClass.High);
        _btnProcNormal = new FuryButton { Text = "ОБЫЧНЫЙ", Kind = FuryButtonKind.Subtle, TextFont = Ui.Body(8.75f, FontStyle.Bold), Size = new Size(120, 38), Radius = 9 };
        _btnProcNormal.Click += (s, e) => SetProcPriority(ProcessPriorityClass.Normal);
        _btnProcKill = new FuryButton { Text = "ЗАВЕРШИТЬ", Glyph = "✕", Kind = FuryButtonKind.Danger, TextFont = Ui.Body(8.75f, FontStyle.Bold), Size = new Size(140, 38), Radius = 9 };
        _btnProcKill.Click += (s, e) => KillSelectedProcess();
        _btnProcRefresh = new FuryButton { Text = "ОБНОВИТЬ", Glyph = "⟳", Kind = FuryButtonKind.Ghost, TextFont = Ui.Body(8.75f, FontStyle.Bold), Size = new Size(120, 38), Radius = 9 };
        _btnProcRefresh.Click += (s, e) => RefreshProcesses();
        _procToolbar.Controls.AddRange(new Control[] { _btnProcHigh, _btnProcNormal, _btnProcKill, _btnProcRefresh });
        _procToolbar.Resize += (s, e) =>
        {
            int right = _procToolbar.Width - 28;
            _btnProcRefresh.Location = new Point(right - _btnProcRefresh.Width, 8);
            _btnProcKill.Location = new Point(_btnProcRefresh.Left - 10 - _btnProcKill.Width, 8);
            _btnProcNormal.Location = new Point(_btnProcKill.Left - 10 - _btnProcNormal.Width, 8);
            _btnProcHigh.Location = new Point(_btnProcNormal.Left - 10 - _btnProcHigh.Width, 8);
            _procSearch.Location = new Point(28, 9);
            _procSearch.Width = Math.Max(140, _btnProcHigh.Left - 28 - 16);
        };
        _pageProc.Controls.Add(_procToolbar);

        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 2, 28, 24), BackColor = Ui.Bg };
        _procGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Ui.Panel,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            AllowUserToOrderColumns = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeight = 40,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            GridColor = Color.FromArgb(24, 30, 41),
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            Font = Ui.Body(9.75f),
            ForeColor = Ui.Text,
            ShowCellToolTips = false,
        };
        _procGrid.RowTemplate.Height = 34;
        _procGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Ui.Panel2, ForeColor = Ui.Muted, Font = Ui.Body(8.25f, FontStyle.Bold),
            SelectionBackColor = Ui.Panel2, SelectionForeColor = Ui.Muted,
            Alignment = DataGridViewContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0),
        };
        _procGrid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Ui.Panel, ForeColor = Ui.Text,
            SelectionBackColor = Color.FromArgb(54, 34, 22), SelectionForeColor = Ui.Text,
            Padding = new Padding(8, 0, 0, 0),
        };
        _procGrid.AdvancedCellBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;

        var cName = new DataGridViewTextBoxColumn { HeaderText = "ПРОЦЕСС", FillWeight = 43, SortMode = DataGridViewColumnSortMode.NotSortable };
        var cPid = new DataGridViewTextBoxColumn { HeaderText = "PID", FillWeight = 10, SortMode = DataGridViewColumnSortMode.NotSortable };
        cPid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        cPid.DefaultCellStyle.Padding = new Padding(0, 0, 10, 0);
        var cMem = new DataGridViewTextBoxColumn { HeaderText = "ПАМЯТЬ", FillWeight = 15, SortMode = DataGridViewColumnSortMode.NotSortable };
        cMem.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        cMem.DefaultCellStyle.Padding = new Padding(0, 0, 10, 0);
        var cPri = new DataGridViewTextBoxColumn { HeaderText = "ПРИОРИТЕТ", FillWeight = 17, SortMode = DataGridViewColumnSortMode.NotSortable };
        var cType = new DataGridViewTextBoxColumn { HeaderText = "ТИП", FillWeight = 15, SortMode = DataGridViewColumnSortMode.NotSortable };
        _procGrid.Columns.AddRange(cName, cPid, cMem, cPri, cType);

        _procGrid.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (_procGrid.Rows[e.RowIndex].Tag is not ProcRow pr) return;
            if (e.ColumnIndex == 0)
                e.CellStyle.ForeColor = pr.Protected ? Ui.Muted : Ui.Text;
            else if (e.ColumnIndex == 3)
            {
                string v = e.Value as string ?? "";
                e.CellStyle.ForeColor = v switch
                {
                    "Высокий" or "Наивысший" => Ui.Accent2,
                    "Обычный" => Ui.Muted,
                    "Низкий" or "Ниже среднего" => Ui.Bad,
                    _ => Ui.Text,
                };
            }
            else
                e.CellStyle.ForeColor = pr.Protected ? Ui.Muted : Color.FromArgb(205, 213, 226);
        };
        _procGrid.SelectionChanged += (s, e) => UpdateProcButtons();
        _procGrid.DataBindingComplete += (s, e) => _procGrid.ClearSelection();

        host.Controls.Add(_procGrid);
        _pageProc.Controls.Add(host);
        // z-order defines dock order: header (back) -> toolbar -> grid host (front)
        host.BringToFront();
        header.SendToBack();
    }

    private async void RefreshProcesses()
    {
        if (_procGrid == null || _btnProcRefresh == null) return;
        _btnProcRefresh.Enabled = false;
        _procCount.Text = "ЗАГРУЗКА…";
        List<ProcRow> rows;
        try
        {
            rows = await Task.Run(() =>
            {
                var list = new List<ProcRow>();
                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        string name = p.ProcessName;
                        long mem = 0;
                        try { mem = p.WorkingSet64 / 1024 / 1024; } catch { }
                        string pr = "—";
                        try { pr = p.PriorityClass.ToString(); } catch { }
                        bool prot = false;
                        try { prot = !ProcTools.CanTouch(name) || p.Id <= 4 || p.SessionId == 0; } catch { prot = true; }
                        list.Add(new ProcRow { Name = name, Pid = p.Id, MemMb = mem, Priority = MapPriority(pr), Protected = prot });
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
                return list.OrderByDescending(r => r.MemMb).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
            });
        }
        catch
        {
            rows = new List<ProcRow>();
        }
        _procRows = rows;
        _btnProcRefresh.Enabled = true;
        FillProcGrid();
    }

    private void FillProcGrid()
    {
        if (_procGrid == null) return;
        string q = (_procSearch?.Text ?? "").Trim();
        _procGrid.SuspendLayout();
        _procGrid.Rows.Clear();
        int shown = 0;
        foreach (var r in _procRows)
        {
            if (q.Length > 0 && !r.Name.Contains(q, StringComparison.OrdinalIgnoreCase) && !r.Pid.ToString().Contains(q)) continue;
            int idx = _procGrid.Rows.Add(r.Name, r.Pid, r.MemMb + " МБ", r.Priority, r.Protected ? "системный" : "обычный");
            _procGrid.Rows[idx].Tag = r;
            shown++;
        }
        _procGrid.ClearSelection();
        _procGrid.ResumeLayout();
        _procCount.Text = $"ПРОЦЕССОВ: {shown} ИЗ {_procRows.Count}";
        UpdateProcButtons();
    }

    private ProcRow SelectedProc()
    {
        if (_procGrid == null || _procGrid.SelectedRows.Count == 0) return null;
        return _procGrid.SelectedRows[0].Tag as ProcRow;
    }

    private void UpdateProcButtons()
    {
        if (_btnProcHigh == null) return;
        var pr = SelectedProc();
        bool ok = pr != null && !pr.Protected;
        _btnProcHigh.Enabled = ok;
        _btnProcNormal.Enabled = ok;
        _btnProcKill.Enabled = ok;
    }

    private void SetProcPriority(ProcessPriorityClass cls)
    {
        var row = SelectedProc();
        if (row == null) return;
        if (row.Protected)
        {
            MessageBox.Show(this, "Этот процесс защищён FURY OPTIMIZATOR: изменение приоритета системных процессов не рекомендуется.", "FURY OPTIMIZATOR", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            using var p = Process.GetProcessById(row.Pid);
            p.PriorityClass = cls;
            _engine.Log($"Приоритет процесса {row.Name} (PID {row.Pid}) → {cls}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось изменить приоритет:\n" + ex.Message, "FURY OPTIMIZATOR", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        RefreshProcesses();
    }

    private void KillSelectedProcess()
    {
        var row = SelectedProc();
        if (row == null) return;
        if (row.Protected)
        {
            MessageBox.Show(this, "Этот процесс защищён FURY OPTIMIZATOR: завершение системных процессов может привести к сбою Windows.", "FURY OPTIMIZATOR", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var res = MessageBox.Show(this,
            $"Завершить процесс «{row.Name}» (PID {row.Pid})?\n\nНесохранённые данные программы будут потеряны.",
            "Завершение процесса", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (res != DialogResult.Yes) return;
        try
        {
            using var p = Process.GetProcessById(row.Pid);
            p.Kill();
            _engine.Log($"Процесс {row.Name} (PID {row.Pid}) завершён");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось завершить процесс:\n" + ex.Message, "FURY OPTIMIZATOR", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        RefreshProcesses();
    }

    // =====================================================================
    //  Log page
    // =====================================================================
    private void BuildLogPage()
    {
        _pageLog.BackColor = Ui.Bg;

        var header = MakePageHeader("ЖУРНАЛ", "История действий. Файл: %ProgramData%\\FuryOptimizator\\fury.log", out var sub);
        _btnLogCopy = new FuryButton { Text = "КОПИРОВАТЬ", Kind = FuryButtonKind.Subtle, TextFont = Ui.Body(9f, FontStyle.Bold), Size = new Size(130, 40) };
        _btnLogCopy.Click += (s, e) =>
        {
            try { if (_logBox.TextLength > 0) Clipboard.SetText(_logBox.Text); } catch { }
        };
        _btnLogOpen = new FuryButton { Text = "ОТКРЫТЬ ПАПКУ", Kind = FuryButtonKind.Subtle, TextFont = Ui.Body(9f, FontStyle.Bold), Size = new Size(160, 40) };
        _btnLogOpen.Click += (s, e) =>
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + _engine.DataDir + "\"") { UseShellExecute = true }); } catch { }
        };
        header.Controls.AddRange(new Control[] { _btnLogOpen, _btnLogCopy });
        header.Resize += (s, e) =>
        {
            _btnLogOpen.Location = new Point(header.Width - 28 - _btnLogOpen.Width, 26);
            _btnLogCopy.Location = new Point(_btnLogOpen.Left - 10 - _btnLogCopy.Width, 26);
            sub.Width = Math.Max(120, _btnLogCopy.Left - 48);
        };
        _pageLog.Controls.Add(header);

        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 10, 28, 24), BackColor = Ui.Bg };
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 10, 8, 10), Radius = 14, Fill = Ui.Panel, Stroke = Ui.Border };
        _logBox = new TextBox
        {
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = false,
            BackColor = Ui.Panel, ForeColor = Color.FromArgb(205, 214, 226), BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 9.5f), Dock = DockStyle.Fill,
        };
        card.Controls.Add(_logBox);
        host.Controls.Add(card);
        _pageLog.Controls.Add(host);
        host.BringToFront();

        try
        {
            if (File.Exists(_engine.LogFile))
            {
                var txt = File.ReadAllText(_engine.LogFile);
                _logBox.Text = txt.Length > 24000 ? txt[^24000..] : txt;
                _logBox.SelectionStart = _logBox.TextLength;
                _logBox.ScrollToCaret();
            }
        }
        catch { }
    }
}
