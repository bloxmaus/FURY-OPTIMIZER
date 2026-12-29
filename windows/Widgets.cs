using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace FuryOptimizator;

internal sealed class StatCard : Control
{
    public string Title { get; set; } = "";
    public string Value { get; set; } = "";
    public string Sub { get; set; } = "";
    public Color Accent { get; set; } = Ui.Accent;

    public StatCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Ui.Bg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = Ui.RoundRect(r, 14))
        {
            using var b = new SolidBrush(Ui.Panel);
            g.FillPath(b, path);
            using var pen = new Pen(Ui.Border, 1f);
            g.DrawPath(pen, path);
        }
        using (var ab = new SolidBrush(Accent))
        using (var ap = Ui.RoundRect(new RectangleF(16, 16, 3, Height - 32), 1.5f))
            g.FillPath(ab, ap);

        using var tf = Ui.Body(7.5f, FontStyle.Bold);
        TextRenderer.DrawText(g, Title, tf, new Rectangle(30, 12, Width - 40, 16), Ui.Muted, Ui.LeftMid | TextFormatFlags.NoPrefix);

        using var vf = Ui.Header(11.5f, FontStyle.Bold);
        TextRenderer.DrawText(g, Value, vf, new Rectangle(30, 30, Width - 40, 26), Ui.Text, Ui.LeftMid | TextFormatFlags.NoPrefix);

        using var sf = Ui.Body(8f);
        TextRenderer.DrawText(g, Sub, sf, new Rectangle(30, Height - 26, Width - 40, 16), Ui.Muted, Ui.LeftMid | TextFormatFlags.NoPrefix);
    }
}

internal sealed class Chip : Control
{
    public string Title { get; set; } = "";
    public string Value { get; set; } = "";
    public Color DotColor { get; set; } = Ui.Good;

    public Chip()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Ui.Bg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = Ui.RoundRect(r, 14))
        {
            using var b = new SolidBrush(Ui.Panel);
            g.FillPath(b, path);
            using var pen = new Pen(Ui.Border, 1f);
            g.DrawPath(pen, path);
        }
        using (var db = new SolidBrush(DotColor))
            g.FillEllipse(db, 16, Height / 2f - 5, 10, 10);
        using var tf = Ui.Body(7.25f, FontStyle.Bold);
        TextRenderer.DrawText(g, Title, tf, new Rectangle(34, 9, Width - 44, 15), Ui.Muted, Ui.LeftMid | TextFormatFlags.NoPrefix);
        using var vf = Ui.Body(10f, FontStyle.Bold);
        TextRenderer.DrawText(g, Value, vf, new Rectangle(34, 25, Width - 44, 24), Ui.Text, Ui.LeftMid | TextFormatFlags.NoPrefix);
    }
}

internal sealed class LogoPanel : Control
{
    private static readonly PointF[] Bolt =
    {
        new(15.2f, 1.8f), new(3.8f, 13.4f), new(10.9f, 13.4f), new(8.8f, 22.2f),
        new(20.2f, 10.2f), new(13.1f, 10.2f), new(16.4f, 1.8f),
    };

    public LogoPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(9, 11, 16);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var box = new RectangleF(22, 26, 38, 38);
        using (var path = Ui.RoundRect(box, 10))
        using (var lb = new LinearGradientBrush(new RectangleF(box.X - 1, box.Y - 1, box.Width + 2, box.Height + 2), Ui.Accent2, Ui.Accent, 60f))
            g.FillPath(lb, path);

        float scale = 26f / 20.4f;
        float ox = box.X + box.Width / 2f - 12f * scale;
        float oy = box.Y + box.Height / 2f - 12f * scale;
        var pts = Bolt.Select(p => new PointF(ox + p.X * scale, oy + p.Y * scale)).ToArray();
        using (var wb = new SolidBrush(Color.White))
            g.FillPolygon(wb, pts);

        using (var f = new Font(Ui.HeaderFamily, 21f, FontStyle.Bold, GraphicsUnit.Point))
            TextRenderer.DrawText(g, "FURY", f, new Rectangle(68, 22, 160, 34), Ui.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using (var f2 = new Font(Ui.BodyFamily, 8.25f, FontStyle.Bold, GraphicsUnit.Point))
            TextRenderer.DrawText(g, "O P T I M I Z A T O R", f2, new Rectangle(23, 74, 200, 18), Ui.Accent2,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using var sep = new Pen(Ui.Border);
        g.DrawLine(sep, 20, Height - 1, Width - 20, Height - 1);
    }
}
