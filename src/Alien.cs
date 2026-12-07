using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Duo
{
    internal static partial class Alien
    {
        // Each cell is one pixel. The centre seam belongs to the two palettes.
        static readonly string[] Mask = {
            "       @@              @@       ",
            "      @++@            @++@      ",
            "       @@              @@       ",
            "        @@            @@        ",
            "         @@   @@@@   @@         ",
            "          @@@@@@@@@@@@          ",
            "       @@@++++++++++++@@@       ",
            "     @@++**************++@@     ",
            "    @++******************++@    ",
            "   @++*****++++++++++*****++@   ",
            "   @+***++++++++++++++++***+@   ",
            "  @++**++++++++++++++++++**++@  ",
            "  @++++@@@@@@@@@@@@@@@@@@++++@  ",
            " @@+++@::::::::::::::::::@+++@@ ",
            "@++@++@::::::::::::::::::@++@++@",
            "@++@++@::::::::::::::::::@++@++@",
            " @@+++@::::::::::::::::::@+++@@ ",
            "  @++++@@@@@@@@@@@@@@@@@@++++@  ",
            "   @++++++++++++++++++++++++@   ",
            "    @@++----++++++++----++@@    ",
            "      @@@++++++++++++++@@@      ",
            "         @@@@++++++@@@@         ",
            "       @@+++@@@@@@@@+++@@       ",
            "      @++@++++++++++++@++@      ",
            "      @++@+++++@@+++++@++@      ",
            "       @@ @++++@@++++@ @@       ",
            "          @@@@@  @@@@@          "
        };
        internal static readonly Color Orange = Color.FromArgb(255, 164, 95), Green = Color.FromArgb(116, 232, 157);
        static readonly SolidBrush Ink = new SolidBrush(Color.FromArgb(28, 39, 43)),
            Visor = new SolidBrush(Color.FromArgb(40, 53, 59)),
            Left = new SolidBrush(Color.FromArgb(226, 117, 67)), Right = new SolidBrush(Color.FromArgb(66, 175, 125)),
            LeftLight = new SolidBrush(Orange), RightLight = new SolidBrush(Green),
            LensRim = new SolidBrush(Color.FromArgb(115, 25, 35)),
            LensRed = new SolidBrush(Color.FromArgb(245, 44, 47)),
            LensCore = new SolidBrush(Color.FromArgb(255, 196, 76)),
            LeftShade = new SolidBrush(Color.FromArgb(171, 85, 55)), RightShade = new SolidBrush(Color.FromArgb(47, 128, 100));
        internal static void Draw(Graphics g, int x, int y, int scale, int frame, Reading left, Reading right, DateTime now, bool pause, string mascot = "duo")
        {
            bool active = !pause && (left.Working(now) || right.Working(now));
            int phase = frame % (active ? 6 : 12);
            y += phase < (active ? 3 : 6) ? 0 : scale;
            if (mascot == "hal" || mascot == "byte")
            {
                DrawVariant(g, x, y, scale, frame, left, right, now, pause, mascot);
                return;
            }
            for (int row = 0; row < Mask.Length; row++)
                for (int col = 0; col < Mask[row].Length; col++)
                {
                    char pixel = Mask[row][col];
                    if (pixel == ' ') continue;
                    bool l = col < 16;
                    Brush brush = pixel == '@' ? Ink : pixel == ':' ? Visor : pixel == '*' ? (l ? LeftLight : RightLight) :
                        pixel == '-' ? (l ? LeftShade : RightShade) : (l ? Left : Right);
                    g.FillRectangle(brush, x + col * scale, y + row * scale, scale, scale);
                }
            Eye(g, x + 8 * scale, y + 14 * scale, scale, frame, LeftLight, left, now, pause, false);
            Eye(g, x + 19 * scale, y + 14 * scale, scale, frame, LensRed, right, now, pause, true);
            Beacon(g, x + 7 * scale, y + scale, scale, LeftLight, left, now, pause);
            Beacon(g, x + 23 * scale, y + scale, scale, RightLight, right, now, pause);
        }
        static void Beacon(Graphics g, int x, int y, int s, Brush color, Reading reading, DateTime now, bool paused)
        {
            bool measured = reading.Tokens.HasValue || reading.Short != null || reading.Week != null;
            Brush lamp = paused || !measured ? Brushes.SlateGray : color;
            g.FillRectangle(lamp, x, y, 2*s, s);
            if (!paused && reading.RecentUsage(now)) g.FillRectangle(Brushes.Ivory, x, y, s, s);
        }
        static void Eye(Graphics g, int x, int y, int s, int frame, Brush color, Reading r, DateTime now, bool paused, bool lens)
        {
            if (paused || frame % 23 == 21) { g.FillRectangle(color, x, y + s, 5 * s, s); return; }
            if (lens)
            {
                g.FillRectangle(LensRim, x+s, y-s, 3*s, 5*s);
                g.FillRectangle(LensRim, x, y, 5*s, 3*s);
                g.FillRectangle(LensRed, x+s, y, 3*s, 3*s);
                if (r.Alert)
                {
                    g.FillRectangle(LensCore, x+2*s, y-s, s, 3*s);
                    g.FillRectangle(LensCore, x+2*s, y+3*s, s, s);
                }
                else
                {
                    bool pulse = r.Working(now) && frame % 6 < 3;
                    g.FillRectangle(pulse ? Brushes.LightYellow : LensCore, x+2*s, y+s, s, s);
                }
                return;
            }
            if (r.Alert)
            {
                g.FillRectangle(color, x + 2*s, y - s, s, 3*s);
                g.FillRectangle(color, x + 2*s, y + 3*s, s, s); return;
            }
            if (r.Working(now))
            {
                int d = frame % 6 < 3 ? s : 0;
                for (int i = 0; i < 3; i++)
                    g.FillRectangle(color, x + i*s + d, y + Math.Abs(1-i)*s, 2*s, s);
            }
            else
            {
                g.FillRectangle(color, x+s, y, 3*s, 3*s);
                g.FillRectangle(Brushes.WhiteSmoke, x+s, y, s, s);
            }
        }
        internal static Bitmap IconBitmap(string mascot = "duo")
        {
            var bmp = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(bmp))
                Draw(g, 0, 1, 1, 0, new Reading(), new Reading(), DateTime.UtcNow, false, mascot);
            return bmp;
        }
    }
}
