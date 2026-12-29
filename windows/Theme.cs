using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace FuryOptimizator;

internal static class Ui
{
    public static readonly Color Bg = Color.FromArgb(7, 9, 13);
    public static readonly Color Panel = Color.FromArgb(14, 17, 23);
    public static readonly Color Panel2 = Color.FromArgb(20, 25, 35);
    public static readonly Color Panel3 = Color.FromArgb(27, 34, 47);
    public static readonly Color Border = Color.FromArgb(30, 38, 51);
    public static readonly Color BorderHi = Color.FromArgb(46, 58, 78);
    public static readonly Color Text = Color.FromArgb(242, 245, 250);
    public static readonly Color Muted = Color.FromArgb(138, 148, 166);
    public static readonly Color Accent = Color.FromArgb(255, 90, 31);
    public static readonly Color Accent2 = Color.FromArgb(255, 158, 46);
    public static readonly Color AccentDark = Color.FromArgb(214, 58, 12);
    public static readonly Color Good = Color.FromArgb(53, 208, 127);
    public static readonly Color Bad = Color.FromArgb(255, 77, 94);
    public static readonly Color Warn = Color.FromArgb(255, 194, 75);
    public static readonly Color Blue = Color.FromArgb(84, 160, 255);

    public const string HeaderFamily = "Bahnschrift";
    public const string BodyFamily = "Segoe UI";

    public static Font Header(float size, FontStyle style = FontStyle.Bold) => new(HeaderFamily, size, style, GraphicsUnit.Point);
    public static Font Body(float size, FontStyle style = FontStyle.Regular) => new(BodyFamily, size, style, GraphicsUnit.Point);

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
        if (d <= 0.5f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, RectangleF r, float radius, Color fill)
    {
        using var path = RoundRect(r, radius);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
    }

    public static void DrawRound(Graphics g, RectangleF r, float radius, Color fill, Color border, float bw = 1f)
    {
        using var path = RoundRect(r, radius);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
        using var pen = new Pen(border, bw);
        g.DrawPath(pen, path);
    }

    public const TextFormatFlags LeftMid = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
    public const TextFormatFlags CenterMid = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
    public const TextFormatFlags Wrap = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;

    public static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}

internal enum FuryButtonKind { Primary, Ghost, Dark, Danger, Success, Subtle }

internal sealed class FuryButton : Control
{
    private bool _hover, _down;
    public FuryButtonKind Kind { get; set; } = FuryButtonKind.Dark;
    public int Radius { get; set; } = 10;
    public Font TextFont { get; set; }
    public string Glyph { get; set; } = "";

    public FuryButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TextFont = Ui.Body(10f, FontStyle.Bold);
        Height = 44;
        TabStop = true;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var rect = new RectangleF(0, 0, Width - 1, Height - 1);
        float alpha = Enabled ? 1f : 0.4f;

        Color fill, fillHover, border, textColor;
        bool gradient = false;
        switch (Kind)
        {
            case FuryButtonKind.Primary:
                fill = Ui.Accent; fillHover = Color.FromArgb(255, 112, 52); border = Color.FromArgb(255, 140, 80); textColor = Color.White; gradient = true; break;
            case FuryButtonKind.Success:
                fill = Color.FromArgb(46, 160, 100); fillHover = Color.FromArgb(60, 185, 118); border = Color.FromArgb(60, 190, 120); textColor = Color.White; break;
            case FuryButtonKind.Danger:
                fill = Color.FromArgb(46, 22, 27); fillHover = Color.FromArgb(70, 30, 38); border = Color.FromArgb(110, 42, 52); textColor = Color.FromArgb(255, 120, 132); break;
            case FuryButtonKind.Ghost:
                fill = Color.FromArgb(0, 255, 255, 255); fillHover = Ui.Panel2; border = Ui.BorderHi; textColor = Ui.Text; break;
            case FuryButtonKind.Subtle:
                fill = Ui.Panel2; fillHover = Ui.Panel3; border = Ui.Border; textColor = Ui.Text; break;
            default:
                fill = Ui.Panel2; fillHover = Ui.Panel3; border = Ui.BorderHi; textColor = Ui.Text; break;
        }

        if (!Enabled) { fillHover = fill; }
        bool hot = _hover && Enabled;

        using (var path = Ui.RoundRect(rect, Radius))
        {
            if (gradient)
            {
                Color c1 = hot ? Color.FromArgb(255, 175, 70) : Ui.Accent2;
                Color c2 = hot ? Color.FromArgb(255, 100, 30) : Ui.Accent;
                if (_down) { c1 = Ui.Blend(c1, Color.Black, 0.15f); c2 = Ui.Blend(c2, Color.Black, 0.15f); }
                using var lb = new LinearGradientBrush(new RectangleF(rect.X - 1, rect.Y - 1, rect.Width + 2, rect.Height + 2), c1, c2, 0f);
                g.FillPath(lb, path);
            }
            else
            {
                using var b = new SolidBrush(hot ? fillHover : fill);
                g.FillPath(b, path);
            }
            using var pen = new Pen(border, 1f);
            g.DrawPath(pen, path);
        }

        Color tc = Color.FromArgb((int)(255 * alpha), textColor);
        string label = string.IsNullOrEmpty(Glyph) ? Text : Glyph + "  " + Text;
        TextRenderer.DrawText(g, label, TextFont, new Rectangle(0, 0, Width, Height - 1), tc,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Optimization level button (1..3 signal bars + title + short description).</summary>
internal sealed class PresetButton : Control
{
    private bool _hover, _down;
    public int Level { get; set; } = 1;
    public Color AccentColor { get; set; } = Ui.Accent;
    public string Sub { get; set; } = "";

    public PresetButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Font = Ui.Body(9.75f, FontStyle.Bold);
        Height = 48;
        TabStop = true;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        bool on = Enabled;
        bool hot = _hover && on;
        var rect = new RectangleF(0, 0, Width - 1, Height - 1);

        Color fill = _down && on ? Color.FromArgb(32, 40, 56) : hot ? Ui.Panel3 : Ui.Panel2;
        Color border = hot ? AccentColor : Ui.Border;
        using (var path = Ui.RoundRect(rect, 12))
        {
            using var b = new SolidBrush(fill);
            g.FillPath(b, path);
            using var pen = new Pen(border, hot ? 1.6f : 1f);
            g.DrawPath(pen, path);
        }

        // signal bars: 1 bar = minimal, 2 = medium, 3 = maximum
        float alpha = on ? 1f : 0.35f;
        int x0 = 16, baseY = 35;
        int[] hs = { 9, 15, 21 };
        for (int i = 0; i < 3; i++)
        {
            bool lit = i < Level;
            Color c = lit ? Color.FromArgb((int)(255 * alpha), AccentColor) : Color.FromArgb(52, 62, 80);
            Ui.FillRound(g, new RectangleF(x0 + i * 7, baseY - hs[i], 4.5f, hs[i]), 2f, c);
        }

        int tx = 46;
        using var tf = Ui.Body(9.75f, FontStyle.Bold);
        TextRenderer.DrawText(g, Text, tf, new Rectangle(tx, 6, Width - tx - 12, 21), Color.FromArgb((int)(255 * alpha), Ui.Text),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        using var sf = Ui.Body(8f, FontStyle.Regular);
        TextRenderer.DrawText(g, Sub, sf, new Rectangle(tx, 25, Width - tx - 12, 18), Color.FromArgb((int)(225 * alpha), Ui.Muted),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}

internal sealed class CardPanel : Panel
{
    public int Radius { get; set; } = 14;
    public Color Fill { get; set; } = Ui.Panel;
    public Color Stroke { get; set; } = Ui.Border;
    public bool Clipped { get; set; } = true;

    public CardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Ui.Bg;
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        UpdateRegion();
    }

    private void UpdateRegion()
    {
        if (!Clipped || Width <= 0 || Height <= 0) { Region = null; return; }
        using var path = Ui.RoundRect(new RectangleF(0, 0, Width, Height), Radius);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Ui.RoundRect(r, Radius - 0.5f);
        using var b = new SolidBrush(Fill);
        g.FillPath(b, path);
        using var pen = new Pen(Stroke, 1f);
        g.DrawPath(pen, path);
        base.OnPaint(e);
    }
}

internal sealed class NavButton : Control
{
    private bool _hover;
    public bool Active { get; set; }
    public string Glyph { get; set; } = "";

    public NavButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Ui.Bg;
        Cursor = Cursors.Hand;
        Height = 46;
        Font = Ui.Body(10.5f, FontStyle.Bold);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var r = new RectangleF(0, 2, Width - 1, Height - 5);
        if (Active)
        {
            Ui.FillRound(g, r, 10, Ui.Panel2);
            Ui.FillRound(g, new RectangleF(0, 12, 3, Height - 27), 1.5f, Ui.Accent);
        }
        else if (_hover)
        {
            Ui.FillRound(g, r, 10, Color.FromArgb(16, 20, 28));
        }
        Color c = Active ? Ui.Text : Ui.Muted;
        using var f = Ui.Body(9.5f, FontStyle.Bold);
        TextRenderer.DrawText(g, Glyph, f, new Rectangle(16, 2, 24, Height - 5), Active ? Ui.Accent2 : c,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using var f2 = Ui.Body(10f, FontStyle.Bold);
        TextRenderer.DrawText(g, Text, f2, new Rectangle(46, 2, Width - 54, Height - 5), c,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Checkbox row with title + description (used on the optimization page).</summary>
internal sealed class TweakRow : Control
{
    private bool _hover;
    private bool _checked;
    public event EventHandler CheckedChanged;
    public string Title { get; set; } = "";
    public string Desc { get; set; } = "";
    public bool Reboot { get; set; }
    public object Tag2 { get; set; }

    public bool Checked
    {
        get => _checked;
        set { if (_checked != value) { _checked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); } }
    }

    public TweakRow()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Ui.Panel;
        Cursor = Cursors.Hand;
        Height = 80;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { Checked = !Checked; }
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        int pad = 14;
        var box = new RectangleF(pad, (Height - 22) / 2f, 22, 22);

        if (_checked)
        {
            using var lb = new LinearGradientBrush(new RectangleF(box.X - 1, box.Y - 1, box.Width + 2, box.Height + 2), Ui.Accent2, Ui.Accent, 45f);
            using var p = Ui.RoundRect(box, 6);
            g.FillPath(lb, p);
            using var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(pen, new[]
            {
                new PointF(box.X + 5.5f, box.Y + 11.3f),
                new PointF(box.X + 9.6f, box.Y + 15.4f),
                new PointF(box.X + 16.8f, box.Y + 7.0f),
            });
        }
        else
        {
            Ui.DrawRound(g, box, 6, _hover ? Ui.Panel3 : Ui.Panel2, _hover ? Ui.BorderHi : Ui.Border, 1.4f);
        }

        int tx = pad + 22 + 14;
        using var tf = Ui.Body(10.5f, FontStyle.Bold);
        var titleRect = new Rectangle(tx, 9, Width - tx - pad - (Reboot ? 112 : 0), 22);
        TextRenderer.DrawText(g, Title, tf, titleRect, Ui.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        if (Reboot)
        {
            var badge = new RectangleF(Width - pad - 100, 10, 100, 20);
            Ui.FillRound(g, badge, 9, Color.FromArgb(46, 38, 18));
            using var bf = Ui.Body(7.5f, FontStyle.Bold);
            TextRenderer.DrawText(g, "ПЕРЕЗАГРУЗКА", bf, Rectangle.Round(badge), Ui.Warn,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        using var df = Ui.Body(8.75f, FontStyle.Regular);
        var descRect = new Rectangle(tx, 31, Width - tx - pad, Height - 36);
        TextRenderer.DrawText(g, Desc, df, descRect, _hover ? Ui.Blend(Ui.Muted, Ui.Text, 0.25f) : Ui.Muted,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl);

        using var sep = new Pen(Color.FromArgb(22, 28, 38));
        g.DrawLine(sep, tx, Height - 1, Width - pad, Height - 1);
    }
}

/// <summary>Simple checkbox row (single line) for the dashboard options.</summary>
internal sealed class CheckRow : Control
{
    private bool _hover, _checked;
    public event EventHandler CheckedChanged;
    public bool Checked { get => _checked; set { if (_checked != value) { _checked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); } } }

    public CheckRow()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Ui.Panel;
        Cursor = Cursors.Hand;
        Height = 44;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Checked = !Checked; base.OnMouseDown(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var box = new RectangleF(2, (Height - 20) / 2f, 20, 20);
        if (_checked)
        {
            using var lb = new LinearGradientBrush(new RectangleF(box.X - 1, box.Y - 1, box.Width + 2, box.Height + 2), Ui.Accent2, Ui.Accent, 45f);
            using var p = Ui.RoundRect(box, 6);
            g.FillPath(lb, p);
            using var pen = new Pen(Color.White, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(pen, new[] { new PointF(box.X + 5f, box.Y + 10.3f), new PointF(box.X + 8.7f, box.Y + 14f), new PointF(box.X + 15.2f, box.Y + 6.4f) });
        }
        else
        {
            Ui.DrawRound(g, box, 6, _hover ? Ui.Panel3 : Ui.Panel2, _hover ? Ui.BorderHi : Ui.Border, 1.4f);
        }
        using var f = Ui.Body(9.75f, FontStyle.Regular);
        TextRenderer.DrawText(g, Text, f, new Rectangle(32, 0, Width - 34, Height), Ui.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Pill-shaped on/off switch (startup manager).</summary>
internal sealed class PillSwitch : Control
{
    private bool _checked;
    public event EventHandler CheckedChanged;
    public bool Checked { get => _checked; set { if (_checked != value) { _checked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); } } }

    public PillSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Ui.Panel;
        Cursor = Cursors.Hand;
        Size = new Size(64, 28);
    }

    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Checked = !Checked; base.OnMouseDown(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(0, (Height - 26) / 2f, Width - 1, 26);
        Color fill = _checked ? Color.FromArgb(38, 150, 96) : Color.FromArgb(38, 46, 60);
        Ui.FillRound(g, r, 13, fill);
        float kx = _checked ? r.Right - 23 : r.X + 3;
        using var kb = new SolidBrush(_checked ? Color.White : Ui.Muted);
        g.FillEllipse(kb, kx, r.Y + 3, 20, 20);
    }
}
