namespace SpeechApp;

// Başlıklı veya yalnızca motiften oluşan kilim şeridi
public sealed class KilimBand : Control
{
    private readonly Font _titleFont = new("Georgia", 17, FontStyle.Bold);

    public KilimBand(string title = "")
    {
        Text = title;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        KilimTheme.DrawBorderBand(e.Graphics, ClientRectangle);
        if (Text.Length == 0) return;

        // Başlık, motiflerin ortasındaki açık renkli levhaya yazılır
        Size size = TextRenderer.MeasureText(Text, _titleFont);
        var plate = new Rectangle((Width - size.Width) / 2 - 20, (Height - size.Height) / 2 - 8,
            size.Width + 40, size.Height + 16);

        using var fill = new SolidBrush(KilimTheme.Paper);
        using var border = new Pen(KilimTheme.Mustard, 3);
        e.Graphics.FillRectangle(fill, plate);
        e.Graphics.DrawRectangle(border, plate);
        TextRenderer.DrawText(e.Graphics, Text, _titleFont, plate, KilimTheme.Brown,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _titleFont.Dispose();
        base.Dispose(disposing);
    }
}

// Çift çerçeveli ve köşe motifli bölüm kutusu
public sealed class KilimCard : Panel
{
    public KilimCard()
    {
        Dock = DockStyle.Fill;
        BackColor = KilimTheme.Paper;
        Padding = new Padding(18);
        Margin = new Padding(10);
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var outer = new Pen(KilimTheme.Red, 3);
        using var inner = new Pen(KilimTheme.Mustard, 1);
        e.Graphics.DrawRectangle(outer, 2, 2, Width - 5, Height - 5);
        e.Graphics.DrawRectangle(inner, 7, 7, Width - 15, Height - 15);

        foreach (int x in new[] { 10, Width - 11 })
            foreach (int y in new[] { 10, Height - 11 })
                KilimTheme.DrawSteppedDiamond(e.Graphics, x, y, 8, KilimTheme.Indigo, KilimTheme.Mustard);
    }
}

// Mikrofon ses seviyesini baklava dizisi olarak gösterir
public sealed class MicLevelBar : Control
{
    private const int Count = 14;
    private int _level;

    public MicLevelBar()
    {
        Dock = DockStyle.Fill;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = KilimTheme.Paper;
    }

    // 0 - 100 arası değer
    public void SetLevel(int level)
    {
        _level = Math.Clamp(level, 0, 100);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        int active = (int)Math.Ceiling(_level * Count / 100.0);
        int cell = Width / Count;
        int radius = Math.Max(3, Math.Min(cell, Height) / 2 - 2);

        for (int i = 0; i < Count; i++)
        {
            Color color = i < active ? KilimTheme.Red : KilimTheme.Cream;
            KilimTheme.DrawSteppedDiamond(e.Graphics, i * cell + cell / 2, Height / 2, radius, color);
        }
    }
}
