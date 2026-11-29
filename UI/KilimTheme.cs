using System.Drawing.Drawing2D;

namespace SpeechApp;

// Kök boya tonlarından oluşan renkler ve ortak motif çizimleri
public static class KilimTheme
{
    public static readonly Color Red = Color.FromArgb(142, 44, 35);
    public static readonly Color Indigo = Color.FromArgb(31, 53, 86);
    public static readonly Color Mustard = Color.FromArgb(200, 148, 46);
    public static readonly Color Green = Color.FromArgb(75, 98, 62);
    public static readonly Color Cream = Color.FromArgb(243, 233, 210);
    public static readonly Color Paper = Color.FromArgb(253, 249, 238);
    public static readonly Color Brown = Color.FromArgb(62, 39, 28);
    private static readonly Color Disabled = Color.FromArgb(176, 164, 145);

    // Kilimlerdeki basamaklı baklava (göz) motifi
    public static void DrawSteppedDiamond(Graphics g, int centerX, int centerY, int radius, params Color[] colors)
    {
        const int steps = 4;
        for (int layer = 0; layer < colors.Length; layer++)
        {
            int size = radius * (colors.Length - layer) / colors.Length;
            int stepHeight = Math.Max(1, size / steps);
            using var brush = new SolidBrush(colors[layer]);

            for (int i = 0; i < steps; i++)
            {
                int halfWidth = size * (i + 1) / steps;
                int offset = (steps - i) * stepHeight;
                g.FillRectangle(brush, centerX - halfWidth, centerY - offset, 2 * halfWidth, stepHeight);
                g.FillRectangle(brush, centerX - halfWidth, centerY + offset - stepHeight, 2 * halfWidth, stepHeight);
            }
        }
    }

    // Zikzak kenar suyu ve ortasında tekrarlanan baklavalar
    public static void DrawBorderBand(Graphics g, Rectangle area)
    {
        if (area.Width <= 0 || area.Height < 16) return;

        GraphicsState state = g.Save();
        g.SetClip(area);
        using (var background = new SolidBrush(Red))
            g.FillRectangle(background, area);

        const int tooth = 12;
        using (var teeth = new SolidBrush(Cream))
        {
            for (int x = area.Left; x < area.Right; x += tooth)
            {
                g.FillPolygon(teeth, new[]
                {
                    new Point(x, area.Top), new Point(x + tooth, area.Top), new Point(x + tooth / 2, area.Top + 6)
                });
                g.FillPolygon(teeth, new[]
                {
                    new Point(x, area.Bottom), new Point(x + tooth, area.Bottom), new Point(x + tooth / 2, area.Bottom - 6)
                });
            }
        }

        int radius = Math.Max(4, area.Height / 2 - 8);
        int spacing = radius * 2 + 14;
        int middle = area.Top + area.Height / 2;
        for (int x = area.Left + spacing / 2; x < area.Right + radius; x += spacing)
        {
            DrawSteppedDiamond(g, x, middle, radius, Indigo, Cream, Mustard, Brown);
            DrawSteppedDiamond(g, x + spacing / 2, middle, 4, Mustard);
        }
        g.Restore(state);
    }

    public static Button CreateButton(string text, Color color)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            MinimumSize = new Size(0, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(4)
        };
        button.FlatAppearance.BorderColor = Mustard;
        button.FlatAppearance.BorderSize = 2;
        button.EnabledChanged += (_, _) => button.BackColor = button.Enabled ? color : Disabled;
        return button;
    }
}
