using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("ToolBox")]
[assembly: System.Reflection.AssemblyProduct("ToolBox")]
[assembly: System.Reflection.AssemblyCompany("notnixxus")]
[assembly: System.Reflection.AssemblyVersion("6.6.0.0")]
// Windows-DLLs (dwmapi, uxtheme, …) nur aus System32 laden – nie eine gleichnamige DLL aus dem Ordner,
// in dem die EXE liegt (z. B. Downloads). Schützt die mit Adminrechten laufende ToolBox.
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]

namespace ToolBox
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // CMD-Start-Animation (abschaltbar in den Einstellungen oder mit /nointro)
            bool noIntro = false;
            foreach (string a in args)
                if (string.Equals(a, "/nointro", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, "-nointro", StringComparison.OrdinalIgnoreCase)) noIntro = true;
            string le; int lang, theme;
            Store.LoadPrefs(out le, out lang, out theme);
            if (!noIntro && Store.IntroEnabled != 0) Intro.Play(lang, theme);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // =====================================================================
    //  Start-Animation: Schriftzug in einem Konsolenfenster vor dem Start
    //  Beliebige Taste = überspringen / fortfahren.
    // =====================================================================
    static class Intro
    {
        [DllImport("kernel32.dll")] static extern bool AllocConsole();
        [DllImport("kernel32.dll")] static extern bool FreeConsole();

        static readonly string[] Art = {
            "########  #######   #######  ##       ########   #######  ##     ##",
            "   ##    ##     ## ##     ## ##       ##     ## ##     ##  ##   ## ",
            "   ##    ##     ## ##     ## ##       ##     ## ##     ##   ## ##  ",
            "   ##    ##     ## ##     ## ##       ########  ##     ##    ###   ",
            "   ##    ##     ## ##     ## ##       ##     ## ##     ##   ## ##  ",
            "   ##    ##     ## ##     ## ##       ##     ## ##     ##  ##   ## ",
            "   ##     #######   #######  ######## ########   #######  ##     ##",
        };

        public static void Play(int lang, int theme)
        {
            if (!AllocConsole()) return;
            try
            {
                ConsoleColor acc = ConsoleColor.Red;
                try
                {
                    int t = Math.Max(0, Math.Min(Theme.PsColors.Length - 1, theme));
                    acc = (ConsoleColor)Enum.Parse(typeof(ConsoleColor), Theme.PsColors[t]);
                }
                catch { }
                Render(lang != 1, acc, true);
            }
            catch { }
            finally
            {
                try { Console.ResetColor(); } catch { }
                FreeConsole();
            }
        }

        static void Render(bool de, ConsoleColor acc, bool waitKey)
        {
            Console.Title = "ToolBox";
            try { Console.SetWindowSize(Math.Min(92, Console.LargestWindowWidth), Math.Min(22, Console.LargestWindowHeight)); } catch { }
            Console.BackgroundColor = ConsoleColor.Black;
            Console.Clear();
            try { Console.CursorVisible = false; } catch { }
            int w = 80;
            try { w = Console.WindowWidth; } catch { }

            // Schriftzug Zeile für Zeile, danach Name und Version – sonst nichts
            Console.WriteLine();
            Console.WriteLine();
            Console.WriteLine();
            int pad = Math.Max(0, (w - Art[0].Length) / 2);
            Console.ForegroundColor = acc;
            foreach (string line in Art)
            {
                Console.WriteLine(new string(' ', pad) + line);
                Pause(35);
            }
            Console.WriteLine();
            Console.WriteLine();
            Center("ToolBox " + Telemetry.VERSION + (de ? " von notnixxus" : " by notnixxus"), w, ConsoleColor.Gray);
            Console.WriteLine();
            Center(de ? "Weiter mit einer beliebigen Taste ..." : "Press any key to continue ...", w, ConsoleColor.DarkGray);
            if (waitKey) Console.ReadKey(true);
        }

        static void Center(string s, int w, ConsoleColor c)
        {
            Console.ForegroundColor = c;
            Console.WriteLine(new string(' ', Math.Max(0, (w - s.Length) / 2)) + s);
        }

        // wartet, bricht aber sofort ab, sobald eine Taste gedrückt wurde (= Intro überspringen)
        static void Pause(int ms)
        {
            try { if (Console.KeyAvailable) return; } catch { }
            System.Threading.Thread.Sleep(ms);
        }
    }

    // =====================================================================
    //  Farben & Schriften: Holo-Look – dunkles Indigo und eine schillernde
    //  Hologramm-Folie nach Wahl (Regenbogen, Rosé, Eis, Aurora, Gold, Lavendel)
    // =====================================================================
    static class Theme
    {
        static Color Rgb(int r, int g, int b) { return Color.FromArgb(r, g, b); }
        static Color Hex(int v) { return Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255); }

        // Flächen, Linien und Schrift – immer dunkel (Indigo)
        public static readonly Color BgTop = Rgb(27, 21, 69);              // hintergrund ganz oben
        public static readonly Color Bg = Rgb(22, 17, 57);                 // hintergrund weiter unten und in dialogen
        public static readonly Color Side = Rgb(20, 15, 53);               // seitenleiste (oben) und titelleiste
        public static readonly Color SideLine = Rgb(46, 39, 94);           // fensterrand (windows 11)
        public static readonly Color Surface = Rgb(34, 29, 69);            // karten und verlauf
        public static readonly Color Line = Rgb(56, 50, 96), LineStrong = Rgb(82, 74, 132);    // ränder
        public static readonly Color Control = Rgb(44, 38, 86), ControlHover = Rgb(55, 48, 102), ControlPressed = Rgb(34, 29, 70);   // nebenknöpfe
        public static readonly Color Field = Rgb(18, 14, 44);              // eingabefelder
        public static readonly Color Track = Rgb(54, 48, 94);              // leere balken
        public static readonly Color Text = Rgb(244, 242, 255), Muted = Rgb(173, 167, 207), Faint = Rgb(140, 134, 184);
        public static readonly Color NavText = Rgb(203, 198, 234), NavIcon = Rgb(143, 136, 191);   // seitenleiste
        public static readonly Color Ok = Rgb(110, 231, 168), Warn = Rgb(255, 200, 112), Danger = Rgb(255, 128, 148);
        public static readonly Color WarnA = Rgb(255, 227, 143), WarnB = Rgb(255, 159, 69);    // verlauf für "vorsicht"
        public static readonly Color InkDark = Rgb(26, 20, 51);            // schrift und symbole auf der folie

        // Die sieben Folien: Farben entlang der Folie, Reihenfolge wie die Namen th0 … th6
        static readonly int[][] Foils = {
            new int[] { 0xFF9BD6, 0xBBA2FF, 0x84D9FF, 0x9EFFD2, 0xFFF19C, 0xFFB0D8, 0xB8A0FF },   // regenbogen
            new int[] { 0xFF9EC0, 0xFFC4D6, 0xFFD0B0, 0xFFEBC4, 0xFFBFD0, 0xF0A2D6, 0xFFB4C8 },   // rosé
            new int[] { 0x9FE8FF, 0xC3D2FF, 0xE6F5FF, 0xA4EEF4, 0xB6C0FF, 0xD8F1FF, 0x9CD6FF },   // eis
            new int[] { 0x7CFFC2, 0x7BE6FF, 0x9CB2FF, 0xC7A0FF, 0x88F4DE, 0xA6FFB6, 0x7CDEFF },   // aurora
            new int[] { 0xFFE596, 0xFFC487, 0xFFAD9E, 0xFFD7A5, 0xFFF2B8, 0xFFBD8C, 0xFFDF96 },   // gold
            new int[] { 0xD9B8FF, 0xB5A6FF, 0xF0BEFF, 0xC6C6FF, 0xE6B6FF, 0xBDAEFF, 0xD2C0FF },   // lavendel
            new int[] { 0x9C88FF, 0xB3A2FF, 0x96AEFF, 0x7CCBFF, 0x66E2F2, 0xA6F0FF, 0x8FD8FF },   // nx violett (violett → cyan, das design aller apps)
        };
        static readonly float[] FoilPos = { 0f, 0.17f, 0.34f, 0.50f, 0.64f, 0.80f, 1f };
        // je folie: schrift und symbole (gut lesbar auf dunklem grund), leuchten, leuchtfleck im hintergrund
        static readonly int[] Accents = { 0xC6B2FF, 0xFFB3CC, 0xA9E4FF, 0x8CF5CF, 0xFFD48A, 0xCDB6FF, 0xA592FF };
        static readonly int[] Glows = { 0xBEAAFF, 0xFFAAC8, 0xA0D2FF, 0x82F0C8, 0xFFD28C, 0xCDB4FF, 0x9C86FF };
        static readonly int[] Spots = { 0x3A2A86, 0x5A2A6E, 0x23407E, 0x1F4A70, 0x5A3A5E, 0x46308E, 0x33289A };
        public static readonly string[] PsColors = { "Magenta", "Red", "Cyan", "Green", "Yellow", "Blue", "Magenta" };
        public static int Count { get { return Foils.Length; } }

        public static int Current;      // gewählte folie (0..6)
        public static Color Accent;     // schrift und symbole in der farbe der folie
        public static Color Glow;       // leuchten und weiche schatten
        public static Color Ink;        // schrift auf der folie (knöpfe, markierung)
        public static Color AccentTint; // zarte akzent-fläche auf karten (z. b. status "aktiv")
        public static Color Spot;       // leuchtfleck oben rechts im hintergrund

        static Theme() { InitFonts(); Apply(0); }

        public static void Apply(int i)
        {
            if (i < 0 || i >= Foils.Length) i = 0;
            Current = i;
            Accent = Readable(Hex(Accents[i]), Surface);
            Glow = Hex(Glows[i]);
            Ink = InkDark;
            AccentTint = Mix(Surface, Accent, 0.14);
            Spot = Hex(Spots[i]);
            Backdrop.Reset();
        }

        public static Color Scale(Color c, double f)
        {
            return Color.FromArgb(Math.Min(255, (int)(c.R * f)), Math.Min(255, (int)(c.G * f)), Math.Min(255, (int)(c.B * f)));
        }

        public static Color Lighten(Color c, double f)
        {
            return Color.FromArgb(c.R + (int)((255 - c.R) * f), c.G + (int)((255 - c.G) * f), c.B + (int)((255 - c.B) * f));
        }

        public static Color Mix(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(int a, Color c) { return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B); }

        // Kontrast nach WCAG (1 … 21)
        static double Lin(int v) { double x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
        static double Lum(Color c) { return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B); }
        public static double Contrast(Color a, Color b)
        {
            double x = Lum(a) + 0.05, y = Lum(b) + 0.05;
            return x > y ? x / y : y / x;
        }

        // so lange aufhellen, bis die farbe auf dem grund gut lesbar ist (mindestens 4,5 : 1)
        static Color Readable(Color c, Color bg)
        {
            for (int n = 0; n < 12 && Contrast(c, bg) < 4.6; n++) c = Lighten(c, 0.08);
            return c;
        }

        // ---- die Folie ----
        // farbe der folie v an der stelle t (0 … 1)
        public static Color FoilAt(int v, double t)
        {
            int[] f = Foils[Math.Max(0, Math.Min(Foils.Length - 1, v))];
            t = Math.Max(0, Math.Min(1, t));
            int i = 1;
            while (i < FoilPos.Length - 1 && t > FoilPos[i]) i++;
            return Mix(Hex(f[i - 1]), Hex(f[i]), (t - FoilPos[i - 1]) / (FoilPos[i] - FoilPos[i - 1]));
        }

        // heller glanzstreifen quer über der folie: deckkraft (0 … 0,5) an der stelle t
        public static double GlintAt(double t) { return Math.Max(0, 1 - Math.Abs(t - 0.46) / 0.12) * 0.5; }

        // pinsel mit der folie v; angle wie bei LinearGradientBrush (0 = von links nach rechts, 90 = von oben nach unten),
        // light > 0 hellt auf (maus darüber), < 0 dunkelt ab (gedrückt), alpha < 255 = durchscheinend
        static LinearGradientBrush FoilBrush(RectangleF r, float angle, double light, int v, int alpha)
        {
            int[] f = Foils[Math.Max(0, Math.Min(Foils.Length - 1, v))];
            Color[] cs = new Color[f.Length];
            for (int i = 0; i < f.Length; i++)
            {
                Color c = Hex(f[i]);
                if (light > 0) c = Lighten(c, light); else if (light < 0) c = Scale(c, 1 + light);
                cs[i] = Alpha(alpha, c);
            }
            LinearGradientBrush lb = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), cs[0], cs[cs.Length - 1], angle);
            ColorBlend cb = new ColorBlend(cs.Length);
            cb.Colors = cs; cb.Positions = FoilPos;
            lb.InterpolationColors = cb;
            return lb;
        }

        // fläche (path, umrandet von r) mit der folie füllen, auf wunsch mit glanzstreifen
        public static void FoilFill(Graphics g, GraphicsPath path, RectangleF r, float angle, double light, bool glint, int v)
        {
            if (r.Width < 1 || r.Height < 1) return;
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush lb = FoilBrush(r, angle, light, v, 255)) g.FillPath(lb, path);
            if (glint)
                using (LinearGradientBrush gb = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Color.Transparent, Color.Transparent, angle + 12f))
                {
                    Color clear = Color.FromArgb(0, 255, 255, 255);
                    ColorBlend cb = new ColorBlend(5);
                    cb.Colors = new Color[] { clear, clear, Color.FromArgb(128, 255, 255, 255), clear, clear };
                    cb.Positions = new float[] { 0f, 0.34f, 0.46f, 0.58f, 1f };
                    gb.InterpolationColors = cb;
                    g.FillPath(gb, path);
                }
            g.SmoothingMode = sm;
        }

        // abgerundete fläche mit der gewählten folie
        public static void FoilRect(Graphics g, RectangleF r, float rad, float angle, double light, bool glint)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (GraphicsPath gp = Round(r, rad)) FoilFill(g, gp, r, angle, light, glint, Current);
        }

        // schmaler rand aus folie um eine abgerundete fläche (z. b. kachel unter der maus)
        public static void FoilEdge(Graphics g, RectangleF r, float rad, float width)
        {
            if (r.Width < 2 || r.Height < 2) return;
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF er = new RectangleF(r.X + width / 2, r.Y + width / 2, r.Width - width, r.Height - width);
            using (LinearGradientBrush lb = FoilBrush(r, 10f, 0, Current, 255))
            using (Pen p = new Pen(lb, width))
            using (GraphicsPath gp = Round(er, Math.Max(0, rad - width / 2))) g.DrawPath(p, gp);
            g.SmoothingMode = sm;
        }

        // senkrechte linie aus folie (rand der seitenleiste)
        public static void FoilLine(Graphics g, RectangleF r, int alpha)
        {
            if (r.Width <= 0 || r.Height < 1) return;
            using (LinearGradientBrush lb = FoilBrush(r, 90f, 0, Current, alpha)) g.FillRectangle(lb, r);
        }

        // ---- Schriften: Segoe UI für Text, die breite Michroma für Überschriften ----
        // Michroma (SIL Open Font License, src/fonts) steckt in der exe und wird beim Start
        // für GDI+ und GDI angemeldet. Fehlt sie, nehmen Überschriften Segoe UI Semibold (schmaler, passt also immer).
        public const string Mono = "Consolas";   // nur für echte Befehle und den Wiederherstellungscode
        static string ui = "Segoe UI", uiSemi = "Segoe UI Semibold";
        static bool uiSemiAsBold;
        static FontFamily displayFamily;          // die eingebaute schrift (null = nicht geladen)
#pragma warning disable 414   // beide werden nur gehalten: die schrift muss bis zum programmende geladen bleiben
        static PrivateFontCollection fontStore;
        static IntPtr fontMem = IntPtr.Zero;
#pragma warning restore 414

        [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr data, uint size, IntPtr reserved, out uint count);

        static void InitFonts()
        {
            try
            {
                HashSet<string> have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (InstalledFontCollection fc = new InstalledFontCollection())
                    foreach (FontFamily ff in fc.Families) have.Add(ff.Name);
                if (!have.Contains("Segoe UI")) ui = have.Contains("Tahoma") ? "Tahoma" : FontFamily.GenericSansSerif.Name;
                if (!have.Contains("Segoe UI Semibold")) { uiSemi = ui; uiSemiAsBold = true; }
            }
            catch { }
            LoadDisplayFont();
        }

        // eingebaute schrift aus der exe laden: für GDI+ (Font-Objekte) und für GDI (TextRenderer, Labels)
        static bool LoadDisplayFont()
        {
            IntPtr mem = IntPtr.Zero;
            PrivateFontCollection pfc = null;
            try
            {
                byte[] data;
                using (Stream st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("ToolBox.Display.ttf"))
                {
                    if (st == null || st.Length < 1000 || st.Length > 4000000) return false;
                    data = new byte[st.Length];
                    int read = 0, n;
                    while (read < data.Length && (n = st.Read(data, read, data.Length - read)) > 0) read += n;
                    if (read != data.Length) return false;
                }
                mem = Marshal.AllocCoTaskMem(data.Length);   // GDI+ liest die schrift von hier, solange das programm läuft
                Marshal.Copy(data, 0, mem, data.Length);
                bool gdi;
                try { uint count; gdi = AddFontMemResourceEx(mem, (uint)data.Length, IntPtr.Zero, out count) != IntPtr.Zero; }
                catch (DllNotFoundException) { gdi = true; }          // Mono: dort zeichnet TextRenderer über GDI+
                catch (EntryPointNotFoundException) { gdi = true; }
                if (!gdi) { Marshal.FreeCoTaskMem(mem); return false; }
                pfc = new PrivateFontCollection();
                pfc.AddMemoryFont(mem, data.Length);
                if (pfc.Families.Length == 0 || !pfc.Families[0].IsStyleAvailable(FontStyle.Regular)) { pfc.Dispose(); return false; }
                using (Font test = new Font(pfc.Families[0], 11f, FontStyle.Regular)) { }
                fontStore = pfc; fontMem = mem;
                displayFamily = pfc.Families[0];
                return true;
            }
            catch
            {
                // den speicher nicht freigeben: GDI hat die schrift vielleicht schon angemeldet
                if (pfc != null) try { pfc.Dispose(); } catch { }
                return false;
            }
        }

        public static Font Ui(float size) { return new Font(ui, size); }
        public static Font UiSemi(float size) { return uiSemiAsBold ? new Font(uiSemi, size, FontStyle.Bold) : new Font(uiSemi, size); }
        public static Font Display(float size) { return displayFamily != null ? new Font(displayFamily, size, FontStyle.Regular) : UiSemi(size); }
        public static Font Code(float size, bool bold = false) { return bold ? new Font(Mono, size, FontStyle.Bold) : new Font(Mono, size); }

        // abstand von der oberkante einer textzeile (TextRenderer, ohne rand) bis zur oberkante der großbuchstaben, in pixeln.
        // damit sitzen überschriften genau, egal welche schrift geladen ist (Michroma hat oben viel luft).
        static readonly Dictionary<string, int> capCache = new Dictionary<string, int>();
        public static int CapOffset(Font f)
        {
            string key = f.Name + "|" + f.SizeInPoints + "|" + f.Style;
            int v;
            if (capCache.TryGetValue(key, out v)) return v;
            v = 0;
            try
            {
                TextFormatFlags fl = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
                Size sz = TextRenderer.MeasureText("H", f, Size.Empty, fl);
                using (Bitmap b = new Bitmap(Math.Max(1, sz.Width), Math.Max(1, sz.Height)))
                {
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        g.Clear(Color.White);
                        TextRenderer.DrawText(g, "H", f, Point.Empty, Color.Black, Color.White, fl);
                    }
                    bool found = false;
                    for (int y = 0; y < b.Height && !found; y++)
                        for (int x = 0; x < b.Width; x++)
                            if (b.GetPixel(x, y).R < 128) { v = y; found = true; break; }
                }
            }
            catch { v = 0; }
            capCache[key] = v;
            return v;
        }

        // ---- abgerundete Flächen ----
        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d < 1f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // gefüllte, abgerundete Fläche mit Rand (edge.A == 0 -> ohne Rand)
        public static void RoundRect(Graphics g, RectangleF r, float rad, Color fill, Color edge)
        {
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (fill.A > 0)
                using (GraphicsPath gp = Round(r, rad))
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
            if (edge.A > 0)
                using (GraphicsPath gp = Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), Math.Max(0, rad - 0.5f)))
                using (Pen p = new Pen(edge)) g.DrawPath(p, gp);
            g.SmoothingMode = sm;
        }

        // abgerundete Fläche mit Farbverlauf (winkel: 0 = von links nach rechts, 90 = von oben nach unten)
        public static void GradRect(Graphics g, RectangleF r, float rad, Color a, Color b, float angle)
        {
            if (r.Width < 1 || r.Height < 1) return;
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF br = RectangleF.Inflate(r, 1, 1);   // etwas größer, sonst entsteht an der kante eine naht
            using (LinearGradientBrush lb = new LinearGradientBrush(br, a, b, angle))
            using (GraphicsPath gp = Round(r, rad)) g.FillPath(lb, gp);
            g.SmoothingMode = sm;
        }

        // weiches Leuchten um eine abgerundete Fläche (mehrere halbtransparente Schichten nach außen)
        public static void GlowRect(Graphics g, RectangleF r, float rad, Color c, int alpha, float spread)
        {
            int n = Math.Max(2, (int)Math.Round(spread));
            int step = Math.Max(1, (int)Math.Round(255 * (1 - Math.Pow(1 - alpha / 255.0, 1.0 / n))));
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Alpha(step, c)))
                for (int i = n; i >= 1; i--)
                    using (GraphicsPath gp = Round(RectangleF.Inflate(r, i, i), rad + i)) g.FillPath(b, gp);
            g.SmoothingMode = sm;
        }

        // malt, was hinter einem Steuerelement liegt: den Hintergrund der Seite oder die Farbe der Karte
        public static void Behind(Control c, Graphics g)
        {
            Control p = c.Parent;
            GlowPanel gp = p as GlowPanel;
            if (gp == null) { g.Clear(p != null && p.BackColor.A == 255 ? p.BackColor : Bg); return; }
            GraphicsState st = g.Save();
            g.TranslateTransform(-c.Left, -c.Top);
            gp.PaintBackdrop(g, c.Bounds);
            g.Restore(st);
        }

        // Große Überschrift als fertiges Bild: Schrift (über GDI, damit die eingebaute Schrift greift),
        // gefüllt mit der Folie samt Glanzstreifen, darunter ein weiches Leuchten.
        // pad = Rand um die Schrift (für das Leuchten), ink = wo die Schrift im Bild wirklich liegt.
        public static Bitmap FoilText(string text, Font f, double glowAlpha, float blur, out int pad, out Rectangle ink)
        {
            TextFormatFlags fl = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            Size ts = TextRenderer.MeasureText(text, f, Size.Empty, fl);
            int r = Math.Max(1, (int)Math.Round(blur));
            pad = 3 * r + 2;
            ink = Rectangle.Empty;
            if (string.IsNullOrEmpty(text) || ts.Width <= 0 || ts.Height <= 0) return null;
            int w = ts.Width + 2 * pad, h = ts.Height + 2 * pad;

            // 1) schrift schwarz auf weiß zeichnen und daraus die deckung (0 … 1) lesen
            double[] cov = new double[w * h];
            using (Bitmap m = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics mg = Graphics.FromImage(m))
                {
                    mg.Clear(Color.White);
                    TextRenderer.DrawText(mg, text, f, new Point(pad, pad), Color.Black, Color.White, fl);
                }
                int[] px = new int[w * h];
                System.Drawing.Imaging.BitmapData bd = m.LockBits(new Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                try { for (int y = 0; y < h; y++) Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), px, y * w, w); }
                finally { m.UnlockBits(bd); }
                for (int i = 0; i < px.Length; i++)
                {
                    int v = px[i];
                    cov[i] = 1.0 - (((v >> 16) & 255) + ((v >> 8) & 255) + (v & 255)) / 765.0;
                }
            }

            // 2) wo liegt die schrift? (die folie spannt sich genau darüber; zum ausrichten)
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (cov[y * w + x] > 0.04)
                    {
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
            if (x1 < 0) return null;
            ink = Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);

            // 3) leuchten: deckung weichzeichnen (dreimal kastenunschärfe ~ gauß)
            double[] bl = (double[])cov.Clone();
            double[] tmp = new double[w * h];
            for (int pass = 0; pass < 3; pass++)
            {
                BoxBlur(bl, tmp, w, h, r, true);
                BoxBlur(tmp, bl, w, h, r, false);
            }

            // 4) folie leicht schräg (10°) über die schrift, glanzstreifen etwas steiler (22°)
            double c1 = Math.Cos(10 * Math.PI / 180), s1 = Math.Sin(10 * Math.PI / 180);
            double c2 = Math.Cos(22 * Math.PI / 180), s2 = Math.Sin(22 * Math.PI / 180);
            double lo1 = x0 * c1 + y0 * s1, hi1 = x1 * c1 + y1 * s1;
            double lo2 = x0 * c2 + y0 * s2, hi2 = x1 * c2 + y1 * s2;
            Color gl = Glow;
            int cur = Current;
            int[] outPx = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    double ta = Math.Max(0, Math.Min(1, cov[i])), ga = Math.Max(0, Math.Min(1, bl[i] * glowAlpha));
                    double oa = ta + ga * (1 - ta);
                    if (oa <= 0.002) continue;
                    double cr = 0, cg = 0, cb = 0;
                    if (ta > 0)
                    {
                        Color fc = FoilAt(cur, (x * c1 + y * s1 - lo1) / Math.Max(1, hi1 - lo1));
                        double gw = GlintAt((x * c2 + y * s2 - lo2) / Math.Max(1, hi2 - lo2));
                        cr = fc.R + (255 - fc.R) * gw; cg = fc.G + (255 - fc.G) * gw; cb = fc.B + (255 - fc.B) * gw;
                    }
                    double rr = (cr * ta + gl.R * ga * (1 - ta)) / oa;
                    double rg = (cg * ta + gl.G * ga * (1 - ta)) / oa;
                    double rb = (cb * ta + gl.B * ga * (1 - ta)) / oa;
                    outPx[i] = ((int)Math.Round(oa * 255) << 24) | (Math.Min(255, (int)rr) << 16) | (Math.Min(255, (int)rg) << 8) | Math.Min(255, (int)rb);
                }
            Bitmap res = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            System.Drawing.Imaging.BitmapData rd = res.LockBits(new Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try { for (int y = 0; y < h; y++) Marshal.Copy(outPx, y * w, new IntPtr(rd.Scan0.ToInt64() + (long)y * rd.Stride), w); }
            finally { res.UnlockBits(rd); }
            return res;
        }

        // kastenunschärfe in einer richtung (laufende summe)
        static void BoxBlur(double[] src, double[] dst, int w, int h, int r, bool horizontal)
        {
            int n = horizontal ? w : h, lines = horizontal ? h : w;
            double norm = 1.0 / (2 * r + 1);
            for (int l = 0; l < lines; l++)
            {
                double sum = 0;
                for (int i = -r; i <= r; i++)
                {
                    int j = Math.Max(0, Math.Min(n - 1, i));
                    sum += horizontal ? src[l * w + j] : src[j * w + l];
                }
                for (int i = 0; i < n; i++)
                {
                    if (horizontal) dst[l * w + i] = sum * norm; else dst[i * w + l] = sum * norm;
                    int add = Math.Min(n - 1, i + r + 1), rem = Math.Max(0, i - r);
                    sum += (horizontal ? src[l * w + add] : src[add * w + l]) - (horizontal ? src[l * w + rem] : src[rem * w + l]);
                }
            }
        }

        // App-Symbol: dunkler Werkzeugkasten auf einem Stück Folie (mehrere Größen in einer .ico)
        public static void DrawMark(Graphics g, float x, float y, float size, int variant)
        {
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(x, y, size, size);
            using (GraphicsPath gp = Round(r, size * 0.24f)) FoilFill(g, gp, r, 45f, 0, size >= 24, variant);
            Glyph.Draw(g, Glyph.Box, new RectangleF(x + size * 0.17f, y + size * 0.17f, size * 0.66f, size * 0.66f), InkDark, Math.Max(1.4f, size * 0.075f));
            g.SmoothingMode = sm;
        }

        public static Icon MakeIcon(int variant)
        {
            return new Icon(new MemoryStream(MakeIconBytes(variant)));
        }

        // .ico mit mehreren Größen: klassische 32-Bit-Bitmaps bis 64 px, 256 px als PNG (wie bei Windows üblich)
        public static byte[] MakeIconBytes(int variant)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 256 };
            List<byte[]> data = new List<byte[]>();
            foreach (int sz in sizes)
                using (Bitmap bmp = new Bitmap(sz, sz, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        DrawMark(g, 0, 0, sz, variant);
                    }
                    if (sz >= 256)
                        using (MemoryStream ms = new MemoryStream()) { bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png); data.Add(ms.ToArray()); }
                    else data.Add(DibEntry(bmp));
                }
            MemoryStream ico = new MemoryStream();
            BinaryWriter w = new BinaryWriter(ico);
            w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0); w.Write((ushort)1); w.Write((ushort)32);
                w.Write((uint)data[i].Length); w.Write((uint)offset);
                offset += data[i].Length;
            }
            foreach (byte[] d in data) w.Write(d);
            w.Flush();
            return ico.ToArray();
        }

        // ein Icon-Eintrag als Bitmap: Kopf, Farbpunkte (von unten nach oben, BGRA) und 1-Bit-Maske
        static byte[] DibEntry(Bitmap bmp)
        {
            int n = bmp.Width, stride = n * 4, maskStride = ((n + 31) / 32) * 4;
            MemoryStream ms = new MemoryStream();
            BinaryWriter w = new BinaryWriter(ms);
            w.Write(40); w.Write(n); w.Write(n * 2); w.Write((ushort)1); w.Write((ushort)32);
            w.Write(0); w.Write(stride * n + maskStride * n); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            byte[] px = new byte[stride * n];
            System.Drawing.Imaging.BitmapData bd = bmp.LockBits(new Rectangle(0, 0, n, n), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < n; y++)
                    Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), px, (n - 1 - y) * stride, stride);
            }
            finally { bmp.UnlockBits(bd); }
            w.Write(px);
            byte[] mask = new byte[maskStride * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    if (px[y * stride + x * 4 + 3] == 0) mask[y * maskStride + x / 8] |= (byte)(0x80 >> (x % 8));
            w.Write(mask);
            w.Flush();
            return ms.ToArray();
        }
    }

    // =====================================================================
    //  Hintergrund: Indigo, nach unten etwas dunkler, oben rechts ein weicher
    //  Leuchtfleck. Einmal berechnet (fein gerastert gegen Stufen), danach nur kopiert.
    // =====================================================================
    static class Backdrop
    {
        // bereich mit verlauf und leuchtfleck in logischen pixeln; x = 0 ist der linke rand der seitenfläche.
        // darunter ist der hintergrund einfarbig – so passt alles zusammen, auch wenn eine seite gescrollt ist.
        const int X0 = -216, X1 = 1136, H = 500;
        public const int SpotX = 613;                                     // mitte des leuchtflecks (x)
        static readonly double[] SpotAt = { SpotX, -66, 720, 400 };       // mitte x, mitte y, radius x, radius y
        static readonly int[,] Bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

        static Bitmap glow, side;
        static int glowKey = -1;
        static string sideKey = "";

        public static void Reset()
        {
            if (glow != null) { glow.Dispose(); glow = null; }
            glowKey = -1;
            if (side != null) { side.Dispose(); side = null; }
            sideKey = "";
        }

        // malt den Hintergrund in area (koordinaten von g); origin = ursprung des musters
        public static void Paint(Graphics g, Rectangle area, Point origin, float k)
        {
            if (area.Width <= 0 || area.Height <= 0) return;
            using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, area);
            int bh = (int)Math.Ceiling(H * k);
            Rectangle band = Rectangle.Intersect(area, new Rectangle(area.X, origin.Y, area.Width, bh));
            if (band.Width > 0 && band.Height > 0)
                using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(band.X, origin.Y - 1, band.Width, bh + 2), Theme.BgTop, Theme.Bg, 90f))
                    g.FillRectangle(lb, band);
            Bitmap bmp = Glow(k);
            if (bmp != null)
            {
                Rectangle img = new Rectangle(origin.X + (int)Math.Round(X0 * k), origin.Y, bmp.Width, bmp.Height);
                Rectangle dst = Rectangle.Intersect(area, img);
                if (dst.Width > 0 && dst.Height > 0)
                    g.DrawImage(bmp, dst, new Rectangle(dst.X - img.X, dst.Y - img.Y, dst.Width, dst.Height), GraphicsUnit.Pixel);
            }
        }

        // ein pixel: verlauf von oben nach unten plus leuchtfleck, mit feinem raster (bayer) gegen stufen
        static int Pixel(double r, double g, double b, int x, int y)
        {
            double t = (Bayer[y & 3, x & 3] + 0.5) / 16.0;
            int ir = Math.Max(0, Math.Min(255, (int)(r + t))), ig = Math.Max(0, Math.Min(255, (int)(g + t))), ib = Math.Max(0, Math.Min(255, (int)(b + t)));
            return (255 << 24) | (ir << 16) | (ig << 8) | ib;
        }

        static Bitmap ToBitmap(int[] px, int w, int h)
        {
            Bitmap bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            System.Drawing.Imaging.BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try { for (int y = 0; y < h; y++) Marshal.Copy(px, y * w, new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), w); }
            finally { bmp.UnlockBits(bd); }
            return bmp;
        }

        static Bitmap Glow(float k)
        {
            int key = Theme.Current * 100000 + (int)Math.Round(k * 1000);
            if (glow != null && glowKey == key) return glow;
            if (glow != null) { glow.Dispose(); glow = null; }
            glowKey = -1;
            try
            {
                int w = (int)Math.Ceiling((X1 - X0) * k), h = (int)Math.Ceiling(H * k);
                Color top = Theme.BgTop, bot = Theme.Bg, sc = Theme.Spot;
                int[] px = new int[w * h];
                for (int y = 0; y < h; y++)
                {
                    double ly = y / k, v = Math.Min(1, ly / H);
                    double br = top.R + (bot.R - top.R) * v, bg = top.G + (bot.G - top.G) * v, bb = top.B + (bot.B - top.B) * v;
                    double dy = (ly - SpotAt[1]) / SpotAt[3];
                    for (int x = 0; x < w; x++)
                    {
                        double dx = (x / k + X0 - SpotAt[0]) / SpotAt[2];
                        double d = Math.Sqrt(dx * dx + dy * dy) / 0.7;
                        double r = br, gg = bg, b = bb;
                        if (d < 1) { double a = 1 - d; r += (sc.R - r) * a; gg += (sc.G - gg) * a; b += (sc.B - b) * a; }
                        px[y * w + x] = Pixel(r, gg, b, x, y);
                    }
                }
                glow = ToBitmap(px, w, h);
                glowKey = key;
            }
            catch { glow = null; }
            return glow;
        }

        // Hintergrund der Seitenleiste (w x h geräte-pixel): wie die Seite, aber abgedunkelt, unten links ein
        // bläulicher Schimmer; rechts eine schmale Kante aus Folie, die leicht nach innen leuchtet.
        public static Bitmap Side(int w, int h, float k)
        {
            string key = w + "x" + h + "|" + k + "|" + Theme.Current;
            if (side != null && sideKey == key) return side;
            if (side != null) { side.Dispose(); side = null; }
            sideKey = "";
            if (w <= 0 || h <= 0) return null;
            try
            {
                Color top = Theme.BgTop, bot = Color.FromArgb(20, 16, 54), sc = Color.FromArgb(34, 48, 110), dark = Color.FromArgb(10, 7, 30);
                double[] spot = { 59, 708, 520, 320 };
                const double shade = 0.38;   // so stark ist die seitenleiste abgedunkelt
                int[] px = new int[w * h];
                for (int y = 0; y < h; y++)
                {
                    double ly = y / k, v = Math.Min(1, ly / 656.0);
                    double br = top.R + (bot.R - top.R) * v, bg = top.G + (bot.G - top.G) * v, bb = top.B + (bot.B - top.B) * v;
                    double dy = (ly - spot[1]) / spot[3];
                    for (int x = 0; x < w; x++)
                    {
                        double dx = (x / k - spot[0]) / spot[2];
                        double d = Math.Sqrt(dx * dx + dy * dy) / 0.7;
                        double r = br, gg = bg, b = bb;
                        if (d < 1) { double a = 1 - d; r += (sc.R - r) * a; gg += (sc.G - gg) * a; b += (sc.B - b) * a; }
                        r += (dark.R - r) * shade; gg += (dark.G - gg) * shade; b += (dark.B - b) * shade;
                        px[y * w + x] = Pixel(r, gg, b, x, y);
                    }
                }
                Bitmap bmp = ToBitmap(px, w, h);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    float ew = Math.Max(1f, 1.5f * k), gw = 10 * k;
                    RectangleF gr = new RectangleF(w - ew - gw, 0, gw, h);
                    using (LinearGradientBrush lb = new LinearGradientBrush(RectangleF.Inflate(gr, 1, 0), Theme.Alpha(0, Theme.Glow), Theme.Alpha(64, Theme.Glow), 0f))
                        g.FillRectangle(lb, gr);
                    Theme.FoilLine(g, new RectangleF(w - ew, 0, ew, h), 210);
                }
                side = bmp;
                sideKey = key;
            }
            catch { side = null; }
            return side;
        }
    }

    // Fläche mit dem Holo-Hintergrund (Fenster und Seiten). Beim Scrollen wandert das Muster mit dem Inhalt.
    class GlowPanel : Panel
    {
        public Point Origin;   // ursprung des musters bei scrollposition 0 (geräte-pixel)
        public float K = 1f;   // dpi-faktor

        public GlowPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Theme.Bg;
        }

        public void PaintBackdrop(Graphics g, Rectangle area)
        {
            Point s = AutoScrollPosition;
            Backdrop.Paint(g, area, new Point(Origin.X + s.X, Origin.Y + s.Y), K);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { PaintBackdrop(e.Graphics, e.ClipRectangle); }
    }

    // =====================================================================
    //  Linien-Symbole (Seitenleiste, Kacheln, App-Symbol)
    // =====================================================================
    static class Glyph
    {
        public const int Tools = 0, Shield = 1, Net = 2, Chip = 3, Gauge = 4, Keys = 5, File = 6, Eye = 7, Gear = 8, Key = 9;
        public const int Open = 20, Warning = 21, Box = 22, Lock = 23, Check = 24;

        public static void Draw(Graphics g, int kind, RectangleF r, Color c, float sw)
        {
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            Func<double, double, PointF> P = delegate (double a, double b) { return new PointF(x + (float)a * w, y + (float)b * h); };
            Func<double, double, double, RectangleF> C = delegate (double cx, double cy, double rr) { return new RectangleF(x + (float)(cx - rr) * w, y + (float)(cy - rr) * h, (float)(2 * rr) * w, (float)(2 * rr) * h); };
            using (Pen p = new Pen(c, sw))
            using (SolidBrush b = new SolidBrush(c))
            {
                p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                switch (kind)
                {
                    case Tools:   // mauszeiger mit klick-strahlen
                        g.DrawPolygon(p, new PointF[] { P(.34, .26), P(.34, .90), P(.49, .75), P(.60, .96), P(.70, .91), P(.59, .70), P(.80, .70) });
                        g.DrawLine(p, P(.14, .30), P(.24, .34)); g.DrawLine(p, P(.22, .10), P(.28, .19)); g.DrawLine(p, P(.42, .06), P(.40, .16));
                        break;
                    case Shield:  // schild mit haken
                        using (GraphicsPath gp = new GraphicsPath())
                        {
                            gp.AddLine(P(.5, .06), P(.86, .20)); gp.AddLine(P(.86, .20), P(.86, .48));
                            gp.AddBezier(P(.86, .48), P(.86, .74), P(.70, .88), P(.5, .96));
                            gp.AddBezier(P(.5, .96), P(.30, .88), P(.14, .74), P(.14, .48));
                            gp.AddLine(P(.14, .48), P(.14, .20)); gp.CloseFigure();
                            g.DrawPath(p, gp);
                        }
                        g.DrawLines(p, new PointF[] { P(.34, .50), P(.46, .63), P(.67, .38) });
                        break;
                    case Net:     // drei verbundene knoten
                        g.DrawLine(p, P(.5, .26), P(.24, .72)); g.DrawLine(p, P(.5, .26), P(.76, .72)); g.DrawLine(p, P(.33, .78), P(.67, .78));
                        g.DrawEllipse(p, C(.5, .2, .11)); g.DrawEllipse(p, C(.2, .78, .11)); g.DrawEllipse(p, C(.8, .78, .11));
                        break;
                    case Chip:    // prozessor mit pins
                        g.DrawRectangle(p, x + .26f * w, y + .26f * h, .48f * w, .48f * h);
                        g.DrawRectangle(p, x + .40f * w, y + .40f * h, .20f * w, .20f * h);
                        for (int i = 0; i < 3; i++)
                        {
                            float t = .36f + i * .14f;
                            g.DrawLine(p, P(t, .08), P(t, .24)); g.DrawLine(p, P(t, .76), P(t, .92));
                            g.DrawLine(p, P(.08, t), P(.24, t)); g.DrawLine(p, P(.76, t), P(.92, t));
                        }
                        break;
                    case Gauge:   // tachometer mit zeiger
                        g.DrawArc(p, C(.5, .70, .46), 200, 140);
                        for (int i = 0; i < 5; i++)
                        {
                            double a = (200 + i * 35) * Math.PI / 180;
                            g.DrawLine(p, P(.5 + Math.Cos(a) * .34, .70 + Math.Sin(a) * .34), P(.5 + Math.Cos(a) * .44, .70 + Math.Sin(a) * .44));
                        }
                        g.DrawLine(p, P(.5, .70), P(.73, .38));
                        g.FillEllipse(b, C(.5, .70, .08));
                        break;
                    case Keys:    // tastatur
                        using (GraphicsPath gp = Theme.Round(new RectangleF(x + .06f * w, y + .26f * h, .88f * w, .50f * h), .08f * w)) g.DrawPath(p, gp);
                        for (int i = 0; i < 5; i++) { g.FillRectangle(b, x + (.16f + i * .155f) * w, y + .38f * h, .07f * w, .07f * h); g.FillRectangle(b, x + (.16f + i * .155f) * w, y + .51f * h, .07f * w, .07f * h); }
                        g.DrawLine(p, P(.30, .66), P(.70, .66));
                        break;
                    case File:    // dokument mit eselsohr
                        g.DrawPolygon(p, new PointF[] { P(.22, .06), P(.62, .06), P(.80, .24), P(.80, .94), P(.22, .94) });
                        g.DrawLines(p, new PointF[] { P(.62, .06), P(.62, .24), P(.80, .24) });
                        g.DrawLine(p, P(.34, .46), P(.68, .46)); g.DrawLine(p, P(.34, .62), P(.68, .62)); g.DrawLine(p, P(.34, .78), P(.56, .78));
                        break;
                    case Eye:     // durchgestrichenes auge
                        using (GraphicsPath gp = new GraphicsPath())
                        {
                            gp.AddBezier(P(.06, .5), P(.30, .14), P(.70, .14), P(.94, .5));
                            gp.AddBezier(P(.94, .5), P(.70, .86), P(.30, .86), P(.06, .5));
                            g.DrawPath(p, gp);
                        }
                        g.DrawEllipse(p, C(.5, .5, .13));
                        g.DrawLine(p, P(.16, .88), P(.84, .12));
                        break;
                    case Gear:    // zahnrad
                        for (int i = 0; i < 8; i++)
                        {
                            double a = i * Math.PI / 4;
                            using (Pen tp = new Pen(c, sw * 2.1f))
                                g.DrawLine(tp, P(.5 + Math.Cos(a) * .30, .5 + Math.Sin(a) * .30), P(.5 + Math.Cos(a) * .42, .5 + Math.Sin(a) * .42));
                        }
                        g.DrawEllipse(p, C(.5, .5, .29));
                        g.DrawEllipse(p, C(.5, .5, .11));
                        break;
                    case Key:     // schlüssel
                        g.DrawEllipse(p, C(.30, .5, .17));
                        g.DrawLine(p, P(.47, .5), P(.92, .5)); g.DrawLine(p, P(.76, .5), P(.76, .68)); g.DrawLine(p, P(.88, .5), P(.88, .63));
                        break;
                    case Open:    // "öffnet ein eigenes fenster": rahmen mit pfeil nach außen
                        g.DrawLines(p, new PointF[] { P(.46, .14), P(.14, .14), P(.14, .86), P(.86, .86), P(.86, .54) });
                        g.DrawLine(p, P(.42, .58), P(.86, .14));
                        g.DrawLines(p, new PointF[] { P(.58, .14), P(.86, .14), P(.86, .42) });
                        break;
                    case Warning: // dreieck mit ausrufezeichen
                        using (GraphicsPath gp = new GraphicsPath())
                        {
                            gp.AddLines(new PointF[] { P(.5, .08), P(.95, .90), P(.05, .90) });
                            gp.CloseFigure();
                            g.DrawPath(p, gp);
                        }
                        g.DrawLine(p, P(.5, .38), P(.5, .60));
                        g.FillEllipse(b, C(.5, .74, .055));
                        break;
                    case Box:     // werkzeugkasten (app-symbol)
                        using (GraphicsPath gp = Theme.Round(new RectangleF(x + .02f * w, y + .34f * h, .96f * w, .58f * h), .10f * w)) g.DrawPath(p, gp);
                        g.DrawLine(p, P(.02, .55), P(.98, .55));
                        g.DrawLines(p, new PointF[] { P(.32, .34), P(.32, .12), P(.68, .12), P(.68, .34) });
                        g.FillRectangle(b, x + .42f * w, y + .48f * h, .16f * w, .16f * h);
                        break;
                    case Lock:    // vorhängeschloss
                        using (GraphicsPath gp = Theme.Round(new RectangleF(x + .16f * w, y + .44f * h, .68f * w, .50f * h), .08f * w)) g.DrawPath(p, gp);
                        g.DrawArc(p, C(.5, .40, .22), 180, 180);
                        g.DrawLine(p, P(.28, .40), P(.28, .44)); g.DrawLine(p, P(.72, .40), P(.72, .44));
                        g.DrawLine(p, P(.5, .62), P(.5, .76));
                        break;
                    case Check:   // häkchen
                        g.DrawLines(p, new PointF[] { P(.12, .52), P(.40, .80), P(.90, .22) });
                        break;
                }
            }
            g.SmoothingMode = sm;
        }
    }

    // =====================================================================
    //  Sprache (0 = Deutsch, 1 = English)
    // =====================================================================
    static class I18n
    {
        public static int Lang;
        static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>();
        static void A(string k, string de, string en) { S[k] = new string[] { de, en }; }

        public static string L(string k)
        {
            string[] v;
            return S.TryGetValue(k, out v) ? v[Lang] : k;
        }

        static I18n()
        {
            // ---- Allgemein ----
            A("nav_tools", "Externe Tools", "External tools");
            A("nav_sec", "Sicherheit", "Security");
            A("nav_net", "Netzwerk", "Network");
            A("nav_sys", "System", "System");
            A("nav_opt", "Optimierung", "Optimize");
            A("nav_kbd", "Maus & Tastatur", "Mouse & keyboard");
            A("nav_set", "Einstellungen", "Settings");
            A("pg_kbd_h", "Maus- & Tastatursperre", "Mouse & keyboard lock");
            A("pg_kbd_hint", "Sperrt Maus oder Tastatur zum Reinigen. Entsperren per Taste, Zeitablauf oder Strg+Alt+Entf.", "Locks mouse or keyboard for cleaning. Unlock with a key, the timer or Ctrl+Alt+Del.");
            A("kbd_title", "Tastatursperre", "Keyboard lock");
            A("kbd_desc", "Sperrt vorübergehend alle Tasten, damit du die Tastatur abwischen kannst, ohne versehentlich etwas einzugeben. Die Maus bleibt nutzbar.", "Temporarily blocks all keys so you can wipe the keyboard without typing anything by accident. The mouse stays usable.");
            A("kbd_seconds", "Automatisch entsperren nach (Sekunden)", "Unlock automatically after (seconds)");
            A("kbd_lock", "Tastatur sperren", "Lock keyboard");
            A("kbd_unlock", "Tastatur entsperren", "Unlock keyboard");
            A("kbd_locked", "Gesperrt", "Locked");
            A("kbd_ready", "Bereit", "Ready");
            A("kbd_remain", "Wird in {0} s entsperrt", "Unlocks in {0} s");
            A("kbd_safe", "Zum Entsperren den Knopf anklicken (Maus) oder Strg+Alt+Entf drücken.", "To unlock, click the button (mouse) or press Ctrl+Alt+Del.");
            A("kbd_info_t", "So funktioniert die Sperre", "How the lock works");
            A("kbd_info", "•  Die Tastatursperre blockiert alle Tasten, die Maussperre alle Mausbewegungen und Klicks.\n•  Entsperren: Knopf anklicken (Tastatursperre), Strg+Umschalt+M (Maussperre) oder Strg+Alt+Entf.\n•  Nach Ablauf der eingestellten Zeit wird automatisch entsperrt.\n•  Beim Schließen der ToolBox wird jede Sperre sofort aufgehoben.\n\nStrg+Alt+Entf kann Windows nie blockieren – das ist immer dein Notausgang.", "•  The keyboard lock blocks all keys, the mouse lock all mouse movement and clicks.\n•  Unlock: click the button (keyboard lock), Ctrl+Shift+M (mouse lock) or Ctrl+Alt+Del.\n•  When the set time is up, it unlocks automatically.\n•  Closing ToolBox lifts every lock immediately.\n\nWindows can never block Ctrl+Alt+Del – that is always your way out.");
            A("log_kbd_on", "Tastatur gesperrt – wird nach {0} s automatisch entsperrt", "Keyboard locked – unlocks automatically after {0} s");
            A("log_kbd_off", "Tastatur entsperrt", "Keyboard unlocked");
            A("log_kbd_auto", "Tastatur automatisch entsperrt", "Keyboard unlocked automatically");
            A("log_kbd_fail", "Tastatursperre fehlgeschlagen", "Keyboard lock failed");
            A("nav_files", "Dateien", "Files");
            A("nav_priv", "Privatsphäre", "Privacy");
            A("pg_files_h", "Dateien", "Files");
            A("pg_files_hint", "Prüfsummen berechnen, doppelte Dateien finden und Dateien sicher löschen.", "Calculate checksums, find duplicate files and delete files securely.");
            A("pg_priv_h", "Privatsphäre", "Privacy");
            A("pg_priv_hint", "Weniger Datensammlung: Telemetrie, Nutzungsspuren und Werbe-ID.", "Less data collection: telemetry, usage traces and advertising ID.");
            A("t_wlanpw", "WLAN-Passwörter", "Wi-Fi passwords");
            A("d_wlanpw", "Zeigt die Passwörter der WLAN-Netzwerke, die auf diesem PC gespeichert sind.", "Shows the passwords of the Wi-Fi networks saved on this PC.");
            A("t_dnscf", "Cloudflare-DNS einstellen", "Use Cloudflare DNS");
            A("d_dnscf", "Stellt den DNS-Server – das „Telefonbuch“ für Webadressen – auf Cloudflare (1.1.1.1) um. Oft schneller und datenschutzfreundlicher.", "Switches the DNS server – the 'phone book' for web addresses – to Cloudflare (1.1.1.1). Often faster and more private.");
            A("t_speedtest", "Speedtest", "Speed test");
            A("d_speedtest", "Öffnet eine Webseite, die deine Internet-Geschwindigkeit misst.", "Opens a website that measures your internet speed.");
            A("t_devices", "Geräte im Netzwerk", "Network devices");
            A("d_devices", "Zeigt alle Geräte, die gerade mit deinem Netzwerk verbunden sind – mit Name, IP- und MAC-Adresse.", "Shows every device currently connected to your network – with name, IP and MAC address.");
            A("dev_none", "Kein aktives Netzwerk gefunden. Bist du per WLAN oder Kabel verbunden?", "No active network found. Are you connected via Wi-Fi or cable?");
            A("dev_scan", "Durchsuche {0} Adressen im Netz {1} ...", "Scanning {0} addresses in {1} ...");
            A("dev_c_ip", "IP-Adresse", "IP address");
            A("dev_c_name", "Name", "Name");
            A("dev_c_mac", "MAC-Adresse", "MAC address");
            A("dev_c_type", "Hinweis", "Note");
            A("dev_router", "Router", "Router");
            A("dev_self", "Dieser PC", "This PC");
            A("dev_private", "Private MAC (meist Handy/Tablet)", "Private MAC (usually phone/tablet)");
            A("dev_device", "Gerät", "Device");
            A("dev_found", "{0} Geräte gefunden", "{0} devices found");
            A("dev_tip", "Tipp: Geräte im Standby antworten nicht immer – starte die Suche bei Bedarf einfach noch einmal.", "Tip: devices in standby don't always answer – just run the search again if needed.");
            A("t_ports", "Offene Ports", "Open ports");
            A("d_ports", "Zeigt, welche Programme auf deinem PC auf Verbindungen aus dem Netzwerk warten.", "Shows which programs on your PC are waiting for incoming network connections.");
            A("t_events", "Letzte Fehler", "Recent errors");
            A("d_events", "Zeigt die letzten Fehlermeldungen von Windows und Programmen – hilft beim Finden von Problemen.", "Shows the latest error messages from Windows and programs – helps to find problems.");
            A("t_hosts", "Hosts-Datei", "Hosts file");
            A("d_hosts", "Zeigt eine Windows-Datei, die einzelne Webadressen umleiten kann (eher für Fortgeschrittene).", "Shows a Windows file that can redirect individual web addresses (for advanced users).");
            A("t_bigfiles", "Große Dateien", "Large files");
            A("d_bigfiles", "Sucht die größten Dateien in deinem persönlichen Ordner – praktisch, um Speicherplatz zu finden.", "Finds the largest files in your personal folder – useful to reclaim disk space.");
            A("t_winkey", "Windows-Produktschlüssel", "Windows product key");
            A("d_winkey", "Zeigt den Windows-Produktschlüssel, der im BIOS des PCs hinterlegt ist – meist bei PCs mit vorinstalliertem Windows.", "Shows the Windows product key stored in the PC's BIOS – usually on PCs that came with Windows.");
            A("t_envvars", "Umgebungsvariablen", "Environment variables");
            A("d_envvars", "Zeigt technische Windows-Einstellungen, die Programmen den Weg zu Ordnern weisen (für Fortgeschrittene).", "Shows technical Windows settings that point programs to folders (for advanced users).");
            A("t_startupmgr", "Autostart verwalten", "Manage startup apps");
            A("d_startupmgr", "Öffnet die Übersicht der Autostart-Programme, um sie ein- oder auszuschalten.", "Opens the list of startup programs to switch them on or off.");
            A("t_ramclean", "Arbeitsspeicher freigeben", "Free up memory");
            A("d_ramclean", "Gibt Arbeitsspeicher frei, den Programme gerade nicht aktiv brauchen – hilft kurzfristig, wenn der RAM knapp ist.", "Frees memory that programs aren't actively using – a short-term help when RAM is running low.");
            A("t_hash", "Prüfsumme berechnen", "Calculate checksum");
            A("d_hash", "Berechnet den digitalen Fingerabdruck einer Datei – damit prüfst du, ob ein Download echt und unverändert ist.", "Calculates a file's digital fingerprint – lets you verify a download is genuine and unchanged.");
            A("t_dupes", "Doppelte Dateien finden", "Find duplicate files");
            A("d_dupes", "Findet doppelt vorhandene Dateien in einem Ordner und zeigt, wie viel Platz frei werden könnte. Gelöscht wird nichts.", "Finds duplicate files in a folder and shows how much space could be freed. Nothing is deleted.");
            A("dup_pick", "Welchen Ordner soll ich durchsuchen? Am besten einen bestimmten Ordner wie Bilder, Downloads oder Dokumente.", "Which folder should be searched? Ideally a specific one like Pictures, Downloads or Documents.");
            A("dup_folder", "Ordner: {0}", "Folder: {0}");
            A("dup_nofolder", "Ordner nicht gefunden.", "Folder not found.");
            A("dup_drive", "Ganzes Laufwerk gewählt – das kann eine Weile dauern.", "Whole drive selected – this can take a while.");
            A("dup_collect", "{0} Dateien gefunden ...", "{0} files found ...");
            A("dup_compare", "Vergleiche {0} von {1} Dateien mit gleicher Größe ...", "Comparing {0} of {1} files with the same size ...");
            A("dup_none", "Keine doppelten Dateien gefunden.", "No duplicate files found.");
            A("dup_order", "Sortiert nach Größe – die größten stehen ganz unten.", "Sorted by size – the largest are at the bottom.");
            A("dup_group", "{0} gleiche Dateien, je {1}", "{0} identical files, {1} each");
            A("dup_found", "{0} doppelte Dateien in {1} Gruppen – {2} könnten frei werden.", "{0} duplicate files in {1} groups – {2} could be freed.");
            A("dup_cloud", "{0} Dateien liegen nur in der Cloud (z. B. OneDrive) und wurden übersprungen, damit nichts heruntergeladen wird.", "{0} files are cloud-only (e.g. OneDrive) and were skipped so nothing gets downloaded.");
            A("dup_tip", "Tipp: Behalte von jeder Gruppe eine Datei und lösche die anderen selbst im Explorer. Es wird nichts automatisch gelöscht, leere Dateien zählen nicht mit.", "Tip: keep one file of each group and delete the others yourself in Explorer. Nothing is deleted automatically, empty files are not counted.");
            A("hash_file", "Datei: {0}", "File: {0}");
            A("hash_tip", "Tipp: Vergleiche den SHA256-Wert mit dem auf der Download-Seite. Sind beide gleich, ist die Datei echt und unverändert.", "Tip: compare the SHA256 value with the one on the download page. If both match, the file is genuine and unchanged.");
            A("sh_done", "Datei überschrieben und gelöscht.", "File overwritten and deleted.");
            A("sh_fail", "Konnte nicht gelöscht werden:", "Could not be deleted:");
            A("sh_notfound", "Datei nicht gefunden.", "File not found.");
            A("wg_missing", "winget fehlt auf diesem PC. Installiere „App-Installer“ aus dem Microsoft Store und starte die Funktion dann erneut.", "winget is missing on this PC. Install \"App Installer\" from the Microsoft Store and run this again.");
            A("wpw_none", "(keine WLAN-Profile gefunden)", "(no Wi-Fi profiles found)");
            A("wpw_open", "(kein Passwort gespeichert)", "(no password saved)");
            A("dcf_set", "DNS auf 1.1.1.1 / 1.0.0.1 (Cloudflare) gesetzt – Adapter: {0}", "DNS set to 1.1.1.1 / 1.0.0.1 (Cloudflare) – adapter: {0}");
            A("dcf_undo", "Zurück auf automatisch: Netzwerkadapter > Eigenschaften > IPv4 > DNS-Serveradresse automatisch beziehen.", "Back to automatic: network adapter > Properties > IPv4 > Obtain DNS server address automatically.");
            A("dcf_none", "Kein aktiver Netzwerkadapter mit Internet gefunden.", "No active network adapter with internet found.");
            A("dcf_fail", "DNS konnte nicht geändert werden:", "DNS could not be changed:");
            A("col_msg", "Meldung", "Message");
            A("col_time", "Zeit", "Time");
            A("big_search", "Suche die größten Dateien in {0} – das kann einen Moment dauern ...", "Searching the largest files in {0} – this can take a moment ...");
            A("wk_found", "Im BIOS gespeicherter Windows-Schlüssel:", "Windows key stored in the BIOS:");
            A("wk_none", "Kein Windows-Schlüssel im BIOS gespeichert – bei einer digitalen Lizenz ist das normal.", "No Windows key stored in the BIOS – that is normal with a digital license.");
            A("ram_done", "Arbeitsspeicher von {0} Programmen freigegeben.", "Freed memory of {0} programs.");
            A("tel_done", "Telemetrie reduziert: AllowTelemetry=0 gesetzt und Dienst DiagTrack abgeschaltet.", "Telemetry reduced: AllowTelemetry=0 set and DiagTrack service disabled.");
            A("tr_done", "Temp-Dateien, Prefetch, „Zuletzt verwendet“ und Zwischenablage geleert.", "Temp files, prefetch, recent items and clipboard cleared.");
            A("adid_done", "Die Werbe-ID ist jetzt ausgeschaltet.", "The advertising ID is now turned off.");
            A("t_shred", "Datei sicher löschen", "Securely delete a file");
            A("d_shred", "Überschreibt eine Datei mit Zufallsdaten und löscht sie dann endgültig. Auf SSDs, USB-Sticks und in Cloud-Ordnern (z. B. OneDrive) ist das nicht 100 % sicher.", "Overwrites a file with random data, then deletes it for good. On SSDs, USB sticks and in cloud folders (e.g. OneDrive) this is not 100% guaranteed.");
            A("t_telemetry", "Telemetrie ausschalten", "Turn off telemetry");
            A("d_telemetry", "Verringert, wie viele Nutzungsdaten Windows automatisch an Microsoft sendet.", "Reduces how much usage data Windows automatically sends to Microsoft.");
            A("t_traces", "Nutzungsspuren löschen", "Clear usage traces");
            A("d_traces", "Entfernt Nutzungsspuren: temporäre Dateien, die Liste zuletzt geöffneter Dateien und den Inhalt der Zwischenablage.", "Removes usage traces: temporary files, the list of recently opened files and the clipboard contents.");
            A("t_adid", "Werbe-ID ausschalten", "Turn off advertising ID");
            A("d_adid", "Schaltet die Werbe-Kennung ab, mit der Windows personalisierte Werbung anzeigt.", "Turns off the advertising ID Windows uses to show personalized ads.");
            A("t_lockscreen", "Bildschirm sperren", "Lock screen");
            A("d_lockscreen", "Sperrt den PC sofort – zum Weiterarbeiten ist wieder die Anmeldung nötig.", "Locks the PC immediately – signing in is required to continue.");
            A("c_dnscf", "Der DNS-Server wird auf 1.1.1.1 / 1.0.0.1 (Cloudflare) umgestellt. Fortfahren?", "The DNS server will be set to 1.1.1.1 / 1.0.0.1 (Cloudflare). Continue?");
            A("c_ramclean", "Ungenutzter Arbeitsspeicher wird freigegeben. Das kann kurz hängen. Fortfahren?", "Unused memory will be freed. It may briefly hang. Continue?");
            A("c_telemetry", "Die Windows-Telemetrie wird reduziert und der Dienst DiagTrack deaktiviert. Fortfahren?", "Windows telemetry will be reduced and the DiagTrack service disabled. Continue?");
            A("c_traces", "Temp, Prefetch, 'zuletzt verwendet' und die Zwischenablage werden geleert. Fortfahren?", "Temp, prefetch, recent items and the clipboard will be cleared. Continue?");
            A("c_shred", "Diese Datei wird überschrieben und unwiederbringlich gelöscht:\n\n{0}\n\nWirklich fortfahren?", "This file will be overwritten and deleted beyond recovery:\n\n{0}\n\nReally continue?");
            A("ms_title", "Maussperre", "Mouse lock");
            A("ms_desc", "Sperrt vorübergehend die Maus (Klicks und Bewegung), damit du sie reinigen kannst. Die Tastatur bleibt nutzbar.", "Temporarily blocks the mouse (clicks and movement) so you can clean it. The keyboard stays usable.");
            A("ms_lock", "Maus sperren", "Lock mouse");
            A("ms_unlock", "Maus entsperren", "Unlock mouse");
            A("ms_remain", "Wird in {0} s entsperrt", "Unlocks in {0} s");
            A("ms_safe", "Entsperren mit Strg+Umschalt+M, nach Ablauf der Zeit oder mit Strg+Alt+Entf.", "Unlock with Ctrl+Shift+M, when the time is up or with Ctrl+Alt+Del.");
            A("log_ms_on", "Maus gesperrt – entsperren mit Strg+Umschalt+M (automatisch nach {0} s)", "Mouse locked – unlock with Ctrl+Shift+M (automatically after {0} s)");
            A("log_ms_off", "Maus entsperrt", "Mouse unlocked");
            A("log_ms_auto", "Maus automatisch entsperrt", "Mouse unlocked automatically");
            A("log_ms_fail", "Maussperre fehlgeschlagen", "Mouse lock failed");
            A("log_lockscreen", "Bildschirm gesperrt", "Screen locked");
            A("nav_admin", "Admin", "Admin");
            A("ad_nav_tip", "Live-Statistik für freigeschaltete Nutzer", "Live stats for enabled users");
            A("ad_manage", "Zugriff verwalten", "Manage access");
            A("ad_manage_tip", "Festlegen, wer den Admin-Bereich sehen darf", "Choose who may see the admin section");
            A("acc_title", "Admin-Zugriff", "Admin access");
            A("acc_intro", "Lege pro Nutzer fest, wer den Admin-Bereich sehen darf. Neue Nutzer haben keinen Zugriff. Wer gerade online ist, steht oben.", "Choose per user who may see the admin section. New users have no access. Users who are online are listed first.");
            A("acc_none", "Noch keine Nutzer vorhanden.", "No users yet.");
            A("acc_online", "Online", "Online");
            A("acc_offline", "Offline", "Offline");
            A("close", "Schließen", "Close");
            A("log_ad_grant", "Admin-Bereich freigegeben für {0}", "Admin section enabled for {0}");
            A("log_ad_revoke", "Admin-Bereich entzogen für {0}", "Admin section disabled for {0}");
            A("log_ad_granted", "Du wurdest für den Admin-Bereich freigeschaltet", "You were enabled for the admin section");
            A("log_ad_revoked", "Dein Admin-Zugriff wurde entzogen", "Your admin access was removed");
            A("pg_ad_h", "Admin", "Admin");
            A("pg_ad_hint", "Nur für dich sichtbar. Live-Daten aus Supabase.", "Visible only to you. Live data from Supabase.");
            A("ad_unlock_t", "Admin freischalten", "Unlock admin");
            A("ad_unlock_intro", "Admin-Passwort eingeben. Es wird auf dem Server geprüft und verschlüsselt auf diesem PC gespeichert.", "Enter the admin password. It is checked on the server and stored encrypted on this PC.");
            A("ad_pw", "Admin-Passwort", "Admin password");
            A("ad_unlock_ok", "Freischalten", "Unlock");
            A("ad_e_wrong", "Passwort falsch.", "Wrong password.");
            A("ad_e_net", "Keine Verbindung zum Server.", "No connection to the server.");
            A("ad_lock", "Sperren", "Lock");
            A("ad_refresh", "Aktualisieren", "Refresh");
            A("ad_loading", "Wird geladen ...", "Loading ...");
            A("ad_k_online", "Online", "Online");
            A("ad_k_inst", "Installationen", "Installs");
            A("ad_k_active", "Aktiv heute", "Active today");
            A("ad_k_dl", "Downloads", "Downloads");
            A("ad_s_online", "Angemeldet: {0}", "Signed in: {0}");
            A("ad_s_online0", "Nutzer mit Lebenszeichen", "Users with a heartbeat");
            A("ad_s_inst", "+{0} heute, {1} Starts", "+{0} today, {1} launches");
            A("ad_s_active", "7 Tage: {0}, 30 Tage: {1}", "7 days: {0}, 30 days: {1}");
            A("ad_s_dl", "Tool-Aufrufe (30 Tage): {0}", "Tool uses (30 days): {0}");
            A("ad_sess", "Sitzungen der letzten 7 Tage", "Sessions in the last 7 days");
            A("ad_no_sess", "Noch keine Sitzungen.", "No sessions yet.");
            A("ad_no_sess_fn", "Sitzungsfunktion fehlt (supabase-update-v4.3.sql).", "Session function missing (supabase-update-v4.3.sql).");
            A("ad_tools", "Top-Tools (30 Tage)", "Top tools (30 days)");
            A("ad_no_tools", "Noch keine Daten.", "No data yet.");
            A("ad_today", "Heute", "Today");
            A("ad_yesterday", "Gestern", "Yesterday");
            A("log_ad_on", "Admin-Bereich freigeschaltet", "Admin section unlocked");
            A("log_ad_off", "Admin-Bereich gesperrt", "Admin section locked");
            A("log_ad_wrong", "Admin-Passwort ungültig – Bereich gesperrt", "Admin password invalid – section locked");

            // ---- Externe Tools ----
            A("pg_tools_h", "Externe Tools", "External tools");
            A("pg_tools_hint", "Auto-Clicker und Mausbeweger. Beide laufen auch im Hintergrund weiter – Start und Stopp per F7 und F8.", "Auto clicker and mouse mover. Both keep running in the background – start and stop with F7 and F8.");
            A("mv_title", "Mausbeweger", "Mouse mover");
            A("mv_desc", "Bewegt den Mauszeiger automatisch im eingestellten Takt – so geht der PC nicht in den Ruhemodus und du wirst nicht als abwesend angezeigt.", "Automatically moves the mouse cursor at the set interval – keeps the PC awake and stops you from appearing away.");
            A("mv_interval", "Intervall in Sekunden", "Interval in seconds");
            A("mv_mode", "Modus", "Mode");
            A("mv_mode0", "Zufällige Position auf dem Bildschirm", "Random position on the screen");
            A("mv_mode1", "Kleine Bewegung (± 50 Pixel)", "Small movement (± 50 pixels)");
            A("mv_moves", "{0} Bewegungen", "{0} moves");
            A("mv_lastpos", "Letzte Position: {0}", "Last position: {0}");
            A("start", "Starten", "Start");
            A("stop", "Stoppen", "Stop");
            A("active", "Aktiv", "Active");
            A("inactive", "Aus", "Off");
            A("ck_title", "Auto-Clicker", "Auto clicker");
            A("ck_desc", "Klickt automatisch in einem einstellbaren Takt – Taste, Tempo, Anzahl und Zielpunkt frei wählbar. Start und Stopp auch per Taste F7.", "Automatically clicks at an adjustable rate – button, speed, count and target point are freely selectable. Start and stop also with the F7 key.");
            A("ck_interval", "Klick-Intervall", "Click interval");
            A("ck_u_h", "Std.", "hrs");
            A("ck_u_m", "Min.", "min");
            A("ck_u_s", "Sek.", "sec");
            A("ck_u_ms", "ms", "ms");
            A("ck_button", "Maustaste", "Mouse button");
            A("ck_left", "Links", "Left");
            A("ck_right", "Rechts", "Right");
            A("ck_middle", "Mitte", "Middle");
            A("ck_type", "Klick-Art", "Click type");
            A("ck_single", "Einfach", "Single");
            A("ck_double", "Doppelt", "Double");
            A("ck_rep", "Wiederholen", "Repeat");
            A("ck_rep_n", "mal", "times");
            A("ck_rep_until", "Bis zum Stoppen", "Until stopped");
            A("ck_pos", "Position", "Position");
            A("ck_pos_cur", "Aktuelle Mausposition", "Current cursor position");
            A("ck_pos_fix", "Fester Punkt", "Fixed point");
            A("ck_pick", "Punkt wählen", "Pick point");
            A("ck_pick_hint", "Klicke auf den Zielpunkt. Mit Esc brichst du ab.", "Click the target point. Press Esc to cancel.");
            A("ck_clicks", "{0} Klicks", "{0} clicks");
            A("ck_rate", "ca. {0} Klicks pro Sekunde", "about {0} clicks per second");

            // ---- Log ----
            A("log_init", "ToolBox {0} gestartet", "ToolBox {0} started");
            A("log_st_on", "Anonyme Statistik eingeschaltet", "Anonymous statistics turned on");
            A("log_st_off", "Anonyme Statistik ausgeschaltet", "Anonymous statistics turned off");
            A("intro_title", "Start-Animation", "Start animation");
            A("intro_desc", "Zeigt beim Öffnen kurz ein Konsolenfenster mit dem ToolBox-Schriftzug. Eine beliebige Taste geht weiter.", "Briefly shows a console window with the ToolBox logo on startup. Press any key to continue.");
            A("log_intro_on", "Start-Animation eingeschaltet", "Start animation turned on");
            A("log_intro_off", "Start-Animation ausgeschaltet", "Start animation turned off");
            A("fx_title", "Animationen", "Animations");
            A("term_title", "Verlauf", "Activity");
            A("fx_desc", "Weiche Übergänge in der Seitenleiste und bei den Auslastungsbalken.", "Smooth transitions in the sidebar and the usage bars.");
            A("log_fx_on", "Animationen eingeschaltet", "Animations turned on");
            A("log_fx_off", "Animationen ausgeschaltet", "Animations turned off");
            A("st_title", "Statistik", "Statistics");
            A("up_title", "Updates", "Updates");
            A("up_idle", "Noch nicht geprüft", "Not checked yet");
            A("up_checking", "Suche nach Updates ...", "Checking for updates ...");
            A("up_ok", "Du hast die neueste Version.", "You're up to date.");
            A("up_new", "Version {0} ist verfügbar.", "Version {0} is available.");
            A("up_err", "GitHub ist nicht erreichbar.", "GitHub can't be reached.");
            A("up_dl", "Wird heruntergeladen: {0} %", "Downloading: {0}%");
            A("up_btn_check", "Nach Updates suchen", "Check for updates");
            A("up_btn_install", "Jetzt installieren", "Install now");
            A("up_btn_open", "Zur Download-Seite", "Go to download page");
            A("up_notice", "Update auf {0} verfügbar", "Update to {0} available");
            A("up_ask_title", "Update verfügbar", "Update available");
            A("up_ask", "ToolBox {0} ist verfügbar (du hast {1}).\n\nJetzt herunterladen und installieren?\nDie ToolBox startet danach automatisch neu.", "ToolBox {0} is available (you have {1}).\n\nDownload and install now?\nToolBox will restart automatically afterwards.");
            A("log_up_new", "Update verfügbar: Version {0} (unter Einstellungen > Updates)", "Update available: version {0} (see Settings > Updates)");
            A("log_up_ok", "ToolBox ist aktuell (Version {0})", "ToolBox is up to date (version {0})");
            A("log_up_err", "Update-Prüfung fehlgeschlagen (keine Verbindung)", "Update check failed (no connection)");
            A("log_up_dl", "Lade Version {0} herunter ...", "Downloading version {0} ...");
            A("log_up_fail", "Update fehlgeschlagen: {0}", "Update failed: {0}");
            A("log_up_restart", "Update geladen – ToolBox startet neu ...", "Update downloaded – ToolBox is restarting ...");
            A("st_on_desc", "Anonyme Nutzungsdaten werden gesendet (Online-Zähler).", "Anonymous usage data is sent (online counter).");
            A("st_off_desc", "Es werden keine Nutzungsdaten gesendet.", "No usage data is sent.");
            A("st_nocfg", "Kein Statistik-Server eingerichtet – es wird nichts gesendet.", "No statistics server set up – nothing is sent.");
            A("consent_title", "Anonyme Statistik", "Anonymous statistics");
            A("consent_text", "Darf die ToolBox anonyme Nutzungsstatistiken senden?\n\nGesendet werden nur:\n•  eine zufällige Installations-ID\n•  dein frei gewählter Benutzername\n•  Programm- und Windows-Version\n•  Sprache und Akzentfarbe\n•  welche Tools benutzt werden\n•  Anmelde- und Abmeldezeiten (Sitzungen)\n\nKeine E-Mail, kein Passwort, keine Dateien.\nDu kannst das jederzeit unter Einstellungen ändern.",
                                  "May ToolBox send anonymous usage statistics?\n\nOnly this is sent:\n•  a random installation ID\n•  your freely chosen username\n•  program and Windows version\n•  language and accent color\n•  which tools are used\n•  sign-in and sign-out times (sessions)\n\nNo email, no password, no files.\nYou can change this anytime in Settings.");
            A("log_admin_no", "Ohne Adminrechte gestartet – SFC, DISM und das Löschen temporärer Dateien sind eingeschränkt", "Started without administrator rights – SFC, DISM and deleting temporary files are limited");
            A("log_hk_fail", "{0} ist schon von einem anderen Programm belegt", "{0} is already used by another program");
            A("log_login", "Angemeldet als {0}", "Signed in as {0}");
            A("log_register", "Neues Konto erstellt: {0}", "New account created: {0}");
            A("log_mv_start", "Mausbeweger gestartet (alle {0} s)", "Mouse mover started (every {0} s)");
            A("log_mv_stop", "Mausbeweger gestoppt ({0} Bewegungen)", "Mouse mover stopped ({0} moves)");
            A("log_ck_start", "Auto-Clicker gestartet (alle {0} ms, {1}, {2})", "Auto clicker started (every {0} ms, {1}, {2})");
            A("log_ck_stop", "Auto-Clicker gestoppt ({0} Klicks)", "Auto clicker stopped ({0} clicks)");
            A("log_started", "Gestartet: {0}", "Started: {0}");
            A("log_opened", "Geöffnet: {0}", "Opened: {0}");
            A("log_error", "Fehler bei {0}: {1}", "Error in {0}: {1}");
            A("log_cancel", "Abgebrochen: {0}", "Cancelled: {0}");
            A("log_lang", "Sprache: Deutsch", "Language: English");
            A("log_theme", "Farbe: {0}", "Color: {0}");

            // ---- Sicherheit ----
            A("pg_sec_h", "Sicherheit", "Security");
            A("pg_sec_hint", "Virenschutz, Updates und Systemreparatur. Jede Aktion öffnet ein eigenes Fenster.", "Antivirus, updates and system repair. Each action opens its own window.");
            A("t_winget", "Programme aktualisieren", "Update programs");
            A("d_winget", "Sucht für alle installierten Programme neuere Versionen und aktualisiert sie automatisch.", "Checks all installed programs for newer versions and updates them automatically.");
            A("t_quick", "Virenscan (schnell)", "Virus scan (quick)");
            A("d_quick", "Durchsucht die wichtigsten Bereiche des PCs schnell nach Viren und Schadsoftware.", "Quickly scans the most important areas of the PC for viruses and malware.");
            A("t_full", "Virenscan (vollständig)", "Virus scan (full)");
            A("d_full", "Durchsucht wirklich alle Dateien gründlich nach Viren – sehr sorgfältig, dauert aber länger.", "Thoroughly scans every file for viruses – very careful, but takes longer.");
            A("t_defender", "Defender-Status", "Defender status");
            A("d_defender", "Zeigt, ob der Windows-Virenschutz aktiv ist und ob zuletzt Bedrohungen gefunden wurden.", "Shows whether Windows virus protection is active and if any threats were found recently.");
            A("t_sfc", "Systemdateien prüfen", "Check system files");
            A("d_sfc", "Prüft wichtige Windows-Dateien auf Beschädigungen und repariert sie automatisch – hilft bei Fehlern.", "Checks important Windows files for damage and repairs them automatically – helps with errors.");
            A("t_dism", "Windows-Abbild reparieren", "Repair Windows image");
            A("d_dism", "Repariert die Windows-Grunddateien, falls die normale Reparatur (sfc) nicht ausreicht.", "Repairs the core Windows files if the normal repair (sfc) is not enough.");
            A("t_firewall", "Firewall-Status", "Firewall status");
            A("d_firewall", "Zeigt, ob die Windows-Firewall – der Schutz vor Angriffen aus dem Netzwerk – überall aktiv ist.", "Shows whether the Windows firewall – protection against network attacks – is active everywhere.");
            A("t_temp", "Temporäre Dateien löschen", "Delete temporary files");
            A("d_temp", "Entfernt überflüssige temporäre Dateien von Windows und Programmen und schafft so Speicherplatz.", "Removes unnecessary temporary files from Windows and programs to free up disk space.");
            A("all_btn", "Komplett-Check starten", "Run full check");
            A("all_desc", "Führt nacheinander aus: Programme aktualisieren, Virenscan (schnell), Windows-Abbild reparieren, Systemdateien prüfen und temporäre Dateien löschen.", "Runs one after another: update programs, quick virus scan, repair Windows image, check system files and delete temporary files.");
            A("all_title", "Komplett-Check", "Full check");

            // ---- Netzwerk ----
            A("pg_net_h", "Netzwerk", "Network");
            A("pg_net_hint", "Verbindung prüfen, Adressen anzeigen und Netzwerkprobleme beheben.", "Check the connection, show addresses and fix network problems.");
            A("t_ipconfig", "IP-Konfiguration", "IP configuration");
            A("d_ipconfig", "Zeigt die Netzwerk-Adressen deines PCs, zum Beispiel IP-Adresse und Router.", "Shows your PC's network addresses, such as IP address and router.");
            A("t_pubip", "Öffentliche IP-Adresse", "Public IP address");
            A("d_pubip", "Zeigt die Adresse, unter der dein PC im Internet nach außen sichtbar ist.", "Shows the address your PC is visible under on the internet.");
            A("t_ping", "Ping-Test", "Ping test");
            A("d_ping", "Prüft, ob die Internetverbindung funktioniert und wie schnell sie antwortet.", "Checks whether the internet connection works and how fast it responds.");
            A("t_tracert", "Traceroute", "Traceroute");
            A("d_tracert", "Zeigt den Weg deiner Daten ins Internet mit allen Zwischenstationen.", "Shows the path your data takes to the internet, with every hop along the way.");
            A("t_conn", "Aktive Verbindungen", "Active connections");
            A("d_conn", "Zeigt, welche Programme gerade aktiv mit dem Internet verbunden sind.", "Shows which programs are currently connected to the internet.");
            A("t_wlan", "WLAN-Profile", "Wi-Fi profiles");
            A("d_wlan", "Zeigt deine gespeicherten WLAN-Netzwerke und Infos zur aktuellen Verbindung.", "Shows your saved Wi-Fi networks and details about the current connection.");
            A("t_dns", "DNS-Cache leeren", "Flush DNS cache");
            A("d_dns", "Leert den Zwischenspeicher für Webadressen – hilft, wenn Webseiten nicht richtig laden.", "Clears the web address cache – helps when websites do not load correctly.");
            A("t_netreset", "Netzwerk zurücksetzen", "Reset network");
            A("d_netreset", "Setzt alle Netzwerk-Einstellungen auf Standard zurück – der letzte Ausweg bei Internetproblemen.", "Resets all network settings to default – a last resort for stubborn internet problems.");

            // ---- System ----
            A("pg_sys_h", "System", "System");
            A("pg_sys_hint", "Live-Auslastung, Systeminfos und die wichtigsten Windows-Werkzeuge.", "Live usage, system info and the key Windows tools.");
            A("monitor", "Auslastung", "Usage");
            A("threads", " Threads", " threads");
            A("t_sysinfo", "Systeminformationen", "System information");
            A("d_sysinfo", "Zeigt eine Übersicht über deinen PC: Hardware, Windows-Version und Installationsdatum.", "Shows an overview of your PC: hardware, Windows version and install date.");
            A("t_programs", "Installierte Programme", "Installed programs");
            A("d_programs", "Zeigt eine Liste aller auf dem PC installierten Programme.", "Shows a list of all programs installed on the PC.");
            A("t_autostart", "Autostart-Programme", "Startup programs");
            A("d_autostart", "Zeigt, welche Programme mit Windows automatisch starten (nur Anzeige – ändern unter Optimierung).", "Shows which programs start automatically with Windows (view only – change them under Optimize).");
            A("t_battery", "Akkubericht", "Battery report");
            A("d_battery", "Erstellt bei Laptops einen Bericht über den Zustand des Akkus.", "Creates a report about the battery's health (for laptops).");
            A("t_cleanmgr", "Datenträgerbereinigung", "Disk cleanup");
            A("d_cleanmgr", "Öffnet das Windows-Werkzeug, mit dem du unnötige Dateien entfernst und Speicher freigibst.", "Opens the Windows tool to remove unnecessary files and free up space.");
            A("t_recycle", "Papierkorb leeren", "Empty recycle bin");
            A("d_recycle", "Leert den Papierkorb und löscht die enthaltenen Dateien endgültig.", "Empties the recycle bin and deletes its files permanently.");
            A("t_taskmgr", "Task-Manager", "Task Manager");
            A("d_taskmgr", "Öffnet den Task-Manager: zeigt laufende Programme und wie stark der PC ausgelastet ist.", "Opens Task Manager: shows running programs and how busy the PC is.");
            A("t_devmgr", "Geräte-Manager", "Device Manager");
            A("d_devmgr", "Öffnet den Geräte-Manager, um angeschlossene Hardware und Treiber zu verwalten.", "Opens Device Manager to manage connected hardware and drivers.");
            A("t_services", "Dienste", "Services");
            A("d_services", "Öffnet die Windows-Dienste – Hintergrundprogramme, die man starten oder stoppen kann.", "Opens Windows Services – background programs you can start or stop.");

            // ---- Optimierung ----
            A("pg_opt_h", "Optimierung", "Optimization");
            A("pg_opt_hint", "Windows aufräumen und beschleunigen. Erstelle vorher einen Wiederherstellungspunkt.", "Clean up and speed up Windows. Create a restore point first.");
            A("t_winutil", "Chris Titus WinUtil", "Chris Titus WinUtil");
            A("d_winutil", "Startet ein bekanntes Zusatz-Werkzeug (Chris Titus), um Windows aufzuräumen, unnötige Apps zu entfernen und Einstellungen zu verbessern.", "Launches a well-known extra tool (Chris Titus) to clean up Windows, remove unneeded apps and improve settings.");
            A("t_restore", "Wiederherstellungspunkt erstellen", "Create restore point");
            A("d_restore", "Legt einen Sicherungspunkt an, zu dem du Windows später zurücksetzen kannst, falls etwas schiefgeht.", "Creates a restore point you can roll Windows back to later if something goes wrong.");
            A("t_rstrui", "Systemwiederherstellung", "System restore");
            A("d_rstrui", "Öffnet die Windows-Funktion, mit der du den PC auf einen früheren, funktionierenden Zustand zurücksetzt.", "Opens the Windows feature to restore the PC to an earlier, working state.");
            A("t_ultimate", "Ultimative Leistung", "Ultimate performance");
            A("d_ultimate", "Aktiviert einen versteckten Energieplan für maximale Leistung (verbraucht etwas mehr Strom).", "Enables a hidden power plan for maximum performance (uses a bit more energy).");
            A("t_powercfg", "Energieoptionen", "Power options");
            A("d_powercfg", "Öffnet die Energieoptionen, um zwischen Stromsparen und Leistung zu wechseln.", "Opens the power options to switch between saving energy and performance.");
            A("t_optimize", "Laufwerk optimieren", "Optimize drive");
            A("d_optimize", "Optimiert das Windows-Laufwerk C: (Festplatte oder SSD), damit es zuverlässig schnell bleibt.", "Optimizes the Windows drive C: (hard drive or SSD) so it stays reliably fast.");
            A("t_wucache", "Update-Cache leeren", "Clear update cache");
            A("d_wucache", "Löscht bereits heruntergeladene Update-Dateien – hilft, wenn Windows-Updates hängen bleiben.", "Deletes already downloaded update files – helps when Windows updates get stuck.");
            A("t_visualfx", "Visuelle Effekte", "Visual effects");
            A("d_visualfx", "Öffnet die Leistungsoptionen von Windows. Dort schaltest du Animationen und optische Effekte ab – ältere PCs laufen dann flüssiger.", "Opens the Windows performance options. Turn off animations and visual effects there – older PCs then run smoother.");
            A("opt_info_t", "Hinweis zu WinUtil", "About WinUtil");
            A("opt_info", "Open-Source-Tool von Chris Titus Tech (github.com/ChrisTitusTech/winutil). Es wird bei jedem Start frisch geladen und mit Adminrechten ausgeführt – erstelle vorher einen Wiederherstellungspunkt.",
                          "Open-source tool by Chris Titus Tech (github.com/ChrisTitusTech/winutil). It is downloaded fresh on every start and runs with admin rights – create a restore point first.");
            A("c_winutil", "Chris Titus WinUtil wird jetzt aus dem Internet geladen (christitus.com/win) und mit Administratorrechten ausgeführt.\n\nEs ist ein Open-Source-Tool eines Drittanbieters. Es kann Programme installieren oder entfernen und viele Windows-Einstellungen ändern.\n\nTipp: Erstelle vorher einen Wiederherstellungspunkt (Optimierung > Wiederherstellungspunkt erstellen).\n\nFortfahren?",
                             "Chris Titus WinUtil will now be downloaded (christitus.com/win) and run with administrator rights.\n\nIt is a third-party open-source tool. It can install or remove programs and change many Windows settings.\n\nTip: create a restore point first (Optimize > Create restore point).\n\nContinue?");
            A("c_wucache", "Die Windows-Update-Dienste werden kurz gestoppt und alle heruntergeladenen Update-Dateien gelöscht.\nWindows lädt benötigte Updates danach neu herunter.\n\nFortfahren?",
                           "The Windows Update services will be stopped briefly and all downloaded update files deleted.\nWindows will download required updates again afterwards.\n\nContinue?");
            A("ps_rp_ok", "Wiederherstellungspunkt erstellt.", "Restore point created.");
            A("ps_rp_fail", "Wiederherstellungspunkt fehlgeschlagen", "Restore point failed");
            A("ps_rp_list", "Letzte Wiederherstellungspunkte", "Latest restore points");
            A("ps_ult_ok", "Energieplan 'Ultimative Leistung' ist jetzt aktiv.", "Power plan 'Ultimate Performance' is now active.");
            A("ps_ult_fail", "Energieplan konnte nicht aktiviert werden.", "Power plan could not be activated.");
            A("ps_freed", "Freigegeben", "Freed");
            A("ps_winutil_load", "Lade WinUtil von christitus.com/win ... (das Fenster öffnet sich gleich)", "Loading WinUtil from christitus.com/win ... (the window opens shortly)");

            // ---- Bestätigungen ----
            A("c_temp", "Alle Dateien in\n{0}\nund\n{1}\nwerden endgültig gelöscht (nicht im Papierkorb).\n\nFortfahren?", "All files in\n{0}\nand\n{1}\nwill be permanently deleted (not moved to the recycle bin).\n\nContinue?");
            A("c_net", "Winsock und TCP/IP werden zurückgesetzt.\nDie Internetverbindung wird kurz getrennt,\ndanach ist ein Neustart nötig.\n\nFortfahren?", "Winsock and TCP/IP will be reset.\nThe internet connection will drop briefly,\na restart is required afterwards.\n\nContinue?");
            A("c_recycle", "Alle Dateien im Papierkorb werden endgültig gelöscht.\n\nFortfahren?", "All files in the recycle bin will be permanently deleted.\n\nContinue?");

            // ---- Einstellungen ----
            A("pg_set_h", "Einstellungen", "Settings");
            A("pg_set_hint", "Konto, Sprache, Darstellung und Updates.", "Account, language, appearance and updates.");
            A("acc", "Konto", "Account");
            A("name_none", "Kein Name festgelegt", "No name set");
            A("name_edit", "Ändern", "Edit");
            A("chname", "Benutzernamen ändern", "Change username");
            A("chname_intro", "Dein Anzeigename (2–24 Zeichen). Bei eingeschalteter Statistik sieht ihn auch der Ersteller.", "Your display name (2–24 characters). With statistics on, the creator can see it too.");
            A("chname_ok", "Speichern", "Save");
            A("log_name", "Benutzername geändert", "Username changed");
            A("acc_created", "Erstellt am", "Created on");
            A("logout", "Abmelden", "Sign out");
            A("lang", "Sprache", "Language");
            A("lang_desc", "Gilt für die ganze Oberfläche und die PowerShell-Fenster.", "Applies to the whole interface and the PowerShell windows.");
            A("design", "Darstellung", "Appearance");
            A("th0", "Regenbogen", "Rainbow");
            A("th1", "Rosé", "Rosé");
            A("th2", "Eis", "Ice");
            A("th3", "Aurora", "Aurora");
            A("th4", "Gold", "Gold");
            A("th5", "Lavendel", "Lavender");
            A("th6", "NX Violett", "NX Violet");

            // ---- Login / Registrierung ----
            A("login_title", "Anmelden", "Sign in");
            A("reg_title", "Konto erstellen", "Create account");
            A("login_sub", "Melde dich an, um die ToolBox zu nutzen.", "Sign in to use the ToolBox.");
            A("reg_sub", "Lege ein Konto mit E-Mail, Benutzername und Passwort an.", "Create an account with email, username and password.");
            A("f_email", "E-Mail", "Email");
            A("f_pw", "Passwort", "Password");
            A("f_name", "Benutzername", "Username");
            A("f_pw2", "Passwort wiederholen", "Repeat password");
            A("btn_login", "Anmelden", "Sign in");
            A("btn_reg", "Konto erstellen", "Create account");
            A("to_reg", "Noch kein Konto? Jetzt registrieren", "No account yet? Register now");
            A("to_login", "Schon ein Konto? Zur Anmeldung", "Already have an account? Sign in");
            A("local_note", "Dein Konto wird nur auf diesem PC gespeichert, das Passwort nur als sicherer Hash.", "Your account is stored only on this PC, the password only as a secure hash.");
            A("e_email", "Bitte eine gültige E-Mail-Adresse eingeben.", "Please enter a valid email address.");
            A("e_name", "Der Benutzername muss 2 bis 24 Zeichen lang sein.", "Username must be 2 to 24 characters long.");
            A("e_pw_len", "Das Passwort muss mindestens 8 Zeichen lang sein.", "Password must be at least 8 characters long.");
            A("e_pw_match", "Die Passwörter stimmen nicht überein.", "Passwords do not match.");
            A("e_exists", "Für diese E-Mail gibt es bereits ein Konto.", "An account with this email already exists.");
            A("e_login", "E-Mail oder Passwort ist falsch.", "Wrong email or password.");
            A("e_save", "Konto konnte nicht gespeichert werden: ", "Account could not be saved: ");

            // ---- Anmeldung merken / Passwort zurücksetzen ----
            A("remember", "Anmeldung merken", "Remember me");
            A("forgot_link", "Passwort vergessen?", "Forgot password?");
            A("forgot_title", "Passwort zurücksetzen", "Reset password");
            A("forgot_sub", "Neues Passwort mit deinem Wiederherstellungscode setzen.", "Set a new password with your recovery code.");
            A("f_code", "Wiederherstellungscode", "Recovery code");
            A("f_newpw", "Neues Passwort", "New password");
            A("f_oldpw", "Aktuelles Passwort", "Current password");
            A("btn_reset", "Passwort zurücksetzen", "Reset password");
            A("back_login", "Zurück zur Anmeldung", "Back to sign in");
            A("e_nocode", "Für dieses Konto gibt es keinen Wiederherstellungscode.", "This account has no recovery code.");
            A("e_code", "E-Mail oder Wiederherstellungscode ist falsch.", "Wrong email or recovery code.");
            A("e_oldpw", "Das aktuelle Passwort ist falsch.", "The current password is wrong.");
            A("rc_title", "Wiederherstellungscode", "Recovery code");
            A("rc_text", "Mit diesem Code kannst du dein Passwort zurücksetzen, falls du es vergisst. Er wird nur jetzt angezeigt – schreib ihn auf oder speichere ihn sicher.",
                         "Use this code to reset your password if you forget it. It is shown only now – write it down or store it somewhere safe.");
            A("rc_hint", "Ohne diesen Code kann ein vergessenes Passwort nicht zurückgesetzt werden. Einen neuen Code bekommst du jederzeit unter Einstellungen > Konto.",
                         "Without this code a forgotten password cannot be reset. You can create a new code anytime under Settings > Account.");
            A("rc_copy", "Kopieren", "Copy");
            A("rc_copied", "Kopiert", "Copied");
            A("rc_ok", "Ich habe ihn gesichert", "I've saved it");
            A("cancel", "Abbrechen", "Cancel");
            A("chpw", "Passwort ändern", "Change password");
            A("chpw_intro", "Gib dein aktuelles Passwort und zweimal dein neues Passwort ein.", "Enter your current password and your new password twice.");
            A("chpw_ok", "Ändern", "Change");
            A("newcode_t", "Neuer Wiederherstellungscode", "New recovery code");
            A("newcode_btn", "Neuer Code", "New code");
            A("newcode_btn0", "Code erstellen", "Create code");
            A("newcode_intro", "Erstellt einen neuen Wiederherstellungscode. Ein alter Code wird damit ungültig.", "Creates a new recovery code. Any old code stops working.");
            A("newcode_ok", "Erstellen", "Create");
            A("acc_remember", "Anmeldung merken", "Remember sign-in");
            A("acc_code", "Wiederherstellungscode", "Recovery code");
            A("on", "An", "On");
            A("off", "Aus", "Off");
            A("code_yes", "Vorhanden", "Set up");
            A("code_no", "Fehlt", "Missing");
            A("log_auto", "Automatisch angemeldet (Anmeldung gemerkt)", "Signed in automatically (remembered)");
            A("log_no_code", "Kein Wiederherstellungscode – erstelle einen unter Einstellungen > Konto", "No recovery code – create one under Settings > Account");
            A("log_pw_changed", "Passwort geändert", "Password changed");
            A("log_pw_reset", "Passwort zurückgesetzt, neuer Wiederherstellungscode erstellt", "Password reset, new recovery code created");
            A("log_code_new", "Neuer Wiederherstellungscode erstellt", "New recovery code created");

            // ---- Texte in den Terminal-Fenstern ----
            A("ps_done", "Fertig. Du kannst dieses Fenster jetzt schließen.", "Done. You can close this window now.");
            A("ps_sig", "Virendefinitionen aktualisieren", "Updating virus definitions");
            A("ps_long", "kann lange dauern", "may take a long time");
            A("ps_threats", "Erkannte Bedrohungen (Verlauf)", "Detected threats (history)");
            A("ps_no_threats", "Keine Bedrohungen gefunden.", "No threats found.");
            A("ps_cleaning", "Bereinige", "Cleaning");
            A("ps_deleted", "Gelöscht", "Deleted");
            A("ps_skipped", "Übersprungen (gerade in Benutzung)", "Skipped (in use)");
            A("ps_pubip_fail", "Öffentliche IP konnte nicht abgerufen werden (keine Internetverbindung?)", "Could not get public IP (no internet connection?)");
            A("ps_ping_dns", "prüft auch DNS", "also checks DNS");
            A("ps_process", "Prozess", "Process");
            A("ps_wlan_cur", "Aktuelle WLAN-Verbindung", "Current Wi-Fi connection");
            A("ps_reboot", "Bitte den PC neu starten, damit alle Änderungen wirksam werden.", "Please restart the PC so that all changes take effect.");
            A("ps_count", "Anzahl", "Count");
            A("ps_saved", "Gespeichert", "Saved");
            A("ps_battery_file", "akkubericht.html", "battery-report.html");
            A("ps_nobattery", "Kein Akku gefunden oder Bericht fehlgeschlagen.", "No battery found or report failed.");
            A("ps_recycled", "Papierkorb wurde geleert.", "Recycle bin has been emptied.");

            // v6.3: neue Oberfläche (Seitenleiste, hell/dunkel)
            A("design_desc", "Die schillernde Folie für Knöpfe, Markierungen und Überschriften.", "The shimmering foil for buttons, highlights and headings.");
            A("credit", "ToolBox {0} von {1}", "ToolBox {0} by {1}");
            A("no_admin", "Ohne Adminrechte", "No admin rights");
            A("online_n", "{0} online", "{0} online");
            A("mv_nopos", "Noch keine Bewegung", "No moves yet");
            A("mon_os", "Windows", "Windows");
            A("mon_cpu", "Prozessor", "Processor");
            A("mon_up", "Läuft seit", "Uptime");
            A("mon_up_d", "{0} T. {1} Std.", "{0} d {1} h");
            A("mon_up_h", "{0} Std. {1} Min.", "{0} h {1} min");
            A("ad_c_name", "Name", "Name");
            A("ad_c_start", "Anmeldung", "Signed in");
            A("ad_c_dur", "Dauer", "Duration");
            A("ad_c_ver", "Version", "Version");
            A("ad_c_tools", "Tools", "Tools");
            A("ad_live", "Aktualisiert um {0}", "Updated at {0}");
            A("log_hk_ck", "F7 startet und stoppt den Auto-Clicker", "F7 starts and stops the auto clicker");
            A("log_hk_mv", "F8 startet und stoppt den Mausbeweger", "F8 starts and stops the mouse mover");
            A("nav_key", "Strg+{0}", "Ctrl+{0}");
            A("acc_tip", "Konto und Einstellungen", "Account and settings");
            A("up_tip", "Zu den Updates", "Go to updates");
            A("name_set", "Name festlegen", "Set name");
            A("up_ver", "Installiert: Version {0}", "Installed: version {0}");
            A("fx_card", "Effekte", "Effects");
        }
    }

    // =====================================================================
    //  Lokale Konten (PBKDF2-SHA256, nur Hash + Salt werden gespeichert)
    // =====================================================================
    class Account
    {
        public string Email, Salt, Hash;
        public int Lang, Theme;
        public long Created;
        public string RememberHash = "";        // SHA-256 des "Anmeldung merken"-Tokens
        public string RecSalt = "", RecHash = ""; // Wiederherstellungscode (PBKDF2)
        public string Name = "";                 // frei gewählter Benutzername (fürs Admin-Raster)
    }

    static class Store
    {
        // Speicherort: %APPDATA%\ToolBox  (TOOLBOX_DATA_DIR überschreibt das, z. B. zum Testen)
        public static readonly string Dir =
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TOOLBOX_DATA_DIR"))
                ? Environment.GetEnvironmentVariable("TOOLBOX_DATA_DIR")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ToolBox");
        static string AccFile { get { return Path.Combine(Dir, "accounts.dat"); } }
        static string PrefFile { get { return Path.Combine(Dir, "prefs.dat"); } }
        const int ITER = 120000;

        public static List<Account> Load()
        {
            List<Account> list = new List<Account>();
            try
            {
                if (!File.Exists(AccFile)) return list;
                foreach (string line in File.ReadAllLines(AccFile, Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    if (p.Length < 6) continue;
                    Account a = new Account();
                    a.Email = p[0]; a.Salt = p[1]; a.Hash = p[2];
                    int.TryParse(p[3], out a.Lang);
                    int.TryParse(p[4], out a.Theme);
                    long.TryParse(p[5], out a.Created);
                    if (p.Length > 6) a.RememberHash = p[6];
                    if (p.Length > 8) { a.RecSalt = p[7]; a.RecHash = p[8]; }
                    if (p.Length > 9) a.Name = p[9];
                    list.Add(a);
                }
            }
            catch { }
            return list;
        }

        public static void Save(List<Account> list)
        {
            Directory.CreateDirectory(Dir);
            List<string> lines = new List<string>();
            foreach (Account a in list)
                lines.Add(a.Email + "\t" + a.Salt + "\t" + a.Hash + "\t" + a.Lang + "\t" + a.Theme + "\t" + a.Created +
                          "\t" + (a.RememberHash ?? "") + "\t" + (a.RecSalt ?? "") + "\t" + (a.RecHash ?? "") +
                          "\t" + ((a.Name ?? "").Replace("\t", " ").Replace("\n", " ")));
            File.WriteAllLines(AccFile, lines.ToArray(), Encoding.UTF8);
        }

        // -1 = noch nicht gefragt, 0 = nein, 1 = ja
        public static int StatsConsent = -1;

        // CMD-Start-Animation: 1 = an (Standard), 0 = aus
        public static int IntroEnabled = 1;

        // Oberflächen-Animationen: 1 = an (Standard), 0 = aus
        public static int FxEnabled = 1;
        // früher hell/dunkel (0 = wie Windows, 1 = hell, 2 = dunkel); seit v6.4 immer dunkel.
        // Der Wert bleibt in der Datei, damit ältere Versionen sie weiter lesen können.
        public static int Mode = 0;

        public static void SavePrefs(string lastEmail, int lang, int theme)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(PrefFile, (lastEmail ?? "") + "\t" + lang + "\t" + theme + "\t" + StatsConsent + "\t" + IntroEnabled + "\t" + FxEnabled + "\t" + Mode, Encoding.UTF8);
            }
            catch { }
        }

        public static void LoadPrefs(out string lastEmail, out int lang, out int theme)
        {
            lastEmail = ""; lang = 0; theme = 0;
            try
            {
                if (!File.Exists(PrefFile)) return;
                string[] p = File.ReadAllText(PrefFile, Encoding.UTF8).Split('\t');
                if (p.Length > 0) lastEmail = p[0];
                if (p.Length > 1) int.TryParse(p[1], out lang);
                if (p.Length > 2) int.TryParse(p[2], out theme);
                if (p.Length > 3) int.TryParse(p[3], out StatsConsent);
                if (p.Length > 4) int.TryParse(p[4], out IntroEnabled);
                if (p.Length > 5) int.TryParse(p[5], out FxEnabled);
                if (p.Length > 6) int.TryParse(p[6], out Mode);
            }
            catch { }
        }

        static byte[] Derive(string pw, byte[] salt)
        {
            using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(pw, salt, ITER, HashAlgorithmName.SHA256))
                return d.GetBytes(32);
        }

        public static Account Create(string email, string pw, int lang, int theme, string name)
        {
            byte[] salt = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(salt);
            Account a = new Account();
            a.Email = email;
            a.Name = (name ?? "").Trim();
            a.Salt = Convert.ToBase64String(salt);
            a.Hash = Convert.ToBase64String(Derive(pw, salt));
            a.Lang = lang; a.Theme = theme;
            a.Created = DateTime.Now.Ticks;
            return a;
        }

        static bool SameBytes(byte[] h1, byte[] h2)
        {
            if (h1 == null || h2 == null || h1.Length != h2.Length) return false;
            int diff = 0;
            for (int i = 0; i < h1.Length; i++) diff |= h1[i] ^ h2[i];
            return diff == 0;
        }

        static byte[] RandomBytes(int n)
        {
            byte[] b = new byte[n];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(b);
            return b;
        }

        public static bool Verify(Account a, string pw)
        {
            try { return SameBytes(Derive(pw, Convert.FromBase64String(a.Salt)), Convert.FromBase64String(a.Hash)); }
            catch { return false; }
        }

        public static void SetPassword(Account a, string pw)
        {
            byte[] salt = RandomBytes(16);
            a.Salt = Convert.ToBase64String(salt);
            a.Hash = Convert.ToBase64String(Derive(pw, salt));
        }

        // ---------- Wiederherstellungscode (z. B. K7QM-3XPA-9RTW-HD2C) ----------
        static string NormCode(string c) { return Regex.Replace((c ?? "").ToUpperInvariant(), "[^A-Z0-9]", ""); }

        public static string NewRecoveryCode(Account a)
        {
            const string al = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // ohne 0/O und 1/I
            byte[] b = RandomBytes(16);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 16; i++)
            {
                if (i > 0 && i % 4 == 0) sb.Append('-');
                sb.Append(al[b[i] % al.Length]);
            }
            string code = sb.ToString();
            byte[] salt = RandomBytes(16);
            a.RecSalt = Convert.ToBase64String(salt);
            a.RecHash = Convert.ToBase64String(Derive(NormCode(code), salt));
            return code;
        }

        public static bool VerifyRecovery(Account a, string code)
        {
            if (string.IsNullOrEmpty(a.RecHash) || string.IsNullOrEmpty(a.RecSalt)) return false;
            try { return SameBytes(Derive(NormCode(code), Convert.FromBase64String(a.RecSalt)), Convert.FromBase64String(a.RecHash)); }
            catch { return false; }
        }

        // ---------- "Anmeldung merken" (Token mit Windows-DPAPI verschlüsselt) ----------
        static string RememberFile { get { return Path.Combine(Dir, "remember.dat"); } }

        static string Sha(string s)
        {
            using (SHA256 h = SHA256.Create()) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(s)));
        }

        public static void IssueRemember(Account a)
        {
            try
            {
                string token = Convert.ToBase64String(RandomBytes(32));
                a.RememberHash = Sha(token);
                byte[] plain = Encoding.UTF8.GetBytes(a.Email + "\n" + token);
                byte[] enc = ProtectedData.Protect(plain, Encoding.UTF8.GetBytes("ToolBox.Remember"), DataProtectionScope.CurrentUser);
                Directory.CreateDirectory(Dir);
                File.WriteAllBytes(RememberFile, enc);
            }
            catch { a.RememberHash = ""; }
        }

        public static void ClearRemember(Account a)
        {
            if (a != null) a.RememberHash = "";
            try { if (File.Exists(RememberFile)) File.Delete(RememberFile); } catch { }
        }

        public static bool IsRemembered(Account a)
        {
            return a != null && !string.IsNullOrEmpty(a.RememberHash) && File.Exists(RememberFile);
        }

        public static Account TryRemembered(List<Account> list)
        {
            try
            {
                if (!File.Exists(RememberFile)) return null;
                byte[] plain = ProtectedData.Unprotect(File.ReadAllBytes(RememberFile),
                    Encoding.UTF8.GetBytes("ToolBox.Remember"), DataProtectionScope.CurrentUser);
                string[] p = Encoding.UTF8.GetString(plain).Split('\n');
                if (p.Length != 2) return null;
                foreach (Account a in list)
                    if (a.Email == p[0] && !string.IsNullOrEmpty(a.RememberHash) &&
                        SameBytes(Convert.FromBase64String(Sha(p[1])), Convert.FromBase64String(a.RememberHash)))
                        return a;
            }
            catch { }
            return null;
        }
    }

    // =====================================================================
    //  Animations-Takt: ein gemeinsamer 15-ms-Timer, der nur läuft,
    //  solange gerade etwas animiert wird (im Ruhezustand keine Last).
    // =====================================================================
    static class Fx
    {
        public static bool Enabled = true;
        static double speed = 1.0;                     // 1 = normale Geschwindigkeit
        static readonly Timer timer = new Timer();
        static readonly List<Func<bool>> jobs = new List<Func<bool>>();
        static readonly Stopwatch clock = Stopwatch.StartNew();

        static Fx() { timer.Interval = 15; timer.Tick += Tick; }

        public static double Now { get { return clock.Elapsed.TotalMilliseconds * speed; } }

        // step() liefert true, solange die Animation weiterlaufen soll
        public static void Run(Func<bool> step)
        {
            if (step == null) return;
            if (!jobs.Contains(step)) jobs.Add(step);
            if (!timer.Enabled) timer.Start();
        }

        // Animiert 0..1 über ms Millisekunden (nach delay ms), set() bekommt den Ease-Out-Wert
        public static void Tween(int ms, int delay, Action<double> set, Action done)
        {
            Tween(ms, delay, set, done, false);
        }

        public static void Tween(int ms, int delay, Action<double> set, Action done, bool linear)
        {
            if (!Enabled) { set(1); if (done != null) done(); return; }
            double start = Now + delay;
            set(0);
            Run(delegate
            {
                double t = (Now - start) / ms;
                if (t < 0) return true;
                if (t >= 1) { set(1); if (done != null) done(); return false; }
                set(linear ? t : EaseOut(t));
                return true;
            });
        }

        // bewegt v gleichmäßig Richtung target (volle Strecke in ms); true = noch unterwegs
        public static bool Approach(ref float v, float target, float ms)
        {
            if (!Enabled) { v = target; return false; }
            float step = 15f / ms;
            if (Math.Abs(target - v) <= step) { v = target; return false; }
            v += target > v ? step : -step;
            return true;
        }

        static void Tick(object sender, EventArgs e)
        {
            Func<bool>[] snap = jobs.ToArray();
            foreach (Func<bool> j in snap)
            {
                bool keep;
                try { keep = j(); } catch { keep = false; }
                if (!keep) jobs.Remove(j);
            }
            if (jobs.Count == 0) timer.Stop();
        }

        public static double EaseOut(double t) { t = Math.Max(0, Math.Min(1, t)); return 1 - Math.Pow(1 - t, 3); }
        public static double EaseInOut(double t) { t = Math.Max(0, Math.Min(1, t)); return t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2; }

        public static Color Mix(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
                                  (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }

    // =====================================================================
    //  Karte: leicht aufgehellte, abgerundete Fläche wie Glas, Überschrift in Michroma
    // =====================================================================
    class Card : Panel
    {
        public string Title;
        public bool Flat;          // ohne rundung und rand (z. b. als dialog-fläche)
        public const int TitleCapY = 17;   // oberkante der großbuchstaben in der überschrift (logische pixel)

        public Card()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            if (!Flat)
            {
                Theme.Behind(this, g);
                float rad = 14 * s;
                Theme.RoundRect(g, new RectangleF(0, 0, Width, Height), rad, BackColor, Color.FromArgb(24, 255, 255, 255));
                using (Pen p = new Pen(Color.FromArgb(36, 255, 255, 255)))   // feine helle kante oben
                    g.DrawLine(p, rad, 1, Width - rad, 1);
            }
            if (!string.IsNullOrEmpty(Title))
                TextRenderer.DrawText(g, Title, CardFont, new Rectangle((int)(16 * s), (int)(TitleCapY * s) - Theme.CapOffset(CardFont), Width - (int)(32 * s), (int)(26 * s)),
                    Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // eingabefelder: dunkle mulde mit rand, der in der farbe der folie leuchtet, solange das feld aktiv ist
            foreach (Control c in Controls)
            {
                if (!c.Visible) continue;
                bool on = c.ContainsFocus;
                RectangleF box;
                if (c is TextBox) box = new RectangleF(c.Left - 9 * s, c.Top + c.Height / 2f - 14 * s, c.Width + 18 * s, 28 * s);
                else if (c is NumericUpDown || c is ComboBox) box = RectangleF.Inflate(c.Bounds, 1, 1);
                else continue;
                if (on) Theme.GlowRect(g, box, 8 * s, Theme.Glow, 60, 3 * s);
                Theme.RoundRect(g, box, c is TextBox ? 8 * s : 2 * s, c is TextBox ? Theme.Field : Color.Empty, on ? Theme.Accent : Theme.LineStrong);
            }
            base.OnPaint(e);
        }

        // feld bekommt/verliert den fokus -> rand neu zeichnen
        public void Watch(Control field)
        {
            field.Enter += delegate { Invalidate(); };
            field.Leave += delegate { Invalidate(); };
        }

        static readonly Font CardFont = Theme.Display(9.5f);
    }

    // =====================================================================
    //  Knopf: Hauptaktion (Folie), Nebenaktion, läuft gerade (Stopp), Link
    // =====================================================================
    class HackButton : Button
    {
        int mode;                 // 0 = haupt, 1 = neben, 2 = läuft (stopp), 3 = link
        bool down, hover;
        static readonly Font TextFont = Theme.UiSemi(9.5f), LinkFont = Theme.Ui(9.5f), LinkHover = new Font(Theme.Ui(9.5f), FontStyle.Underline);

        public HackButton(string text, bool primary)
        {
            Text = text;
            FlatStyle = FlatStyle.Flat;
            Font = Theme.UiSemi(9.5f);
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
            FlatAppearance.BorderSize = 0;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            if (primary) SetPrimary(); else SetSecondary();
        }

        public void SetPrimary()   { mode = 0; Invalidate(); }
        public void SetSecondary() { mode = 1; Invalidate(); }
        public void SetRunning()   { mode = 2; Invalidate(); }
        public void SetLink()      { mode = 3; Invalidate(); }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            Theme.Behind(this, g);
            TextFormatFlags tf = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (TextAlign == ContentAlignment.MiddleRight) tf |= TextFormatFlags.Right;
            else if (TextAlign == ContentAlignment.MiddleLeft) tf |= TextFormatFlags.Left;
            else tf |= TextFormatFlags.HorizontalCenter;

            if (mode == 3)   // link: nur text in der farbe der folie, unterstrichen beim darüberfahren
            {
                TextRenderer.DrawText(g, Text, hover ? LinkHover : LinkFont, new Rectangle(0, 0, W, H), Enabled ? Theme.Accent : Theme.Faint, tf);
                if (Focused && ShowFocusCues) FocusRing(g, s);
                return;
            }

            RectangleF r = new RectangleF(0, 0, W, H);
            float rad = 10 * s;
            Color txt;
            if (!Enabled) { Theme.RoundRect(g, r, rad, Theme.ControlPressed, Theme.Line); txt = Theme.Faint; }
            else if (mode == 0)
            {
                Theme.FoilRect(g, r, rad, 10f, down ? -0.08 : (hover ? 0.16 : 0), true);
                txt = Theme.Ink;
            }
            else
            {
                Color fill = down ? Theme.ControlPressed : (hover ? Theme.ControlHover : Theme.Control);
                Color edge = mode == 2 ? Color.Empty : (hover ? Theme.Alpha(170, Theme.Accent) : Theme.LineStrong);
                Theme.RoundRect(g, r, rad, fill, edge);
                if (mode == 2) Theme.FoilEdge(g, r, rad, Math.Max(1f, 1.2f * s));
                txt = Theme.Text;
            }

            Rectangle tr = new Rectangle((int)(10 * s), 0, W - (int)(20 * s), H);
            if (mode == 2 && Enabled)   // läuft: kleines stopp-quadrat aus folie vor dem text
            {
                int tw = TextRenderer.MeasureText(g, Text, TextFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                int q = (int)Math.Round(9 * s), gap = (int)(8 * s);
                int x0 = Math.Max((int)(10 * s), (W - (tw + q + gap)) / 2);
                Theme.FoilRect(g, new RectangleF(x0, (H - q) / 2f, q, q), 2 * s, 45f, 0, false);
                tr = new Rectangle(x0 + q + gap, 0, W - x0 - q - gap - (int)(6 * s), H);
                tf = (tf & ~TextFormatFlags.HorizontalCenter) | TextFormatFlags.Left | TextFormatFlags.NoPadding;
            }
            TextRenderer.DrawText(g, Text, TextFont, tr, txt, tf);
            if (Focused && ShowFocusCues) FocusRing(g, s);
        }

        void FocusRing(Graphics g, float s)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = Theme.Round(new RectangleF(1, 1, Width - 2, Height - 2), 10 * s))
            using (Pen p = new Pen(mode == 0 && Enabled ? Theme.Ink : Theme.Text, Math.Max(1f, 1.5f * s))) g.DrawPath(p, gp);
            g.SmoothingMode = SmoothingMode.None;
        }
    }

    // =====================================================================
    //  Kästchen zum Anhaken (z. B. "Anmeldung merken")
    // =====================================================================
    class HackCheck : Control
    {
        bool chk, hover;

        public HackCheck(string text)
        {
            Text = text;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool Checked { get { return chk; } set { chk = value; Invalidate(); } }

        protected override void OnClick(EventArgs e) { Checked = !Checked; Focus(); base.OnClick(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) Checked = !Checked; base.OnKeyDown(e); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            Theme.Behind(this, g);
            int box = (int)(18 * s), y = (Height - box) / 2;
            RectangleF br = new RectangleF(0, y, box, box);
            if (chk)
            {
                Theme.FoilRect(g, br, 5 * s, 45f, hover ? 0.14 : 0, false);
                Glyph.Draw(g, Glyph.Check, new RectangleF(br.X + 4 * s, br.Y + 4 * s, box - 8 * s, box - 8 * s), Theme.Ink, Math.Max(1.6f, 2f * s));
            }
            else Theme.RoundRect(g, br, 5 * s, Theme.Field, hover ? Theme.Accent : Theme.LineStrong);
            if (Focused && ShowFocusCues)
                using (Pen p = new Pen(Theme.Text)) { g.SmoothingMode = SmoothingMode.AntiAlias; using (GraphicsPath gp = Theme.Round(new RectangleF(0.5f, y - 2.5f * s, box + 2 * s, box + 4 * s), 6 * s)) g.DrawPath(p, gp); }
            g.SmoothingMode = SmoothingMode.None;
            using (Font f = Theme.Ui(9.5f))
                TextRenderer.DrawText(g, Text, f, new Rectangle(box + (int)(8 * s), 0, Width, Height),
                    Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    // =====================================================================
    //  Schalter (An/Aus) – eingeschaltet aus Folie
    // =====================================================================
    class Toggle : Control
    {
        public bool On;
        public string OnText = "", OffText = "";
        bool hover;

        public Toggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            Theme.Behind(this, g);
            float tw = 40 * s, th = 20 * s, tx = Width - tw - 1, ty = (Height - th) / 2f;
            RectangleF tr = new RectangleF(tx, ty, tw, th);
            float kd = 12 * s, kx = On ? tr.Right - 4 * s - kd : tr.X + 4 * s, ky = ty + (th - kd) / 2f;
            if (On) Theme.FoilRect(g, tr, th / 2, 0f, hover ? 0.14 : 0, true);
            else Theme.RoundRect(g, tr, th / 2, Theme.Field, hover ? Theme.Accent : Theme.LineStrong);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(On ? Theme.Ink : (hover ? Theme.Text : Theme.Muted))) g.FillEllipse(b, kx, ky, kd, kd);
            if (Focused && ShowFocusCues)
                using (GraphicsPath gp = Theme.Round(new RectangleF(tx - 3 * s, ty - 3 * s, tw + 6 * s - 1, th + 6 * s - 1), th / 2 + 3 * s))
                using (Pen p = new Pen(Theme.Text)) g.DrawPath(p, gp);
            g.SmoothingMode = SmoothingMode.None;
            using (Font f = Theme.Ui(9.5f))
                TextRenderer.DrawText(g, On ? OnText : OffText, f, new Rectangle(0, 0, (int)(tx - 10 * s), Height), On ? Theme.Text : Theme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    // =====================================================================
    //  Statusanzeige als kleine Plakette ("Bereit" / "Läuft"), rechtsbündig
    // =====================================================================
    class LedChip : Label
    {
        public bool On;
        static readonly Font ChipFont = Theme.UiSemi(8.5f);
        public const int PadL = 10, Dot = 6, Gap = 7, PadR = 11;   // maße der plakette (logische pixel)

        public LedChip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            Theme.Behind(this, g);
            string t = Text;
            int tw = TextRenderer.MeasureText(g, t, ChipFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
            int d = (int)Math.Round(Dot * s), padL = (int)(PadL * s), padR = (int)(PadR * s), gap = (int)(Gap * s);
            int pw = padL + d + gap + tw + padR, ph = Math.Min(Height, (int)(22 * s));
            int px = Width - pw, py = (Height - ph) / 2;
            Theme.RoundRect(g, new RectangleF(px, py, pw, ph), ph / 2f, On ? Theme.AccentTint : Color.Empty, On ? Theme.Alpha(110, Theme.Accent) : Theme.Line);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float dx = px + padL, dy = py + (ph - d) / 2f;
            if (On) using (SolidBrush gb = new SolidBrush(Theme.Alpha(70, Theme.Accent))) g.FillEllipse(gb, dx - 2.5f * s, dy - 2.5f * s, d + 5 * s, d + 5 * s);   // leuchten
            using (SolidBrush b = new SolidBrush(On ? Theme.Accent : Theme.Faint)) g.FillEllipse(b, dx, dy, d, d);
            g.SmoothingMode = SmoothingMode.None;
            TextRenderer.DrawText(g, t, ChipFont, new Rectangle(px + padL + d + gap, py, tw + (int)(4 * s), ph), On ? Theme.Accent : Theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    // =====================================================================
    //  Dialogfenster mit dunkler Windows-Titelleiste
    // =====================================================================
    class DarkDialog : Form
    {
        public Card Root;
        readonly float k;
        readonly int w0, h0;
        const int TOP_CUT = 36;   // die inhalte waren für eine eigene titelzeile ausgelegt

        public DarkDialog(string title, int w, int h, float k)
        {
            this.k = k; w0 = w; h0 = h;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false; MaximizeBox = false; ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = title;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Ui(9.5f);
            KeyPreview = true;
            Root = new Card();
            Root.Flat = true;
            Root.BackColor = Theme.Bg;
            Root.SetBounds(0, 0, w, h);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            MainForm.DarkTitleBar(this);
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            return base.ProcessDialogKey(keyData);
        }

        public void Finish()
        {
            foreach (Control c in Root.Controls) c.Top -= TOP_CUT;
            Root.SetBounds(0, 0, w0, h0 - TOP_CUT);
            Root.Scale(new SizeF(k, k));
            ClientSize = new Size((int)Math.Round(w0 * k), (int)Math.Round((h0 - TOP_CUT) * k));
            Controls.Add(Root);
        }
    }

    // =====================================================================
    //  Anklickbare Kachel wie Glas: Symbol auf Folie, Name, kurze Beschreibung
    // =====================================================================
    class ActionTile : Control
    {
        public string Caption, Desc;
        public bool Warn;
        public int Icon = Glyph.Shield;   // symbol auf der folie (bereich der seite)
        bool down, hover;
        static readonly Font TitleFont = Theme.UiSemi(10f), DescFont = Theme.Ui(9f);

        // Maße (logische Pixel) – AddTiles misst damit die nötige Höhe
        public const int TextX = 56, TitleY = 13, DescY = 34, IconRoom = 40, PadBottom = 14;

        public ActionTile(string caption, string desc)
        {
            Caption = caption; Desc = desc;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            Theme.Behind(this, g);

            // fläche: durchscheinend hell, oben etwas mehr; unter der maus kräftiger, mit rand aus folie
            RectangleF r = new RectangleF(0, 0, W, H);
            float rad = 14 * s;
            if (hover || down)
            {
                Theme.GradRect(g, r, rad, down ? Color.FromArgb(34, 27, 82) : Color.FromArgb(42, 34, 96), down ? Color.FromArgb(27, 21, 68) : Color.FromArgb(33, 26, 80), 90f);
                for (int i = 4; i >= 1; i--)   // leuchten nach innen
                    Theme.RoundRect(g, RectangleF.Inflate(r, -i * s, -i * s), Math.Max(1, rad - i * s), Color.Empty, Theme.Alpha(10 * (5 - i), Theme.Glow));
                Theme.FoilEdge(g, r, rad, Math.Max(1f, 1.2f * s));
            }
            else
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = Theme.Round(r, rad))
                using (LinearGradientBrush lb = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Color.FromArgb(22, 255, 255, 255), Color.FromArgb(9, 255, 255, 255), 90f))
                    g.FillPath(lb, gp);
                g.SmoothingMode = SmoothingMode.None;
                Theme.RoundRect(g, r, rad, Color.Empty, Color.FromArgb(23, 255, 255, 255));
                using (Pen p = new Pen(Color.FromArgb(43, 255, 255, 255))) g.DrawLine(p, rad, 1, W - rad, 1);
            }

            // symbol auf einem stück folie (bernstein bei "vorsicht") mit weichem schatten
            float isz = 30 * s, ix = 14 * s, iy = 14 * s;
            RectangleF ir = new RectangleF(ix, iy, isz, isz);
            Theme.GlowRect(g, new RectangleF(ix + 4 * s, iy + 7 * s, isz - 8 * s, isz - 8 * s), 7 * s, Warn ? Theme.WarnB : Theme.Glow, hover ? 90 : 60, 8 * s);
            if (Warn) Theme.GradRect(g, ir, 9 * s, Theme.WarnA, Theme.WarnB, 45f);
            else Theme.FoilRect(g, ir, 9 * s, 45f, 0, true);
            float gs = 16 * s;
            Glyph.Draw(g, Warn ? Glyph.Warning : Icon, new RectangleF(ix + (isz - gs) / 2f, iy + (isz - gs) / 2f, gs, gs), Theme.InkDark, Math.Max(1.4f, 1.7f * s));

            TextFormatFlags one = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            TextFormatFlags wrap = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;
            int tx = (int)(TextX * s), right = (int)(IconRoom * s);
            TextRenderer.DrawText(g, Caption, TitleFont, new Rectangle(tx, (int)(TitleY * s), W - tx - right, (int)(20 * s)), Theme.Text, one);
            TextRenderer.DrawText(g, Desc, DescFont, new Rectangle(tx, (int)(DescY * s), W - tx - right, H - (int)(DescY * s) - (int)(6 * s)), Theme.Muted, wrap);
            float es = 13 * s;
            Glyph.Draw(g, Glyph.Open, new RectangleF(W - 14 * s - es, 14 * s, es, es), hover ? Theme.Accent : Theme.NavIcon, Math.Max(1.1f, 1.3f * s));
        }
    }

    // =====================================================================
    //  Folienwahl: ein Feld mit der Folie und ihrem Namen
    // =====================================================================
    class Swatch : Control
    {
        public int Index;
        public string Caption;
        public bool Active;
        bool hover;
        static readonly Font CapFont = Theme.UiSemi(9f);

        public Swatch(int index, string caption, bool active)
        {
            Index = index; Caption = caption; Active = active;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            Theme.Behind(this, g);
            float m = 4 * s;   // platz für den auswahl-ring
            RectangleF r = new RectangleF(m, m, W - 2 * m, H - 2 * m);
            using (GraphicsPath gp = Theme.Round(r, 10 * s)) Theme.FoilFill(g, gp, r, 10f, hover && !Active ? 0.14 : 0, true, Index);
            RectangleF tr = r;
            if (Active)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = Theme.Round(new RectangleF(s, s, W - 2 * s, H - 2 * s), 13 * s))
                using (Pen p = new Pen(Theme.Text, Math.Max(1.5f, 1.6f * s))) g.DrawPath(p, gp);
                g.SmoothingMode = SmoothingMode.None;
                // häkchen rechts, der name rückt in den platz links davon
                float cs = CheckSize * s, cx = r.Right - CheckPad * s - cs;
                Glyph.Draw(g, Glyph.Check, new RectangleF(cx, (H - cs) / 2f, cs, cs), Theme.InkDark, Math.Max(1.6f, 2f * s));
                tr = new RectangleF(r.X + 2 * s, r.Y, cx - 4 * s - (r.X + 2 * s), r.Height);
            }
            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, Caption, CapFont, Rectangle.Round(tr), Theme.InkDark, fl);
        }

        // häkchen der gewählten folie: größe und abstand zum rechten rand (logische pixel).
        // platz für den namen, wenn gewählt: breite - 8 (ring) - 2 - CheckPad - CheckSize - 4
        public const int CheckSize = 11, CheckPad = 7;
    }

    // =====================================================================
    //  Balken für die Auslastung (CPU, RAM, Laufwerk)
    // =====================================================================
    class MeterBar : Control
    {
        public string Caption = "", Detail = "";
        double target, shown;
        readonly Func<bool> glide;
        static readonly Font CapFont = Theme.UiSemi(8.5f), ValFont = Theme.UiSemi(9.5f), DetFont = Theme.Ui(9f);
        public const int CapW = 56;   // platz für den namen (logische pixel)

        // neuer Messwert: Anzeige gleitet weich dorthin statt zu springen
        public double Value
        {
            get { return target; }
            set
            {
                target = value;
                if (!Fx.Enabled) { shown = value; Invalidate(); return; }
                Fx.Run(glide);
            }
        }

        public MeterBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            glide = delegate
            {
                if (IsDisposed) return false;
                double d = target - shown;
                if (Math.Abs(d) < 0.3) { shown = target; Invalidate(); return false; }
                shown += d * 0.14;
                Invalidate();
                return true;
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            Theme.Behind(this, g);
            int capW = (int)(CapW * s), pctW = (int)(44 * s), detW = (int)(118 * s);
            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            bool high = shown >= 85;
            TextRenderer.DrawText(g, Caption, CapFont, new Rectangle((int)(2 * s), 0, capW - (int)(8 * s), Height), Theme.Muted, fl | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, ((int)Math.Round(shown)) + " %", ValFont, new Rectangle(Width - detW - pctW, 0, pctW - (int)(8 * s), Height), high ? Theme.Warn : Theme.Text, fl | TextFormatFlags.Right);
            TextRenderer.DrawText(g, Detail, DetFont, new Rectangle(Width - detW + (int)(4 * s), 0, detW - (int)(4 * s), Height), Theme.Muted, fl | TextFormatFlags.EndEllipsis);
            int x0 = capW, x1 = Width - detW - pctW - (int)(8 * s);
            float bh = 6 * s, by = (Height - bh) / 2f;
            if (x1 > x0)
            {
                Theme.RoundRect(g, new RectangleF(x0, by, x1 - x0, bh), bh / 2, Theme.Track, Color.Empty);
                float fw = (float)((x1 - x0) * Math.Max(0, Math.Min(100, shown)) / 100.0);
                if (fw >= 1)
                {
                    RectangleF fr = new RectangleF(x0, by, Math.Max(bh, fw), bh);
                    Theme.GlowRect(g, fr, bh / 2, high ? Theme.WarnB : Theme.Glow, 70, 4 * s);
                    if (high) Theme.GradRect(g, fr, bh / 2, Theme.WarnA, Theme.WarnB, 0f);
                    else Theme.FoilRect(g, fr, bh / 2, 0f, 0, false);
                }
            }
        }
    }

    // =====================================================================
    //  Seitenleiste: Konto oben, Bereiche, unten Auslastung und Version
    // =====================================================================
    class SideBar : Control
    {
        public string[] Items = new string[0];
        public int[] Icons = new int[0];
        public int SplitBefore = 8;          // trennlinie vor "Einstellungen"
        public string UserName = "", UserMail = "";
        public double Cpu = -1, Ram = -1;
        public int Online = -1;
        public bool NotAdmin;
        public string NotAdminText = "", OnlineText = "", UpdateText = "", Credit = "";
        public event Action<int> ItemClick;
        public event Action AccountClick, UpdateClick;
        public event Action<int> HotChanged;  // -1 = nichts, -2 = konto, -3 = update, >= 0 = bereich

        int selected = -1, hot = -1;
        float pillY = -1, pillFrom, pillTo, pillT = 1f;
        int gen;
        Rectangle updRect = Rectangle.Empty;
        static readonly Font NameFont = Theme.UiSemi(10.5f), InitFont = Theme.Display(10.5f), FootFont = Theme.UiSemi(8f), FootVal = Theme.UiSemi(8.5f);
        static readonly Color MailColor = Color.FromArgb(154, 148, 196);
        static readonly Color AvatarInner = Color.FromArgb(28, 22, 72);

        public const int TOP = 84, ITEM = 38, ITEMH = 36, SPLIT_GAP = 14;
        public const int PILLX = 12, PILLH = 34;   // markierung: abstand links/rechts und höhe

        public SideBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public float Dpi = 1f;   // vom hauptfenster gesetzt (dpi / 96)
        float S { get { return Dpi; } }

        RectangleF ItemRect(int i, float s)
        {
            float y = TOP + i * ITEM + (i >= SplitBefore ? SPLIT_GAP : 0);
            return new RectangleF(0, y * s, Width - 1, ITEMH * s);
        }

        RectangleF PillRect(float y, float s)
        {
            return new RectangleF(PILLX * s, y + (ITEMH - PILLH) / 2f * s, Width - 2 * PILLX * s, PILLH * s);
        }

        RectangleF AccountRect(float s) { return new RectangleF(8 * s, 10 * s, Width - 16 * s, 58 * s); }

        public int Selected { get { return selected; } }

        // auswahl setzen; die markierung gleitet zum neuen eintrag (wenn animationen an sind)
        public void Select(int index, bool animate)
        {
            float s = S;
            float to = index >= 0 && index < Items.Length ? ItemRect(index, s).Y : -1;
            bool slide = animate && Fx.Enabled && selected >= 0 && pillY >= 0 && to >= 0;
            selected = index;
            if (!slide) { pillY = to; pillT = 1f; Invalidate(); return; }
            pillFrom = pillY; pillTo = to;
            int my = ++gen;
            Fx.Tween(170, 0, delegate (double t)
            {
                if (my != gen || IsDisposed) return;
                pillT = (float)t;
                pillY = pillFrom + (pillTo - pillFrom) * pillT;
                Invalidate();
            }, null);
        }

        int HitTest(Point p)
        {
            float s = S;
            if (AccountRect(s).Contains(p)) return -2;
            if (updRect.Contains(p)) return -3;
            for (int i = 0; i < Items.Length; i++) if (ItemRect(i, s).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h != hot) { hot = h; Cursor = h == -1 ? Cursors.Default : Cursors.Hand; Invalidate(); if (HotChanged != null) HotChanged(h); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hot != -1) { hot = -1; Invalidate(); if (HotChanged != null) HotChanged(-1); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int h = HitTest(e.Location);
                if (h >= 0 && ItemClick != null) ItemClick(h);
                else if (h == -2 && AccountClick != null) AccountClick();
                else if (h == -3 && UpdateClick != null) UpdateClick();
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            Bitmap bg = Backdrop.Side(W, H, s);
            if (bg != null) g.DrawImage(bg, new Rectangle(0, 0, W, H), new Rectangle(0, 0, W, H), GraphicsUnit.Pixel);
            else g.Clear(Theme.Side);
            TextFormatFlags one = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;

            // ---- konto: ring aus folie mit leuchten, darin der anfangsbuchstabe ----
            RectangleF ar = AccountRect(s);
            if (hot == -2) Theme.RoundRect(g, ar, 10 * s, Color.FromArgb(14, 255, 255, 255), Color.Empty);
            float av = 40 * s, ax = 18 * s, ay = 18 * s;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 8; i >= 1; i--)
                using (SolidBrush gb = new SolidBrush(Theme.Alpha(9, Theme.Glow))) g.FillEllipse(gb, ax - i * s, ay - i * s, av + 2 * i * s, av + 2 * i * s);
            using (GraphicsPath gp = new GraphicsPath())
            {
                RectangleF rr = new RectangleF(ax, ay, av, av);
                gp.AddEllipse(rr);
                Theme.FoilFill(g, gp, rr, 45f, 0, true, Theme.Current);
            }
            using (SolidBrush b = new SolidBrush(AvatarInner)) g.FillEllipse(b, ax + 2 * s, ay + 2 * s, av - 4 * s, av - 4 * s);
            g.SmoothingMode = SmoothingMode.None;
            string initial = UserName.Length > 0 ? UserName.Substring(0, 1).ToUpperInvariant() : "?";
            TextRenderer.DrawText(g, initial, InitFont, Rectangle.Round(new RectangleF(ax, ay, av, av)), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int tx = (int)(68 * s), tw = W - tx - (int)(12 * s);
            TextRenderer.DrawText(g, UserName, NameFont, new Rectangle(tx, (int)(18 * s), tw, (int)(22 * s)), Theme.Text, one);
            using (Font fm = Theme.Ui(8.25f))
                TextRenderer.DrawText(g, UserMail, fm, new Rectangle(tx, (int)(40 * s), tw, (int)(18 * s)), MailColor, one);

            // ---- markierung des aktiven bereichs: ein stück folie, das beim wechsel gleitet ----
            if (selected >= 0 && pillY >= 0)
            {
                RectangleF pr = PillRect(pillY, s);
                Theme.GlowRect(g, pr, 10 * s, Theme.Glow, 70, 8 * s);
                Theme.FoilRect(g, pr, 10 * s, 10f, 0, true);
            }

            // ---- bereiche ----
            using (Font f = Theme.Ui(9.5f))
            using (Font fs = Theme.UiSemi(9.5f))
                for (int i = 0; i < Items.Length; i++)
                {
                    RectangleF r = ItemRect(i, s);
                    bool sel = i == selected;
                    // dunkle schrift erst, wenn die markierung (fast) angekommen ist
                    bool onPill = sel && pillY >= 0 && Math.Abs(pillY - r.Y) < ITEMH * s * 0.5f;
                    if (i == hot && !sel) Theme.RoundRect(g, PillRect(r.Y, s), 10 * s, Color.FromArgb(16, 255, 255, 255), Color.Empty);
                    float isz = 16 * s;
                    int kind = i < Icons.Length ? Icons[i] : 0;
                    RectangleF ir = new RectangleF(23 * s, r.Y + (r.Height - isz) / 2f, isz, isz);
                    Glyph.Draw(g, kind, ir, onPill ? Theme.Ink : (i == hot ? Theme.NavText : Theme.NavIcon), Math.Max(1.1f, 1.35f * s));
                    TextRenderer.DrawText(g, Items[i], sel ? fs : f, new Rectangle((int)(50 * s), (int)r.Y, (int)(W - 62 * s), (int)r.Height),
                        onPill ? Theme.Ink : (i == hot || sel ? Theme.Text : Theme.NavText), one);
                    if (i == SplitBefore && i > 0)
                    {
                        RectangleF lr = new RectangleF(22 * s, r.Y - 8 * s, W - 44 * s, Math.Max(1f, s));
                        using (LinearGradientBrush lb = new LinearGradientBrush(RectangleF.Inflate(lr, 1, 0), Color.Transparent, Color.Transparent, 0f))
                        {
                            ColorBlend cb = new ColorBlend(3);
                            cb.Colors = new Color[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(46, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                            cb.Positions = new float[] { 0f, 0.5f, 1f };
                            lb.InterpolationColors = cb;
                            g.FillRectangle(lb, lr);
                        }
                    }
                }

            // ---- unten: von unten nach oben aufbauen ----
            int lx = (int)(22 * s), rw = W - (int)(44 * s), lh = (int)(18 * s);
            int y = H - (int)(16 * s) - lh;
            using (Font f = Theme.Ui(8f))
            using (Font fb = Theme.UiSemi(8.5f))
            {
                TextRenderer.DrawText(g, Credit, f, new Rectangle(lx, y, rw, lh), Theme.Faint, one);
                y -= lh + (int)(5 * s);
                if (Online >= 0)
                {
                    float d = 7 * s, dy = y + (lh - d) / 2f;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(60, Theme.Ok))) g.FillEllipse(gb, lx - 3 * s, dy - 3 * s, d + 6 * s, d + 6 * s);
                    using (SolidBrush b = new SolidBrush(Theme.Ok)) g.FillEllipse(b, lx, dy, d, d);
                    g.SmoothingMode = SmoothingMode.None;
                    using (Font fo = Theme.Ui(8.25f))
                        TextRenderer.DrawText(g, OnlineText, fo, new Rectangle(lx + (int)(14 * s), y, rw, lh), MailColor, one);
                    y -= lh + (int)(8 * s);
                }
                if (Ram >= 0) { Meter(g, s, lx, y, rw, lh, "RAM", Ram); y -= lh + (int)(2 * s); }
                if (Cpu >= 0) { Meter(g, s, lx, y, rw, lh, "CPU", Cpu); y -= lh; }
                if (NotAdmin)
                {
                    y -= (int)(6 * s);
                    TextRenderer.DrawText(g, NotAdminText, fb, new Rectangle(lx, y, rw, lh), Theme.Warn, one);
                    y -= lh;
                }
                updRect = Rectangle.Empty;
                if (UpdateText.Length > 0)
                {
                    y -= (int)(6 * s);
                    using (Font fu = new Font(fb, hot == -3 ? FontStyle.Underline : FontStyle.Regular))
                    {
                        int uw = Math.Min(rw, TextRenderer.MeasureText(g, UpdateText, fu, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + 2);
                        TextRenderer.DrawText(g, UpdateText, fu, new Rectangle(lx, y, rw, lh), Theme.Accent, one);
                        updRect = new Rectangle(lx, y, uw, lh);
                    }
                }
            }
        }

        // kleine zeile: name, schmaler balken aus folie, prozent
        static void Meter(Graphics g, float s, int x, int y, int w, int h, string cap, double v)
        {
            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            int capW = (int)(34 * s), valW = (int)(40 * s);
            bool high = v >= 85;
            TextRenderer.DrawText(g, cap, FootFont, new Rectangle(x, y, capW, h), MailColor, fl);
            TextRenderer.DrawText(g, ((int)Math.Round(v)) + " %", FootVal, new Rectangle(x + w - valW, y, valW, h), high ? Theme.Warn : Theme.Text, fl | TextFormatFlags.Right);
            float bx = x + capW, bw = w - capW - valW - 8 * s, bh = 4 * s, by = y + (h - bh) / 2f;
            if (bw <= 4) return;
            Theme.RoundRect(g, new RectangleF(bx, by, bw, bh), bh / 2, Color.FromArgb(26, 255, 255, 255), Color.Empty);
            float fw = (float)(bw * Math.Max(0, Math.Min(100, v)) / 100.0);
            if (fw >= 1)
            {
                RectangleF fr = new RectangleF(bx, by, Math.Max(bh, fw), bh);
                Theme.GlowRect(g, fr, bh / 2, high ? Theme.WarnB : Theme.Glow, 80, 4 * s);
                if (high) Theme.GradRect(g, fr, bh / 2, Theme.WarnA, Theme.WarnB, 0f);
                else Theme.FoilRect(g, fr, bh / 2, 0f, 0, false);
            }
        }
    }

    // =====================================================================
    //  Seitenkopf: große Überschrift aus Folie mit Leuchten, darunter ein Satz
    // =====================================================================
    class PageHead : Control
    {
        public string Title = "", Hint = "";
        public int HintWidth = 640;           // logische pixel
        public const int TitleX = 24, TitleTop = 15, HintX = 24, HintY = 52;
        public const float TitleSize = 23.25f;   // punkt (31 px bei 96 dpi)
        Bitmap art;
        Rectangle artInk;
        string artKey = "";
        static readonly Font HintFont = Theme.Ui(9.5f);

        public PageHead()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && art != null) { art.Dispose(); art = null; }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            Theme.Behind(this, g);

            // überschrift: einmal als bild vorbereitet (schrift, folie, leuchten)
            string key = Title + "|" + s + "|" + Theme.Current;
            if (art == null || key != artKey)
            {
                if (art != null) { art.Dispose(); art = null; }
                try
                {
                    int pad;
                    using (Font f = Theme.Display(TitleSize))
                        art = Theme.FoilText(Title, f, 0.42, 6.5f * s, out pad, out artInk);
                }
                catch { art = null; }
                artKey = key;
            }
            // ausgerichtet an der schrift selbst: linke kante bei TitleX, oberkante bei TitleTop
            if (art != null)
                g.DrawImage(art, new Rectangle((int)(TitleX * s) - artInk.X, (int)(TitleTop * s) - artInk.Y, art.Width, art.Height));

            // ein satz zur seite
            TextRenderer.DrawText(g, Hint, HintFont, new Rectangle((int)(HintX * s), (int)(HintY * s), (int)((HintWidth - HintX + 24) * s), (int)(20 * s)), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // =====================================================================
    //  Anmeldeseite: App-Zeichen und Schriftzug "ToolBox" aus Folie
    // =====================================================================
    class BrandMark : Control
    {
        Bitmap art;
        Rectangle artInk;
        string artKey = "";

        public BrandMark()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && art != null) { art.Dispose(); art = null; }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            Theme.Behind(this, g);
            string key = s + "|" + Theme.Current;
            if (art == null || key != artKey)
            {
                if (art != null) { art.Dispose(); art = null; }
                try
                {
                    int pad;
                    using (Font f = Theme.Display(19f))
                        art = Theme.FoilText("ToolBox", f, 0.5, 7 * s, out pad, out artInk);
                }
                catch { art = null; }
                artKey = key;
            }
            float m = 40 * s, gap = 14 * s;
            float textW = art != null ? artInk.Width : 0, textH = art != null ? artInk.Height : 0;
            float x0 = (Width - (m + gap + textW)) / 2f, my = (Height - m) / 2f;
            Theme.GlowRect(g, new RectangleF(x0 + 4 * s, my + 6 * s, m - 8 * s, m - 8 * s), 9 * s, Theme.Glow, 90, 10 * s);
            Theme.DrawMark(g, x0, my, m, Theme.Current);
            if (art != null)
                g.DrawImage(art, new Rectangle((int)(x0 + m + gap) - artInk.X, (int)((Height - textH) / 2f) - artInk.Y, art.Width, art.Height));
        }
    }

    // =====================================================================
    //  Ein Tool (Kachel)
    // =====================================================================
    class Tool
    {
        public string Key, Title, Desc, Cmd;
        public Action Run;
        public bool Warn;
        public Tool(string key, string cmd, bool warn, Action run)
        {
            Key = key; Title = I18n.L("t_" + key); Desc = I18n.L("d_" + key); Cmd = cmd; Warn = warn; Run = run;
        }
    }

    // =====================================================================
    //  Online-Statistik (Supabase) – anonym, nur mit Zustimmung
    // =====================================================================
    static class Telemetry
    {
        // ======== Supabase-Zugang  (Supabase -> Project Settings -> API) ========
        public const string SUPABASE_URL = "https://qtgmkakljnbcywpbqylp.supabase.co";
        public const string SUPABASE_KEY = "sb_publishable_pp0DhvMVzGD29p3IUDiOLw_iduk5HBd";   // öffentlicher Key – darf in die App
        public const string VERSION = "6.6";

        public static bool Configured { get { return SUPABASE_URL.StartsWith("https://") && SUPABASE_KEY.Length > 20; } }
        public static bool Enabled { get { return Configured && Store.StatsConsent == 1; } }
        public static volatile int Online = -1;
        public static string InstallId = "";
        static bool startSent;

        static Telemetry()
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
        }

        public static void LoadId()
        {
            try
            {
                string f = Path.Combine(Store.Dir, "install.id");
                Guid g;
                if (File.Exists(f) && Guid.TryParse(File.ReadAllText(f).Trim(), out g)) { InstallId = g.ToString(); return; }
                InstallId = Guid.NewGuid().ToString();
                Directory.CreateDirectory(Store.Dir);
                File.WriteAllText(f, InstallId);
            }
            catch { if (InstallId == "") InstallId = Guid.NewGuid().ToString(); }
        }

        static string J(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""); }

        public static void Heartbeat(string os, int lang, int theme)
        {
            if (!Enabled) { Online = -1; return; }
            bool start = !startSent;
            string body = "{\"p_id\":\"" + InstallId + "\",\"p_version\":\"" + VERSION + "\",\"p_os\":\"" + J(os) +
                          "\",\"p_lang\":" + lang + ",\"p_theme\":" + theme + ",\"p_start\":" + (start ? "true" : "false") + "}";
            Post("heartbeat", body, delegate (string r)
            {
                int n;
                if (int.TryParse(r.Trim(), out n))
                {
                    Online = n;
                    if (start) startSent = true;   // Start erst zählen, wenn der Server ihn bestätigt hat
                }
            });
        }

        public static void Track(string tool)
        {
            if (!Enabled) return;
            if (sessionStarted)
                Post("track_tool_s", "{\"p_id\":\"" + InstallId + "\",\"p_tool\":\"" + J(tool) + "\",\"p_session\":\"" + SessionId + "\"}", null);
            else
                Post("track_tool", "{\"p_id\":\"" + InstallId + "\",\"p_tool\":\"" + J(tool) + "\"}", null);
        }

        // ---------- Sitzungen (ein Login = eine Sitzung, anonym) ----------
        public static string SessionId = "";
        public static volatile string UserName = "";
        static volatile bool sessionStarted, sessionStarting;

        public static void NewSession()
        {
            SessionId = Guid.NewGuid().ToString();
            sessionStarted = false;
            sessionStarting = false;
        }

        public static void SessionStart(string os, int lang, int theme, bool auto, bool admin)
        {
            if (!Enabled || SessionId == "" || sessionStarted || sessionStarting) return;
            sessionStarting = true;
            string sid = SessionId;
            string body = "{\"p_id\":\"" + InstallId + "\",\"p_session\":\"" + sid + "\",\"p_version\":\"" + VERSION +
                          "\",\"p_os\":\"" + J(os) + "\",\"p_lang\":" + lang + ",\"p_theme\":" + theme +
                          ",\"p_auto\":" + (auto ? "true" : "false") + ",\"p_admin\":" + (admin ? "true" : "false") +
                          ",\"p_name\":\"" + J(UserName) + "\"}";
            Post("session_start", body, delegate (string r) { if (sid == SessionId) sessionStarted = true; },
                 delegate { sessionStarting = false; });
        }

        // Benutzernamen sofort aktualisieren (nach "Benutzername ändern")
        public static void SetName()
        {
            if (!Enabled || SessionId == "" || !sessionStarted) return;
            Post("set_user_name", "{\"p_install\":\"" + InstallId + "\",\"p_session\":\"" + SessionId + "\",\"p_name\":\"" + J(UserName) + "\"}", null);
        }

        public static void SessionPing(int lang, int theme)
        {
            if (!Enabled || !sessionStarted) return;
            Post("session_ping", "{\"p_session\":\"" + SessionId + "\",\"p_lang\":" + lang + ",\"p_theme\":" + theme + "}", null);
        }

        // sync = true beim Schließen des Programms (sonst würde die Meldung abgebrochen)
        public static void SessionEnd(bool sync)
        {
            if (Configured && sessionStarted && SessionId != "")
            {
                string body = "{\"p_session\":\"" + SessionId + "\"}";
                if (sync) PostSync("session_end", body, 2500);
                else Post("session_end", body, null);
            }
            sessionStarted = false;
            sessionStarting = false;
            SessionId = "";
        }

        static void AddHeaders(WebHeaderCollection h)
        {
            h["apikey"] = SUPABASE_KEY;
            if (!SUPABASE_KEY.StartsWith("sb_")) h[HttpRequestHeader.Authorization] = "Bearer " + SUPABASE_KEY;
        }

        static void PostSync(string fn, string body, int timeoutMs)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(SUPABASE_URL.TrimEnd('/') + "/rest/v1/rpc/" + fn);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = timeoutMs;
                AddHeaders(req.Headers);
                byte[] data = Encoding.UTF8.GetBytes(body);
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
                using (req.GetResponse()) { }
            }
            catch { }
        }

        static void Post(string fn, string body, Action<string> onOk) { Post(fn, body, onOk, null); }

        static void Post(string fn, string body, Action<string> onOk, Action onDone)
        {
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    using (WebClient wc = new WebClient())
                    {
                        wc.Encoding = Encoding.UTF8;
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                        AddHeaders(wc.Headers);
                        string r = wc.UploadString(SUPABASE_URL.TrimEnd('/') + "/rest/v1/rpc/" + fn, "POST", body);
                        if (onOk != null) onOk(r ?? "");
                    }
                }
                catch { }
                finally { if (onDone != null) onDone(); }
            });
        }
    }


    // =====================================================================
    //  Update-Prüfung (GitHub Releases) – v4.5
    // =====================================================================
    static class Updater
    {
        // Neuer GitHub-Name! Der alte (notanom4ly) ist frei und könnte von Fremden registriert werden.
        public const string REPO = "notnixxus/toolbox";
        static string DownloadPrefix { get { return "https://github.com/" + REPO + "/releases/download/"; } }
        public const string ASSET = "ToolBox.exe";

        // 0 = noch nicht geprüft, 1 = prüft, 2 = aktuell, 3 = Update verfügbar, 4 = Fehler, 5 = lädt herunter
        public static volatile int State;
        public static string Latest = "", DownloadUrl = "", PageUrl = "";

        static Version Parse(string tag)
        {
            Match m = Regex.Match(tag ?? "", @"(\d+)(?:\.(\d+))?(?:\.(\d+))?");
            if (!m.Success) return new Version(0, 0);
            return new Version(int.Parse(m.Groups[1].Value),
                               m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0,
                               m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0);
        }

        public static bool IsNewer(string tag) { return Parse(tag) > Parse(Telemetry.VERSION); }

        static string JStr(string json, string key)
        {
            Match m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            return m.Success ? m.Groups[1].Value.Replace("\\/", "/") : "";
        }

        static WebClient Client()
        {
            WebClient wc = new WebClient();
            wc.Headers[HttpRequestHeader.UserAgent] = "ToolBox-Updater/" + Telemetry.VERSION;
            return wc;
        }

        // Prüft im Hintergrund; done wird im Hintergrund-Thread aufgerufen
        public static void Check(Action done)
        {
            if (State == 1 || State == 5) return;
            State = 1;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string json;
                    using (WebClient wc = Client())
                    {
                        wc.Encoding = Encoding.UTF8;
                        wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                        json = wc.DownloadString("https://api.github.com/repos/" + REPO + "/releases/latest");
                    }
                    string tag = JStr(json, "tag_name");
                    string page = JStr(json, "html_url");
                    string dl = "";
                    foreach (Match m in Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
                    {
                        string u = m.Groups[1].Value.Replace("\\/", "/");
                        if (u.StartsWith(DownloadPrefix, StringComparison.OrdinalIgnoreCase) &&
                            u.EndsWith("/" + ASSET, StringComparison.OrdinalIgnoreCase)) { dl = u; break; }
                    }
                    if (tag == "") throw new Exception("no tag");
                    Latest = tag.TrimStart('v', 'V');
                    PageUrl = page.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase) ? page : "https://github.com/" + REPO + "/releases/latest";
                    DownloadUrl = dl;
                    State = IsNewer(tag) ? 3 : 2;
                }
                catch { State = 4; }
                if (done != null) try { done(); } catch { }
            });
        }

        // Lädt die neue Version herunter; ok(pfad) oder fail(fehler) im Hintergrund-Thread
        public static void Download(Action<int> progress, Action<string> ok, Action<string> fail)
        {
            if (State != 3 || DownloadUrl == "") { if (fail != null) fail("no download"); return; }
            if (!DownloadUrl.StartsWith(DownloadPrefix, StringComparison.OrdinalIgnoreCase)) { if (fail != null) fail("invalid url"); return; }
            State = 5;
            string dir, target;
            try { dir = UpdateDir(); target = Path.Combine(dir, ASSET); }
            catch (Exception ex) { State = 3; if (fail != null) fail(ex.Message); return; }
            WebClient wc = Client();
            wc.DownloadProgressChanged += delegate (object s, DownloadProgressChangedEventArgs e) { if (progress != null) progress(e.ProgressPercentage); };
            wc.DownloadFileCompleted += delegate (object s, System.ComponentModel.AsyncCompletedEventArgs e)
            {
                wc.Dispose();
                string err = null;
                if (e.Error != null) err = e.Error.Message;
                else if (e.Cancelled) err = "cancelled";
                else
                {
                    try
                    {
                        FileInfo fi = new FileInfo(target);
                        byte[] head = new byte[2];
                        using (FileStream fs = fi.OpenRead()) fs.Read(head, 0, 2);
                        if (fi.Length < 50000 || head[0] != 'M' || head[1] != 'Z') err = "invalid file";
                    }
                    catch (Exception ex) { err = ex.Message; }
                }
                if (err != null) { State = 3; try { Directory.Delete(dir, true); } catch { } if (fail != null) fail(err); }
                else if (ok != null) ok(target);
            };
            try { wc.DownloadFileAsync(new Uri(DownloadUrl), target); }
            catch (Exception ex) { State = 3; wc.Dispose(); try { Directory.Delete(dir, true); } catch { } if (fail != null) fail(ex.Message); }
        }

        // Eigener Ordner für den Download. Läuft die ToolBox mit Adminrechten, dürfen nur Administratoren
        // und SYSTEM hineinschreiben – so kann kein anderes Programm die EXE vor der Installation austauschen.
        static string UpdateDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "ToolBox_update_" + Guid.NewGuid().ToString("N"));
            bool admin = false;
            try { admin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); } catch { }
            if (admin)
            {
                try
                {
                    System.Security.AccessControl.DirectorySecurity ds = new System.Security.AccessControl.DirectorySecurity();
                    ds.SetAccessRuleProtection(true, false);
                    foreach (WellKnownSidType t in new[] { WellKnownSidType.BuiltinAdministratorsSid, WellKnownSidType.LocalSystemSid })
                        ds.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new SecurityIdentifier(t, null),
                            System.Security.AccessControl.FileSystemRights.FullControl,
                            System.Security.AccessControl.InheritanceFlags.ContainerInherit | System.Security.AccessControl.InheritanceFlags.ObjectInherit,
                            System.Security.AccessControl.PropagationFlags.None, System.Security.AccessControl.AccessControlType.Allow));
                    Directory.CreateDirectory(dir, ds);
                    return dir;
                }
                catch { }
            }
            Directory.CreateDirectory(dir);
            return dir;
        }

        // Ersetzt die laufende EXE nach dem Beenden und startet die neue Version
        public static bool Install(string newExe)
        {
            try
            {
                string cur = Application.ExecutablePath;
                int pid = Process.GetCurrentProcess().Id;
                string dir = Path.GetDirectoryName(newExe);
                bool ownDir = Path.GetFileName(dir).StartsWith("ToolBox_update_", StringComparison.OrdinalIgnoreCase);
                // PowerShell statt .cmd-Datei: kein Skript auf der Platte, das jemand austauschen könnte, und Pfade
                // mit Umlauten funktionieren (eine .cmd würde in der falschen Codepage gelesen -> Update scheitert).
                string ps =
                    "$ErrorActionPreference = 'SilentlyContinue'\n" +
                    "for ($i = 0; $i -lt 240 -and (Get-Process -Id " + pid + " -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 250 }\n" +
                    "for ($i = 0; $i -lt 20; $i++) { try { Copy-Item -LiteralPath '" + MainForm.Q(newExe) + "' -Destination '" + MainForm.Q(cur) + "' -Force -ErrorAction Stop; break } catch { Start-Sleep -Milliseconds 500 } }\n" +
                    (ownDir ? "Remove-Item -LiteralPath '" + MainForm.Q(dir) + "' -Recurse -Force\n"
                            : "Remove-Item -LiteralPath '" + MainForm.Q(newExe) + "' -Force\n") +
                    "Start-Process -FilePath '" + MainForm.Q(cur) + "' -ArgumentList '/nointro'\n";
                ProcessStartInfo psi = new ProcessStartInfo(MainForm.PowerShellExe,
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " +
                    Convert.ToBase64String(Encoding.Unicode.GetBytes(ps)));
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);
                return true;
            }
            catch { return false; }
        }
    }

    // =====================================================================
    //  Admin-Bereich (v4.6) – versteckt, nur mit Admin-Passwort
    //  Das Passwort steht NICHT im Code: Es wird beim Freischalten auf dem
    //  Supabase-Server geprüft und danach mit Windows-DPAPI verschlüsselt
    //  gespeichert (nur für dieses Windows-Konto + ToolBox-Konto lesbar).
    // =====================================================================
    static class AdminApi
    {
        static string KeyFile { get { return Path.Combine(Store.Dir, "admin.key"); } }
        static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ToolBox.Admin");

        public static string Key = "";
        public static bool Unlocked { get { return Key != ""; } }
        public static volatile bool Allowed;   // vom Server pro Nutzer freigeschaltet
        public static List<object> Access;     // zuletzt geladene Verwaltungs-Liste (Betreiber)

        // Letzte Daten (bleiben beim Neuaufbau der Oberfläche erhalten)
        public static Dictionary<string, object> Stats, Sessions;
        public static long Downloads = -1;
        public static DateTime LastUpdate = DateTime.MinValue;
        public static string LastError = "";
        public static volatile bool Loading;

        public static void LoadFor(string email)
        {
            Key = "";
            try { string old = Path.Combine(Store.Dir, "admin.dash"); if (File.Exists(old)) File.Delete(old); } catch { }   // Rest vom entfernten Web-Dashboard
            try
            {
                if (!File.Exists(KeyFile)) return;
                string[] p = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(KeyFile), Entropy,
                    DataProtectionScope.CurrentUser)).Split('\n');
                if (p.Length == 2 && string.Equals(p[0], email, StringComparison.OrdinalIgnoreCase)) Key = p[1];
            }
            catch { }
        }

        public static void Save(string email, string key)
        {
            Key = key;
            try
            {
                Directory.CreateDirectory(Store.Dir);
                File.WriteAllBytes(KeyFile, ProtectedData.Protect(Encoding.UTF8.GetBytes(email + "\n" + key), Entropy,
                    DataProtectionScope.CurrentUser));
            }
            catch { }
        }

        public static void Lock()
        {
            Key = ""; Access = null; Stats = null; Sessions = null; Downloads = -1; LastUpdate = DateTime.MinValue;
            try { if (File.Exists(KeyFile)) File.Delete(KeyFile); } catch { }
        }


        static string J(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""); }

        // Liefert die Antwort; wrongKey = Server hat das Passwort abgelehnt
        static string Rpc(string fn, string body, int timeoutMs, out bool wrongKey)
        {
            wrongKey = false;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(Telemetry.SUPABASE_URL.TrimEnd('/') + "/rest/v1/rpc/" + fn);
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Timeout = timeoutMs;
            req.Headers["apikey"] = Telemetry.SUPABASE_KEY;
            if (!Telemetry.SUPABASE_KEY.StartsWith("sb_")) req.Headers[HttpRequestHeader.Authorization] = "Bearer " + Telemetry.SUPABASE_KEY;
            byte[] data = Encoding.UTF8.GetBytes(body);
            try
            {
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
                using (WebResponse r = req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
            }
            catch (WebException ex)
            {
                if (ex.Response != null)
                    using (StreamReader sr = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8))
                    {
                        string errBody = sr.ReadToEnd();
                        if (errBody.IndexOf("invalid dashboard key", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            errBody.IndexOf("admin not allowed", StringComparison.OrdinalIgnoreCase) >= 0) wrongKey = true;
                    }
                throw;
            }
        }

        // Lädt Statistik, Sitzungen und Downloads im Hintergrund
        public static void Refresh(Action done)
        {
            if (!Unlocked || Loading) return;
            Loading = true;
            string key = Key;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                bool wrong = false;
                try
                {
                    Stats = MiniJson.Parse(Rpc("get_stats", "{\"p_key\":\"" + J(key) + "\"}", 10000, out wrong)) as Dictionary<string, object>;
                    try { Sessions = MiniJson.Parse(Rpc("get_sessions", "{\"p_key\":\"" + J(key) + "\",\"p_days\":7}", 10000, out wrong)) as Dictionary<string, object>; }
                    catch { Sessions = null; }
                    try
                    {
                        using (WebClient wc = new WebClient())
                        {
                            wc.Encoding = Encoding.UTF8;
                            wc.Headers[HttpRequestHeader.UserAgent] = "ToolBox-Admin/" + Telemetry.VERSION;
                            List<object> rel = MiniJson.Parse(wc.DownloadString("https://api.github.com/repos/" + Updater.REPO + "/releases?per_page=100")) as List<object>;
                            long total = 0;
                            if (rel != null)
                                foreach (object r in rel)
                                {
                                    List<object> assets = MiniJson.Get(r, "assets") as List<object>;
                                    if (assets != null) foreach (object a in assets)
                                if (string.Equals(MiniJson.Str(MiniJson.Get(a, "name")), Updater.ASSET, StringComparison.OrdinalIgnoreCase))
                                    total += MiniJson.Num(MiniJson.Get(a, "download_count"));
                                }
                            Downloads = total;
                        }
                    }
                    catch { }
                    LastUpdate = DateTime.Now;
                    LastError = "";
                }
                catch (Exception ex) { LastError = wrong ? "wrongkey" : ex.Message; }
                Loading = false;
                if (done != null) try { done(); } catch { }
            });
        }

        // Fragt den Server, ob DIESE Installation den Admin-Reiter sehen darf.
        // done(changed): true, wenn sich der Wert geändert hat.
        public static void CheckAllowed(Action<bool> done)
        {
            if (!Telemetry.Enabled || Telemetry.InstallId == "") { if (done != null) done(false); return; }
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                bool before = Allowed;
                try { bool w; string r = Rpc("admin_status", "{\"p_install\":\"" + Telemetry.InstallId + "\"}", 7000, out w); Allowed = r.Trim().StartsWith("t"); }
                catch { }
                bool changed = before != Allowed;
                if (done != null) try { done(changed); } catch { }
            });
        }

        static void LoadDownloads()
        {
            try
            {
                using (WebClient wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Headers[HttpRequestHeader.UserAgent] = "ToolBox-Admin/" + Telemetry.VERSION;
                    List<object> rel = MiniJson.Parse(wc.DownloadString("https://api.github.com/repos/" + Updater.REPO + "/releases?per_page=100")) as List<object>;
                    long total = 0;
                    if (rel != null)
                        foreach (object r in rel)
                        {
                            List<object> assets = MiniJson.Get(r, "assets") as List<object>;
                            if (assets != null) foreach (object a in assets)
                                if (string.Equals(MiniJson.Str(MiniJson.Get(a, "name")), Updater.ASSET, StringComparison.OrdinalIgnoreCase))
                                    total += MiniJson.Num(MiniJson.Get(a, "download_count"));
                        }
                    Downloads = total;
                }
            }
            catch { }
        }

        // Freigeschalteter Nutzer holt die Zahlen ohne Passwort (nur über seine Installations-ID).
        public static void RefreshGranted(Action done)
        {
            if (Loading) return;
            Loading = true;
            string id = Telemetry.InstallId;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                bool w = false;
                try
                {
                    Dictionary<string, object> d = MiniJson.Parse(Rpc("get_admin", "{\"p_install\":\"" + id + "\"}", 10000, out w)) as Dictionary<string, object>;
                    Stats = MiniJson.Get(d, "stats") as Dictionary<string, object>;
                    Sessions = MiniJson.Get(d, "sessions") as Dictionary<string, object>;
                    LoadDownloads();
                    LastUpdate = DateTime.Now; LastError = "";
                }
                catch (Exception ex) { if (w) { Allowed = false; LastError = "notallowed"; } else LastError = ex.Message; }
                Loading = false;
                if (done != null) try { done(); } catch { }
            });
        }

        // Betreiber: Liste zum Verwalten laden (0 = ok, 1 = falsches Passwort, 2 = keine Verbindung)
        public static int LoadAccessSync()
        {
            bool w = false;
            try { Access = MiniJson.Parse(Rpc("get_access", "{\"p_key\":\"" + J(Key) + "\"}", 9000, out w)) as List<object>; return 0; }
            catch { return w ? 1 : 2; }
        }

        // Betreiber: Schalter setzen (0 = ok, 1 = falsches Passwort, 2 = keine Verbindung)
        public static int SetAllowedSync(string installId, bool allowed)
        {
            bool w = false;
            try { Rpc("set_admin_allowed", "{\"p_key\":\"" + J(Key) + "\",\"p_install\":\"" + J(installId) + "\",\"p_allowed\":" + (allowed ? "true" : "false") + "}", 9000, out w); return 0; }
            catch { return w ? 1 : 2; }
        }

        // Synchrone Prüfung beim Freischalten (im Dialog, max. 8 s)
        // 0 = ok, 1 = falsches Passwort, 2 = keine Verbindung
        public static int VerifySync(string key)
        {
            bool wrong = false;
            try
            {
                Dictionary<string, object> d = MiniJson.Parse(Rpc("get_stats", "{\"p_key\":\"" + J(key) + "\"}", 8000, out wrong)) as Dictionary<string, object>;
                if (d == null) return 2;
                Stats = d; LastUpdate = DateTime.Now;
                return 0;
            }
            catch { return wrong ? 1 : 2; }
        }
    }

    // ---------- Kleiner JSON-Leser (ohne zusätzliche DLL) ----------
    static class MiniJson
    {
        public static object Parse(string s) { int i = 0; object v = Val(s, ref i); return v; }

        public static object Get(object o, string key)
        {
            Dictionary<string, object> d = o as Dictionary<string, object>;
            object v;
            return d != null && d.TryGetValue(key, out v) ? v : null;
        }
        public static long Num(object o) { return o is double ? (long)(double)o : 0; }
        public static bool Bool(object o) { return o is bool && (bool)o; }
        public static string Str(object o) { return o == null ? "" : (o is double ? ((double)o).ToString(System.Globalization.CultureInfo.InvariantCulture) : o.ToString()); }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Val(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) throw new FormatException("json");
            char c = s[i];
            if (c == '{')
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); string k = StrVal(s, ref i); Ws(s, ref i);
                    if (s[i] != ':') throw new FormatException("json"); i++;
                    d[k] = Val(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException("json");
                }
            }
            if (c == '[')
            {
                List<object> l = new List<object>();
                i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Val(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException("json");
                }
            }
            if (c == '"') return StrVal(s, ref i);
            if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (st == i) throw new FormatException("json");
            return double.Parse(s.Substring(st, i - st), System.Globalization.CultureInfo.InvariantCulture);
        }

        static string StrVal(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("json");
            i++;
            StringBuilder b = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { b.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u': b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: b.Append(e); break;
                }
            }
            i++;
            return b.ToString();
        }
    }

    // =====================================================================
    //  Hauptfenster
    // =====================================================================
    class MainForm : Form
    {
        // ======== Name des Erstellers ========
        const string CREATOR = "notnixxus";

        [DllImport("user32.dll")] static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

        // dunkle scrollleisten (windows 10 ab 1809 / windows 11), sonst ohne wirkung
        static void DarkScroll(Control c)
        {
            c.HandleCreated += delegate { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } };
        }
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMSTAT m);
        [DllImport("user32.dll", SetLastError = true)] static extern bool LockWorkStation();
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint threadId);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h, int index, StringBuilder info, int len, out int needed);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)] static extern IntPtr GetModuleHandle(string lpModuleName);
        delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;

        [StructLayout(LayoutKind.Sequential)]
        struct MEMSTAT
        {
            public uint dwLength, dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile,
                         ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }

        const int HK_MOVER = 1, HK_CLICKER = 2, HK_MOUSEUNLOCK = 3;
        const uint VK_F7 = 0x76, VK_F8 = 0x77, VK_F9 = 0x78;
        // Art einer Verlaufszeile: Aktion (Akzent), erledigt, nebensächlich, Warnung, Fehler
        const int K_ACC = 0, K_OK = 1, K_MUTED = 2, K_WARN = 3, K_ERR = 4;

        static string L(string k) { return I18n.L(k); }
        static string LF(string k, params object[] a) { return string.Format(I18n.L(k), a); }
        // Für Text in einfachen PowerShell-Anführungszeichen. PowerShell zählt auch die typografischen
        // Zeichen ‘ ’ ‚ ‛ als Anführungszeichen – deshalb werden alle verdoppelt. Sonst könnte z. B. ein
        // Dateiname wie  x’; Befehl; ’  eigene Befehle mit Adminrechten einschleusen.
        internal static string Q(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                sb.Append(c);
                if (c == '\'' || c == '‘' || c == '’' || c == '‚' || c == '‛') sb.Append(c);
            }
            return sb.ToString();
        }

        float k = 1f;
        Panel root;
        SideBar side;

        // Layout (logische Pixel bei 96 DPI, wird danach mit k skaliert).
        // Links die Seitenleiste, rechts die Seite und darunter der Verlauf.
        const int SIDEW = 208;                   // seitenleiste
        const int PAGEW = 770, PAGEH = 500;      // seitenfläche (inhalt 24..746)
        const int UIW = SIDEW + PAGEW, UIH = 656;
        const int PAGEX = SIDEW, PAGEY = 0;
        const int LOGY = PAGEH + 12;             // verlauf unter der seite
        Panel[] pages;
        int currentPage;
        RichTextBox term;
        ToolTip tip;
        Timer anim = new Timer();
        int animTick;
        Random rnd = new Random();
        List<LogLine> logLines = new List<LogLine>();
        bool hotF8, hotF7;

        // Konto
        List<Account> accounts;
        Account user;
        string lastEmail = "";
        bool sessionAuto;   // Sitzung per "Anmeldung merken" gestartet

        // Mausbeweger
        Timer moverTimer = new Timer();
        NumericUpDown mvInterval;
        ComboBox mvMode;
        HackButton mvButton;

        // Tastatur-Sperre (zum Reinigen)
        IntPtr kbHook = IntPtr.Zero;
        LowLevelKeyboardProc kbProc;   // als Feld halten -> wird nicht vom GC eingesammelt
        bool kbLocked;
        Timer kbTimer = new Timer();
        Timer lockWatch = new Timer();   // erkennt Strg+Alt+Entf (gesicherter Desktop) -> Sperren aufheben
        bool kbWatch, msWatch;
        int kbRemain;
        NumericUpDown kbSeconds;
        HackButton kbButton;
        LedChip kbBadge; Label kbCountdown;

        // Maus-Sperre (zum Reinigen) – Tastatur bleibt aktiv, Entsperren per Strg+Umschalt+M
        IntPtr msHook = IntPtr.Zero;
        LowLevelKeyboardProc msProc;
        bool msLocked, msHotReg;
        Timer msTimer = new Timer();
        int msRemain;
        NumericUpDown msSeconds;
        HackButton msButton;
        LedChip msBadge; Label msCountdown;
        LedChip mvBadge; Label mvStats1, mvStats2;
        int mvCount;
        string mvLast = "";

        // Auto-Clicker (OP-Auto-Clicker-Stil)
        Timer clickTimer = new Timer();
        NumericUpDown ckH, ckM, ckS, ckMs;          // intervall: std / min / sek / ms
        NumericUpDown ckRepCount, ckPosX, ckPosY;   // wiederholungen, fester punkt
        ComboBox ckButtonSel, ckType;
        RadioButton ckRepUntil, ckRepN, ckPosCur, ckPosFix;
        HackButton ckButton, ckPickBtn;
        LedChip ckBadge; Label ckStats1, ckStats2;
        int ckCount, ckRunCount;

        // Live-Monitor
        MeterBar mCpu, mRam, mDisk;
        Label lUptime;
        long lastIdle, lastKernel, lastUser;

        public MainForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f;
            AutoScaleMode = AutoScaleMode.None;
            Text = "ToolBox";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;   // normale Windows-Titelleiste
            MaximizeBox = false;
            ClientSize = new Size(S(UIW), S(UIH));
            DoubleBuffered = true;

            tip = new ToolTip();
            tip.OwnerDraw = true;
            tip.InitialDelay = 500;
            tip.AutoPopDelay = 15000;
            tip.Popup += TipPopup;
            tip.Draw += TipDraw;

            accounts = Store.Load();
            int lang, theme;
            Store.LoadPrefs(out lastEmail, out lang, out theme);
            I18n.Lang = lang == 1 ? 1 : 0;
            Theme.Apply(theme);
            Fx.Enabled = Store.FxEnabled != 0;
            ApplyColors();

            moverTimer.Tick += MoverTick;
            clickTimer.Tick += ClickTick;
            kbTimer.Tick += KbTick;
            msTimer.Tick += MsTick;
            lockWatch.Interval = 200;
            lockWatch.Tick += LockWatchTick;
            anim.Interval = 250;
            anim.Tick += AnimTick;

            Telemetry.LoadId();
            IntPtr handle = Handle;   // Fenster jetzt erzeugen -> Hotkeys sind vor dem Auto-Login registriert
            Account remembered = Store.TryRemembered(accounts);
            if (remembered != null) SignIn(remembered, false, null);
            else BuildUi();
        }

        int S(int v) { return (int)Math.Round(v * k); }

        // ---------------- Fenster-Ereignisse ----------------
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTitleBar(this);
            hotF8 = RegisterHotKey(Handle, HK_MOVER, 0, VK_F8);
            hotF7 = RegisterHotKey(Handle, HK_CLICKER, 0, VK_F7);
        }

        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        // Dunkle Titelleiste; unter Windows 11 zusätzlich in der Farbe der Seitenleiste (Dialoge: Hintergrund)
        // mit passendem Rand. Ältere Windows-Versionen ignorieren das einfach.
        internal static void DarkTitleBar(Form f)
        {
            if (f == null || !f.IsHandleCreated) return;
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(f.Handle, 20, ref dark, 4) != 0) DwmSetWindowAttribute(f.Handle, 19, ref dark, 4);
                Color cc = f is MainForm ? Theme.Side : Theme.Bg;
                int cap = cc.R | (cc.G << 8) | (cc.B << 16);
                DwmSetWindowAttribute(f.Handle, 35, ref cap, 4);
                int edge = Theme.SideLine.R | (Theme.SideLine.G << 8) | (Theme.SideLine.B << 16);
                DwmSetWindowAttribute(f.Handle, 34, ref edge, 4);
                int txt = Theme.Text.R | (Theme.Text.G << 8) | (Theme.Text.B << 16);
                DwmSetWindowAttribute(f.Handle, 36, ref txt, 4);
                SetWindowPos(f.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);   // rahmen neu zeichnen
            }
            catch { }
        }

        // Fensterfarben, Titelleiste und Symbol an die Akzentfarbe anpassen
        void ApplyColors()
        {
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Ui(9.5f);
            DarkTitleBar(this);
            try { Icon = Theme.MakeIcon(Theme.Current); } catch { }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            anim.Start();

            Telemetry.LoadId();
            if (Telemetry.Configured && Store.StatsConsent == -1)
            {
                DialogResult r = MessageBox.Show(this, L("consent_text"), L("consent_title"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                Store.StatsConsent = r == DialogResult.Yes ? 1 : 0;
                Store.SavePrefs(lastEmail, I18n.Lang, Theme.Current);
            }
            SendHeartbeat();
            CheckUpdates(false);
        }

        // =================================================================
        //  Admin-Reiter (v4.6) – versteckt, freischalten mit Strg+Umschalt+A
        // =================================================================
        const int ADMIN_PAGE = 9;
        bool AdminVisible { get { return AdminApi.Allowed || AdminApi.Unlocked; } }
        Label adStatus;
        Label[] adBig = new Label[4], adSub = new Label[4];
        Label[] adSessDot = new Label[9];
        Label[,] adSess = new Label[9, 5];
        Label[] adToolName = new Label[8], adToolCnt = new Label[8];
        Panel[] adToolBar = new Panel[8], adToolTrack = new Panel[8];
        const int AD_BAR_W = 206;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Shift | Keys.A) && user != null)
            {
                if (AdminVisible) { if (pages != null && pages.Length > ADMIN_PAGE) ShowPage(ADMIN_PAGE); }
                else UnlockAdmin();
                return true;
            }
            // strg + 1 … 9 / 0 wechselt den bereich (reihenfolge wie in der seitenleiste)
            if (user != null && side != null && (keyData & Keys.Modifiers) == Keys.Control)
            {
                Keys kc = keyData & Keys.KeyCode;
                int n = -1;
                if (kc >= Keys.D1 && kc <= Keys.D9) n = kc - Keys.D1;
                else if (kc == Keys.D0) n = 9;
                if (n >= 0 && n < side.Items.Length) { ShowPage(n); return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void UnlockAdmin()
        {
            string[] v = Prompt(L("ad_unlock_t"), L("ad_unlock_intro"), new string[] { L("ad_pw") }, L("ad_unlock_ok"),
                delegate (string[] x)
                {
                    if (x[0].Trim() == "") return L("ad_e_wrong");
                    Cursor = Cursors.WaitCursor;
                    int r = AdminApi.VerifySync(x[0]);
                    Cursor = Cursors.Default;
                    return r == 0 ? null : (r == 1 ? L("ad_e_wrong") : L("ad_e_net"));
                });
            if (v == null) return;
            AdminApi.Save(user.Email, v[0]);
            Log(L("log_ad_on"), K_OK);
            currentPage = ADMIN_PAGE;
            BuildUi();
            RefreshAdmin();
        }

        void LockAdmin()
        {
            AdminApi.Lock();
            Log(L("log_ad_off"), K_MUTED);
            currentPage = 0;
            BuildUi();
        }


        void RefreshAdmin()
        {
            if (!AdminVisible) return;
            if (adStatus != null && !adStatus.IsDisposed) adStatus.Text = L("ad_loading");
            Action done = delegate
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    if (AdminApi.LastError == "wrongkey")
                    {
                        AdminApi.Lock(); Log(L("log_ad_wrong"), K_ERR); currentPage = 0; BuildUi(); return;
                    }
                    if (AdminApi.LastError == "notallowed" && !AdminApi.Unlocked)
                    {
                        Log(L("log_ad_revoked"), K_WARN);
                        if (currentPage == ADMIN_PAGE) currentPage = 0;
                        BuildUi(); return;
                    }
                    RenderAdmin();
                });
            };
            if (AdminApi.Unlocked) AdminApi.Refresh(done);
            else AdminApi.RefreshGranted(done);
        }

        // Betreiber: pro Nutzer den Admin-Reiter an/aus schalten (an Hand der Online-Liste)
        void ManageAccess()
        {
            if (AdminApi.Key == "") return;
            Cursor = Cursors.WaitCursor;
            int r = AdminApi.LoadAccessSync();
            Cursor = Cursors.Default;
            if (r != 0)
            {
                if (r == 1) { AdminApi.Lock(); Log(L("log_ad_wrong"), K_ERR); currentPage = 0; BuildUi(); }
                else Log(L("ad_e_net"), K_ERR);
                return;
            }
            DarkDialog d = new DarkDialog(L("acc_title"), 520, 470, k);
            LblBox(d.Root, L("acc_intro"), 16, 50, 488, 36, Theme.Ui(9.5f), Theme.Muted);
            Panel list = new Panel();
            list.SetBounds(16, 92, 488, 322);
            list.BackColor = Theme.Bg;
            list.AutoScroll = true;
            DarkScroll(list);
            d.Root.Controls.Add(list);
            List<object> rows = AdminApi.Access ?? new List<object>();
            if (rows.Count == 0) LblBox(list, L("acc_none"), 4, 8, 440, 20, Theme.Ui(9.5f), Theme.Muted);
            int yy = 0;
            foreach (object o in rows)
            {
                Dictionary<string, object> it = o as Dictionary<string, object>;
                if (it == null) continue;
                string id = MiniJson.Str(MiniJson.Get(it, "id"));
                string shortId = MiniJson.Str(MiniJson.Get(it, "short"));
                string inm = MiniJson.Str(MiniJson.Get(it, "name"));
                string ver = MiniJson.Str(MiniJson.Get(it, "version"));
                bool online = MiniJson.Bool(MiniJson.Get(it, "online"));
                bool[] allow = { MiniJson.Bool(MiniJson.Get(it, "allowed")) };

                Card row = new Card();
                row.SetBounds(0, yy, 466, 42);
                list.Controls.Add(row);
                LblBox(row, inm == "" ? shortId : inm, 14, 12, 170, 18, Theme.UiSemi(9.5f), Theme.Text).AutoEllipsis = true;
                Lbl(row, ver, 192, 12, Theme.Ui(9f), Theme.Muted);
                Lbl(row, online ? L("acc_online") : L("acc_offline"), 250, 12, Theme.Ui(9f), online ? Theme.Ok : Theme.Muted);

                Toggle tg = new Toggle();
                tg.On = allow[0];
                tg.SetBounds(466 - 12 - 56, 7, 56, 28);
                string theId = id;
                tg.Click += delegate
                {
                    tg.Enabled = false; Cursor = Cursors.WaitCursor;
                    int rr = AdminApi.SetAllowedSync(theId, !allow[0]);
                    Cursor = Cursors.Default; tg.Enabled = true;
                    if (rr == 0)
                    {
                        allow[0] = !allow[0];
                        tg.On = allow[0]; tg.Invalidate();
                        Log(LF(allow[0] ? "log_ad_grant" : "log_ad_revoke", theId.Substring(0, 8)), K_OK);
                    }
                    else if (rr == 1) { AdminApi.Lock(); Log(L("log_ad_wrong"), K_ERR); Form f = tg.FindForm(); if (f != null) f.DialogResult = DialogResult.Cancel; currentPage = 0; BuildUi(); }
                    else Log(L("ad_e_net"), K_ERR);
                };
                row.Controls.Add(tg);
                yy += 48;
            }
            HackButton close = new HackButton(L("close"), true);
            close.SetBounds(520 - 16 - 120, 424, 120, 32);
            close.Click += delegate { d.DialogResult = DialogResult.OK; };
            d.Root.Controls.Add(close);
            d.AcceptButton = close;
            d.Finish();
            d.ShowDialog(this);
            d.Dispose();
            if (currentPage == ADMIN_PAGE) RefreshAdmin();
        }

        Panel BuildAdminPage()
        {
            Panel p = NewPage(L("pg_ad_h"), L("pg_ad_hint"), 362);

            bool op = AdminApi.Key != "";   // Betreiber (mit Admin-Passwort)
            HackButton rf = new HackButton(L("ad_refresh"), false);
            rf.SetBounds(746 - 112, 20, 112, 30);
            rf.Click += delegate { RefreshAdmin(); };
            p.Controls.Add(rf);
            if (op)
            {
                HackButton lockB = new HackButton(L("ad_lock"), false);
                lockB.SetBounds(746 - 112 - 8 - 84, 20, 84, 30);
                lockB.Click += delegate { LockAdmin(); };
                p.Controls.Add(lockB);
                HackButton mg = new HackButton(L("ad_manage"), false);
                mg.SetBounds(746 - 112 - 8 - 84 - 8 - 140, 20, 140, 30);
                mg.Click += delegate { ManageAccess(); };
                p.Controls.Add(mg);
                tip.SetToolTip(mg, L("ad_manage_tip"));
            }
            adStatus = LblBox(p, "", 400, 58, 346, 18, Theme.Ui(8.5f), Theme.Muted);
            adStatus.TextAlign = ContentAlignment.TopRight;

            // Kennzahlen
            string[] titles = { L("ad_k_online"), L("ad_k_inst"), L("ad_k_active"), L("ad_k_dl") };
            int kw = (722 - 3 * 10) / 4;
            for (int i = 0; i < 4; i++)
            {
                Card c = new Card();
                c.Title = titles[i];
                c.SetBounds(24 + i * (kw + 10), 86, kw, 96);
                p.Controls.Add(c);
                adBig[i] = Lbl(c, "–", 14, 38, Theme.Display(16f), Theme.Text);
                adSub[i] = LblBox(c, "", 16, 72, kw - 24, 16, Theme.Ui(8f), Theme.Muted);
                adSub[i].AutoEllipsis = true;
            }

            // Sitzungen als Tabelle: Name, Anmeldung, Dauer, Version, Tools
            Card ss = new Card();
            ss.Title = L("ad_sess");
            ss.SetBounds(24, 192, 466, 274);
            p.Controls.Add(ss);
            string[] heads = { L("ad_c_name"), L("ad_c_start"), L("ad_c_dur"), L("ad_c_ver"), L("ad_c_tools") };
            for (int c = 0; c < 5; c++)
            {
                LblBox(ss, heads[c], AdColX[c], 44, AdColW[c], 16, Theme.UiSemi(8f), Theme.Muted);
            }
            for (int i = 0; i < 9; i++)
            {
                int y = 66 + i * 22;
                adSessDot[i] = Lbl(ss, "", 12, y, Theme.Ui(8.5f), Theme.Faint);
                for (int c = 0; c < 5; c++)
                {
                    adSess[i, c] = LblBox(ss, "", AdColX[c], y, AdColW[c], 18, Theme.Ui(8.5f), Theme.Text);
                    adSess[i, c].AutoEllipsis = true;
                }
            }

            // Tool-Ranking
            Card tr = new Card();
            tr.Title = L("ad_tools");
            tr.SetBounds(24 + 466 + 10, 192, 246, 274);
            p.Controls.Add(tr);
            for (int i = 0; i < 8; i++)
            {
                int y = 46 + i * 27;
                adToolName[i] = LblBox(tr, "", 16, y, 170, 16, Theme.Ui(8.5f), Theme.Text);
                adToolName[i].AutoEllipsis = true;
                adToolCnt[i] = LblBox(tr, "", 186, y, 44, 16, Theme.UiSemi(8.5f), Theme.Muted);
                adToolCnt[i].TextAlign = ContentAlignment.TopRight;
                Panel bg = new Panel(); bg.SetBounds(16, y + 18, AD_BAR_W + 8, 4); bg.BackColor = Theme.Track; bg.Visible = false; tr.Controls.Add(bg);
                adToolTrack[i] = bg;
                adToolBar[i] = new Panel(); adToolBar[i].SetBounds(0, 0, 0, 4); adToolBar[i].BackColor = Theme.Accent; bg.Controls.Add(adToolBar[i]);
            }

            // RenderAdmin() läuft erst nach dem Skalieren (BuildUi), weil es Breiten in Geräte-Pixeln setzt
            if (AdminApi.LastUpdate < DateTime.Now.AddSeconds(-30)) RefreshAdmin();
            return p;
        }

        // spalten der sitzungstabelle (x und breite, logische pixel)
        static readonly int[] AdColX = { 28, 120, 214, 276, 334 };
        static readonly int[] AdColW = { 86, 88, 54, 52, 116 };

        static string Fmt(long n) { return n.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")); }

        static string ToolTitle(string key)
        {
            string t = I18n.L("t_" + key);
            return t == "t_" + key ? key : t;
        }

        static DateTime Ts(object o)
        {
            DateTime d;
            return DateTime.TryParse(MiniJson.Str(o), System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out d)
                ? DateTime.SpecifyKind(d, DateTimeKind.Utc).ToLocalTime() : DateTime.MinValue;
        }

        void RenderAdmin()
        {
            if (adStatus == null || adStatus.IsDisposed) return;
            Dictionary<string, object> st = AdminApi.Stats, se = AdminApi.Sessions;
            if (AdminApi.LastError != "" && AdminApi.LastError != "wrongkey") adStatus.Text = L("ad_e_net");
            else if (AdminApi.LastUpdate > DateTime.MinValue) adStatus.Text = LF("ad_live", AdminApi.LastUpdate.ToString("HH:mm:ss"));
            else adStatus.Text = L("ad_loading");
            adStatus.ForeColor = AdminApi.LastError != "" ? Theme.Danger : Theme.Muted;
            if (st == null) return;

            Func<string, long> N = delegate (string key) { return MiniJson.Num(MiniJson.Get(st, key)); };
            adBig[0].Text = Fmt(N("online"));
            adSub[0].Text = se != null ? LF("ad_s_online", Fmt(MiniJson.Num(MiniJson.Get(se, "online")))) : L("ad_s_online0");
            adBig[1].Text = Fmt(N("installs"));
            adSub[1].Text = LF("ad_s_inst", Fmt(N("new_today")), Fmt(N("launches")));
            adBig[2].Text = Fmt(N("active_today"));
            adSub[2].Text = LF("ad_s_active", Fmt(N("active_7d")), Fmt(N("active_30d")));
            adBig[3].Text = AdminApi.Downloads >= 0 ? Fmt(AdminApi.Downloads) : "–";
            adSub[3].Text = LF("ad_s_dl", Fmt(N("tool_uses_30d")));

            // Sitzungen
            List<object> rows = se != null ? MiniJson.Get(se, "sessions") as List<object> : null;
            for (int i = 0; i < 9; i++)
            {
                object s = rows != null && i < rows.Count ? rows[i] : null;
                for (int c = 0; c < 5; c++) adSess[i, c].Text = "";
                if (s == null)
                {
                    adSessDot[i].Text = "";
                    if (i == 0)
                    {
                        adSess[0, 0].Width = S(AdColX[4] + AdColW[4] - AdColX[0]);   // hinweis über die ganze zeile
                        adSess[0, 0].Text = se == null ? L("ad_no_sess_fn") : L("ad_no_sess");
                        adSess[0, 0].ForeColor = Theme.Muted;
                    }
                    continue;
                }
                if (i == 0) adSess[0, 0].Width = S(AdColW[0]);
                string status = MiniJson.Str(MiniJson.Get(s, "status"));
                DateTime start = Ts(MiniJson.Get(s, "started_at"));
                DateTime end = Ts(MiniJson.Get(s, "ended_at"));
                if (end == DateTime.MinValue) end = Ts(MiniJson.Get(s, "last_seen"));
                TimeSpan dur = end - start;
                string durTxt = dur.TotalMinutes < 1 ? "< 1 min" : (dur.TotalHours < 1 ? (int)dur.TotalMinutes + " min" : (int)dur.TotalHours + ":" + dur.Minutes.ToString("00") + " h");
                string day = start.Date == DateTime.Today ? L("ad_today") : (start.Date == DateTime.Today.AddDays(-1) ? L("ad_yesterday") : start.ToString("dd.MM."));
                List<object> tools = MiniJson.Get(s, "tools") as List<object>;
                string tl = "";
                if (tools != null) foreach (object t in tools) tl += (tl == "" ? "" : ", ") + ToolTitle(MiniJson.Str(MiniJson.Get(t, "name")));
                bool on = status == "online";
                adSessDot[i].Text = on ? "●" : (status == "lost" ? "○" : "●");
                adSessDot[i].ForeColor = on ? Theme.Ok : (status == "lost" ? Theme.Warn : Theme.Faint);
                string snm = MiniJson.Str(MiniJson.Get(s, "name"));
                adSess[i, 0].Text = snm == "" ? MiniJson.Str(MiniJson.Get(s, "install")) : snm;
                adSess[i, 1].Text = day + " " + start.ToString("HH:mm");
                adSess[i, 2].Text = durTxt;
                adSess[i, 3].Text = MiniJson.Str(MiniJson.Get(s, "version"));
                adSess[i, 4].Text = tl == "" ? "–" : tl;
                for (int c = 0; c < 5; c++) adSess[i, c].ForeColor = on || c == 0 ? Theme.Text : Theme.Muted;
            }

            // Tool-Ranking (30 Tage) – die Platzierung ist eine echte Reihenfolge
            List<object> tr = MiniJson.Get(st, "tools") as List<object>;
            long max = 1;
            if (tr != null) foreach (object t in tr) max = Math.Max(max, MiniJson.Num(MiniJson.Get(t, "count")));
            for (int i = 0; i < 8; i++)
            {
                object t = tr != null && i < tr.Count ? tr[i] : null;
                long c = t != null ? MiniJson.Num(MiniJson.Get(t, "count")) : 0;
                adToolName[i].Text = t != null ? (i + 1) + ". " + ToolTitle(MiniJson.Str(MiniJson.Get(t, "name"))) : (i == 0 ? L("ad_no_tools") : "");
                adToolName[i].ForeColor = t != null ? Theme.Text : Theme.Muted;
                adToolCnt[i].Text = t != null ? Fmt(c) : "";
                adToolBar[i].Width = t != null ? Math.Max(S(2), (int)(S(AD_BAR_W + 8) * c / max)) : 0;
                adToolTrack[i].Visible = t != null;
            }
        }

        // =================================================================
        //  Updates (v4.5)
        // =================================================================
        Label upStatus;
        HackButton upButton;

        void CheckUpdates(bool manual)
        {
            if (manual) RefreshUpdateCard();
            Updater.Check(delegate
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    if (Updater.State == 3)
                    {
                        Log(LF("log_up_new", Updater.Latest), K_ACC);
                        if (side != null && !side.IsDisposed) { side.UpdateText = LF("up_notice", Updater.Latest); side.Invalidate(); }
                    }
                    else if (manual && Updater.State == 2) Log(LF("log_up_ok", Telemetry.VERSION), K_OK);
                    else if (manual && Updater.State == 4) Log(L("log_up_err"), K_WARN);
                    RefreshUpdateCard();
                });
            });
            if (manual) RefreshUpdateCard();
        }

        void RefreshUpdateCard()
        {
            if (upStatus == null || upStatus.IsDisposed) return;
            int st = Updater.State;
            upStatus.Text = st == 1 ? L("up_checking") : st == 2 ? L("up_ok") : st == 3 ? LF("up_new", Updater.Latest)
                          : st == 4 ? L("up_err") : st == 5 ? LF("up_dl", 0) : L("up_idle");
            upStatus.ForeColor = st == 2 ? Theme.Ok : (st == 3 || st == 5) ? Theme.Warn : Theme.Muted;
            upButton.Text = st == 3 ? (Updater.DownloadUrl != "" ? L("up_btn_install") : L("up_btn_open")) : L("up_btn_check");
            if (st == 3) upButton.SetPrimary(); else upButton.SetSecondary();
            upButton.Enabled = st != 1 && st != 5;
        }

        void UpdateButtonClick()
        {
            if (Updater.State != 3) { CheckUpdates(true); return; }
            if (Updater.DownloadUrl == "")
            {
                try { if (Updater.PageUrl.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase)) OpenUnelevated(Updater.PageUrl); } catch { }
                return;
            }
            DialogResult r = MessageBox.Show(this, LF("up_ask", Updater.Latest, Telemetry.VERSION), L("up_ask_title"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            Log(LF("log_up_dl", Updater.Latest), K_MUTED);
            int lastPct = -1;
            Updater.Download(
                delegate (int pct)
                {
                    if (pct == lastPct || IsDisposed) return;
                    lastPct = pct;
                    BeginInvoke((MethodInvoker)delegate { if (upStatus != null && !upStatus.IsDisposed) upStatus.Text = LF("up_dl", pct); });
                },
                delegate (string file)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (Updater.Install(file))
                        {
                            Log(L("log_up_restart"), K_OK);
                            Application.DoEvents();
                            Close();
                        }
                        else
                        {
                            Updater.State = 3;
                            Log(LF("log_up_fail", "install"), K_ERR);
                            RefreshUpdateCard();
                        }
                    });
                },
                delegate (string err)
                {
                    BeginInvoke((MethodInvoker)delegate { Log(LF("log_up_fail", err.ToLowerInvariant()), K_ERR); RefreshUpdateCard(); });
                });
            RefreshUpdateCard();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            anim.Stop(); moverTimer.Stop(); clickTimer.Stop();
            kbTimer.Stop();
            if (kbHook != IntPtr.Zero) { UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }   // Tastatur nie gesperrt zurücklassen
            if (msHook != IntPtr.Zero) { UnhookWindowsHookEx(msHook); msHook = IntPtr.Zero; }
            if (msHotReg) { UnregisterHotKey(Handle, HK_MOUSEUNLOCK); msHotReg = false; }
            Telemetry.SessionEnd(true);   // Sitzung beim Schließen sauber beenden
            UnregisterHotKey(Handle, HK_MOVER);
            UnregisterHotKey(Handle, HK_CLICKER);
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && user != null)
            {
                int id = m.WParam.ToInt32();
                if (id == HK_MOVER) ToggleMover();
                else if (id == HK_CLICKER) ToggleClicker();
                else if (id == HK_MOUSEUNLOCK) UnlockMouse(false);
            }
            base.WndProc(ref m);
        }

        // läuft alle 250 ms: live-werte jede sekunde, statistik jede minute
        void AnimTick(object sender, EventArgs e)
        {
            animTick++;
            if (animTick % 4 == 0) UpdateMonitor();
            if (animTick % 240 == 0) SendHeartbeat();   // 240 x 250 ms = 60 s
            if (animTick % 120 == 0 && AdminVisible && currentPage == ADMIN_PAGE) RefreshAdmin();   // 30 s
        }

        void SendHeartbeat()
        {
            Telemetry.Heartbeat(OsName(), I18n.Lang, Theme.Current);
            if (user != null)
            {
                EnsureSession();
                Telemetry.SessionPing(I18n.Lang, Theme.Current);
                AdminApi.CheckAllowed(delegate (bool changed)
                {
                    if (!changed || IsDisposed || !IsHandleCreated || AdminApi.Unlocked) return;
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (AdminApi.Unlocked) return;
                        if (!AdminApi.Allowed && currentPage == ADMIN_PAGE) currentPage = 0;
                        BuildUi();
                        if (AdminApi.Allowed) Log(L("log_ad_granted"), K_OK);
                    });
                });
            }
        }

        // Startet die Sitzung, sobald die Statistik erlaubt ist (wiederholt es bei Fehlern jede Minute)
        void EnsureSession()
        {
            if (user == null) return;
            if (Telemetry.SessionId == "") Telemetry.NewSession();
            Telemetry.SessionStart(OsName(), I18n.Lang, Theme.Current, sessionAuto, IsAdmin());
        }

        void SetStats(bool on)
        {
            if (!on) Telemetry.SessionEnd(false);
            Store.StatsConsent = on ? 1 : 0;
            Store.SavePrefs(lastEmail, I18n.Lang, Theme.Current);
            Log(L(on ? "log_st_on" : "log_st_off"), K_OK);
            SendHeartbeat();
            BuildUi();
        }

        void SetFx(bool on)
        {
            Store.FxEnabled = on ? 1 : 0;
            Fx.Enabled = on;
            Store.SavePrefs(lastEmail, I18n.Lang, Theme.Current);
            Log(L(on ? "log_fx_on" : "log_fx_off"), K_OK);
            BuildUi();
        }

        void SetIntro(bool on)
        {
            Store.IntroEnabled = on ? 1 : 0;
            Store.SavePrefs(lastEmail, I18n.Lang, Theme.Current);
            Log(L(on ? "log_intro_on" : "log_intro_off"), K_OK);
            BuildUi();
        }

        static bool IsAdmin()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }

        // ---------------- Tooltip in den Farben der Oberfläche ----------------
        // Kacheln zeigen den echten Befehl (in Consolas), alles andere normale Schrift
        Font TipFont(Control c) { return c is ActionTile ? Theme.Code(9f) : Theme.Ui(9f); }

        void TipPopup(object sender, PopupEventArgs e)
        {
            using (Font f = TipFont(e.AssociatedControl))
            {
                Size sz = TextRenderer.MeasureText(tip.GetToolTip(e.AssociatedControl), f, Size.Empty, TextFormatFlags.NoPrefix);
                e.ToolTipSize = new Size(sz.Width + S(20), sz.Height + S(12));
            }
        }

        void TipDraw(object sender, DrawToolTipEventArgs e)
        {
            e.Graphics.Clear(Theme.Surface);
            using (Pen p = new Pen(Theme.LineStrong)) e.Graphics.DrawRectangle(p, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
            using (Font f = TipFont(e.AssociatedControl))
                TextRenderer.DrawText(e.Graphics, e.ToolTipText, f,
                    new Rectangle(S(10), S(6), e.Bounds.Width - S(12), e.Bounds.Height - S(8)), Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        // =================================================================
        //  Oberfläche (komplett neu aufbauen bei Sprache/Darstellung/Login)
        // =================================================================
        void BuildUi()
        {
            GlowPanel r = new GlowPanel();
            r.SetBounds(0, 0, UIW, UIH);
            r.K = k;
            // muster wie auf den seiten (rechts neben der seitenleiste); bei der anmeldung leuchtet es mittig über dem schriftzug
            r.Origin = new Point(S(user == null ? UIW / 2 - Backdrop.SpotX : PAGEX), 0);
            tip.RemoveAll();
            mCpu = null;
            side = null;
            term = null;
            pages = null;

            if (user == null) BuildLogin(r);
            else BuildMain(r);

            r.Scale(new SizeF(k, k));
            // etwas luft unter dem letzten element, wenn eine seite bis ganz unten gescrollt ist
            if (pages != null) foreach (Panel pg in pages) pg.AutoScrollMargin = new Size(0, S(16));

            SuspendLayout();
            Panel old = root;
            root = r;
            Controls.Add(r);
            if (old != null) { Controls.Remove(old); old.Dispose(); }
            ResumeLayout();
            // die sichtbare seite neu durchrechnen, sobald sie im fenster hängt -> bildlaufleiste stimmt sofort
            if (pages != null && currentPage >= 0 && currentPage < pages.Length) pages[currentPage].PerformLayout();
            if (term != null) foreach (LogLine l in logLines) AppendLog(l);
            if (user != null)
            {
                UpdateMonitor();
                if (adStatus != null) RenderAdmin();
            }
        }

        // ---------------- Hilfen ----------------
        Label Lbl(Control parent, string text, int x, int y, Font f, Color c)
        {
            Label l = new Label();
            l.UseMnemonic = false;   // "&" als zeichen anzeigen (z. b. "maus & tastatur")
            l.Text = text; l.AutoSize = true; l.Font = f; l.ForeColor = c;
            l.BackColor = parent is GlowPanel ? Color.Transparent : parent.BackColor;
            l.Location = new Point(x, y);
            parent.Controls.Add(l);
            return l;
        }

        Label LblBox(Control parent, string text, int x, int y, int w, int h, Font f, Color c)
        {
            Label l = new Label();
            l.UseMnemonic = false;
            l.Text = text; l.AutoSize = false; l.Font = f; l.ForeColor = c;
            l.BackColor = parent is GlowPanel ? Color.Transparent : parent.BackColor;
            l.SetBounds(x, y, w, h);
            parent.Controls.Add(l);
            return l;
        }

        // Eingabefelder: dunkle Fläche mit schmalem Rand
        NumericUpDown Num(Control parent, int x, int y, int w, int min, int max, int val)
        {
            NumericUpDown n = new NumericUpDown();
            n.SetBounds(x, y, w, 26);
            n.Minimum = min; n.Maximum = max; n.Value = Math.Max(min, Math.Min(max, val));
            n.BackColor = Theme.Field; n.ForeColor = Theme.Text;
            n.BorderStyle = BorderStyle.FixedSingle;
            n.Font = Theme.Ui(10f);
            parent.Controls.Add(n);
            Card cd = parent as Card;
            if (cd != null) cd.Watch(n);
            return n;
        }

        ComboBox Combo(Control parent, int x, int y, int w, int sel, params string[] items)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Flat; c.BackColor = Theme.Field; c.ForeColor = Theme.Text;
            c.Font = Theme.Ui(9.5f);
            c.SetBounds(x, y, w, 26);
            c.Items.AddRange(items);
            c.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, sel));
            parent.Controls.Add(c);
            Card cd = parent as Card;
            if (cd != null) cd.Watch(c);
            return c;
        }

        RadioButton Radio(Control parent, string text, int x, int y, int w, bool on)
        {
            RadioButton r = new RadioButton();
            r.Text = text; r.SetBounds(x, y, w, 24);
            r.UseMnemonic = false;
            r.Font = Theme.Ui(9.5f);
            r.ForeColor = Theme.Text; r.BackColor = parent.BackColor;
            r.FlatStyle = FlatStyle.Flat; r.FlatAppearance.BorderColor = Theme.LineStrong;
            r.Checked = on;
            parent.Controls.Add(r);
            return r;
        }

        TextBox Input(Control parent, int x, int y, int w, bool password)
        {
            TextBox t = new TextBox();
            t.BorderStyle = BorderStyle.None;   // den rand zeichnet die karte (leuchtet bei fokus)
            t.Font = Theme.Ui(10.5f);
            t.BackColor = Theme.Field;
            t.ForeColor = Theme.Text;
            t.SetBounds(x + 9, y + 5, w - 18, 19);
            if (password) t.UseSystemPasswordChar = true;
            parent.Controls.Add(t);
            Card c = parent as Card;
            if (c != null) c.Watch(t);
            return t;
        }

        Label FieldLabel(Control parent, string text, int x, int y)
        {
            return Lbl(parent, text, x, y, Theme.Ui(9f), Theme.Text);
        }

        // Status-Plakette oben rechts in einer Karte ("Aktiv" / "Aus")
        LedChip Badge(Control parent, int cardWidth)
        {
            LedChip b = new LedChip();
            b.SetBounds(cardWidth - 16 - 130, 10, 130, 24);
            b.BackColor = parent.BackColor;
            parent.Controls.Add(b);
            return b;
        }

        void SetBadge(LedChip b, bool on, string text)
        {
            if (b == null || b.IsDisposed) return;
            b.On = on; b.Text = text; b.Invalidate();
        }

        // Seite: große Überschrift aus Folie und ein Satz dazu, Inhalt ab y = 86
        Panel NewPage(string heading, string hint, int hintW = 722)
        {
            GlowPanel p = new GlowPanel();
            p.SetBounds(PAGEX, PAGEY, PAGEW, PAGEH);
            p.K = k;
            p.AutoScroll = true;
            DarkScroll(p);
            PageHead h = new PageHead();
            h.Title = heading; h.Hint = hint; h.HintWidth = hintW;
            h.SetBounds(0, 0, 24 + hintW, 80);
            p.Controls.Add(h);
            return p;
        }

        int AddTiles(Panel p, Tool[] tools, int cols, int y0, int h, int glyph)
        {
            int gap = 8, totalW = 722;
            int w = (totalW - (cols - 1) * gap) / cols;

            // Kachelhöhe an die längste Beschreibung anpassen, damit kein Satz abgeschnitten wird
            int textW = w - ActionTile.TextX - ActionTile.IconRoom;
            TextFormatFlags mf = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
            using (Font fs = Theme.Ui(9f))
            {
                foreach (Tool tool in tools)
                {
                    // MeasureText arbeitet in Geräte-Pixeln -> Breite mit k hoch-, Höhe mit k zurückrechnen
                    Size sz = TextRenderer.MeasureText(tool.Desc, fs, new Size((int)(textW * k), 100000), mf);
                    int need = ActionTile.DescY + (int)Math.Ceiling(sz.Height / k) + ActionTile.PadBottom;
                    if (need > h) h = need;
                }
            }

            int rows = (tools.Length + cols - 1) / cols;
            for (int i = 0; i < tools.Length; i++)
            {
                Tool tool = tools[i];
                ActionTile t = new ActionTile(tool.Title, tool.Desc);
                t.Warn = tool.Warn;
                t.Icon = tool.Key == "lockscreen" ? Glyph.Lock : glyph;
                t.SetBounds(24 + (i % cols) * (w + gap), y0 + (i / cols) * (h + gap), w, h);
                t.Click += delegate { Telemetry.Track(tool.Key); tool.Run(); };
                tip.SetToolTip(t, Regex.Replace(tool.Cmd, @"(?m)^\$ ", ""));
                p.Controls.Add(t);
            }
            return y0 + rows * (h + gap);
        }

        // ---------------- Verlauf ----------------
        class LogLine { public DateTime At; public string Text; public int Kind; }

        void Log(string msg, int kind)
        {
            LogLine l = new LogLine();
            l.At = DateTime.Now; l.Text = msg; l.Kind = kind;
            logLines.Add(l);
            if (logLines.Count > 200) logLines.RemoveAt(0);
            AppendLog(l);
        }

        Color KindColor(int kind)
        {
            switch (kind)
            {
                case K_MUTED: return Theme.Muted;
                case K_WARN: return Theme.Warn;
                case K_ERR: return Theme.Danger;
                default: return Theme.Text;   // K_OK und K_ACC: farbig nur, was etwas bedeutet
            }
        }

        void AppendLog(LogLine l)
        {
            if (term == null || term.IsDisposed) return;
            term.SelectionStart = term.TextLength;
            term.SelectionLength = 0;
            term.SelectionColor = Theme.Faint;
            term.AppendText((term.TextLength > 0 ? "\n" : "") + l.At.ToString("HH:mm") + "   ");
            term.SelectionStart = term.TextLength;
            term.SelectionLength = 0;
            term.SelectionColor = KindColor(l.Kind);
            term.AppendText(l.Text);
            term.SelectionStart = term.TextLength;
            term.ScrollToCaret();
        }

        // =================================================================
        //  Login / Registrierung / Passwort vergessen
        // =================================================================
        int authMode;          // 0 = Anmelden, 1 = Registrieren, 2 = Passwort vergessen
        string authInfo = "";  // grüne Info-Zeile (z. B. nach dem Zurücksetzen)

        void BuildLogin(Panel r)
        {
            AcceptButton = null;

            // Sprache oben rechts: ein Link auf die jeweils andere Sprache
            HackButton lg = new HackButton(I18n.Lang == 0 ? "English" : "Deutsch", false);
            lg.SetLink();
            lg.TextAlign = ContentAlignment.MiddleRight;
            lg.SetBounds(UIW - 24 - 120, 14, 120, 26);
            lg.Click += delegate { SetLanguage(I18n.Lang == 0 ? 1 : 0); };
            r.Controls.Add(lg);

            const int P = 28, cw = 420, fw = cw - 2 * P, step = 58;
            int ch = authMode == 0 ? 394 : (authMode == 1 ? 510 : 482);
            int top = (UIH - (60 + ch)) / 2;

            // Werkzeugkasten-Zeichen und Schriftzug aus Folie über der Karte
            BrandMark brand = new BrandMark();
            brand.SetBounds((UIW - 360) / 2, top - 8, 360, 56);
            r.Controls.Add(brand);

            Card c = new Card();
            c.SetBounds((UIW - cw) / 2, top + 60, cw, ch);
            r.Controls.Add(c);

            Lbl(c, authMode == 0 ? L("login_title") : (authMode == 1 ? L("reg_title") : L("forgot_title")), P - 1, 22, Theme.Display(14f), Theme.Text);
            LblBox(c, authMode == 0 ? L("login_sub") : (authMode == 1 ? L("reg_sub") : L("forgot_sub")), P, 58, fw, 20, Theme.Ui(9.5f), Theme.Muted).AutoEllipsis = true;

            int y = 96;
            FieldLabel(c, L("f_email"), P, y);
            TextBox tbEmail = Input(c, P, y + 19, fw, false);
            tbEmail.Text = lastEmail;
            y += step;

            TextBox tbCode = null, tbPw, tbPw2 = null, tbName = null;
            if (authMode == 2)
            {
                FieldLabel(c, L("f_code"), P, y);
                tbCode = Input(c, P, y + 19, fw, false);
                tbCode.CharacterCasing = CharacterCasing.Upper;
                y += step;
                FieldLabel(c, L("f_newpw"), P, y);
                tbPw = Input(c, P, y + 19, fw, true);
                y += step;
                FieldLabel(c, L("f_pw2"), P, y);
                tbPw2 = Input(c, P, y + 19, fw, true);
                y += step;
            }
            else if (authMode == 1)
            {
                FieldLabel(c, L("f_name"), P, y);
                tbName = Input(c, P, y + 19, fw, false);
                y += step;
                FieldLabel(c, L("f_pw"), P, y);
                tbPw = Input(c, P, y + 19, fw, true);
                y += step;
                FieldLabel(c, L("f_pw2"), P, y);
                tbPw2 = Input(c, P, y + 19, fw, true);
                y += step;
            }
            else
            {
                FieldLabel(c, L("f_pw"), P, y);
                tbPw = Input(c, P, y + 19, fw, true);
                y += step;
            }
            y -= 4;   // unter dem letzten feld etwas weniger abstand

            HackCheck remember = null;
            if (authMode != 2)
            {
                remember = new HackCheck(L("remember"));
                remember.SetBounds(P, y, 190, 24);   // endet vor "passwort vergessen?" (rechts, 170 breit)
                c.Controls.Add(remember);
                if (authMode == 0)
                {
                    HackButton fg = new HackButton(L("forgot_link"), false);
                    fg.SetLink();
                    fg.TextAlign = ContentAlignment.MiddleRight;
                    fg.SetBounds(cw - P - 170, y - 1, 170, 26);
                    fg.Click += delegate { authMode = 2; authInfo = ""; lastEmail = tbEmail.Text.Trim(); BuildUi(); };
                    c.Controls.Add(fg);
                }
                y += 28;
            }

            Label err = LblBox(c, authInfo, P, y, fw, 20, Theme.Ui(9f), authInfo.Length > 0 ? Theme.Ok : Theme.Danger);
            err.AutoEllipsis = true;
            authInfo = "";

            HackButton go = new HackButton(authMode == 0 ? L("btn_login") : (authMode == 1 ? L("btn_reg") : L("btn_reset")), true);
            go.Font = Theme.UiSemi(10f);
            go.SetBounds(P, y + 24, fw, 36);
            c.Controls.Add(go);
            AcceptButton = go;

            HackButton sw = new HackButton(authMode == 0 ? L("to_reg") : (authMode == 1 ? L("to_login") : L("back_login")), false);
            sw.SetLink();
            sw.SetBounds(P, y + 68, fw, 26);
            sw.Click += delegate { authMode = authMode == 0 ? 1 : 0; authInfo = ""; lastEmail = tbEmail.Text.Trim(); BuildUi(); };
            c.Controls.Add(sw);

            Label note = LblBox(c, L("local_note"), P, y + 102, fw, 34, Theme.Ui(8.5f), Theme.Faint);
            note.TextAlign = ContentAlignment.TopCenter;

            Label credit = LblBox(r, LF("credit", Telemetry.VERSION, CREATOR), 0, UIH - 30, UIW, 18, Theme.Ui(8.5f), Theme.Faint);
            credit.TextAlign = ContentAlignment.MiddleCenter;

            go.Click += delegate
            {
                err.ForeColor = Theme.Danger;
                string email = tbEmail.Text.Trim().ToLowerInvariant();
                string pw = tbPw.Text;
                if (!Regex.IsMatch(email, @"^[^@\s\t]+@[^@\s\t]+\.[^@\s\t]{2,}$")) { err.Text = L("e_email"); return; }
                Cursor = Cursors.WaitCursor;
                try
                {
                    if (authMode == 1)
                    {
                        // ---- Registrieren ----
                        string name = tbName.Text.Trim();
                        if (name.Length < 2 || name.Length > 24) { err.Text = L("e_name"); return; }
                        if (pw.Length < 8) { err.Text = L("e_pw_len"); return; }
                        if (pw != tbPw2.Text) { err.Text = L("e_pw_match"); return; }
                        if (FindAccount(email) != null) { err.Text = L("e_exists"); return; }
                        Account a = Store.Create(email, pw, I18n.Lang, Theme.Current, name);
                        string code = Store.NewRecoveryCode(a);
                        accounts.Add(a);
                        try { Store.Save(accounts); }
                        catch (Exception ex) { accounts.Remove(a); err.Text = L("e_save") + ex.Message; return; }
                        Cursor = Cursors.Default;
                        ShowRecoveryCode(code);
                        SignIn(a, true, remember.Checked);
                    }
                    else if (authMode == 2)
                    {
                        // ---- Passwort zurücksetzen ----
                        Account a = FindAccount(email);
                        if (a != null && string.IsNullOrEmpty(a.RecHash)) { err.Text = L("e_nocode"); return; }
                        if (a == null || !Store.VerifyRecovery(a, tbCode.Text)) { err.Text = L("e_code"); return; }
                        if (pw.Length < 8) { err.Text = L("e_pw_len"); return; }
                        if (pw != tbPw2.Text) { err.Text = L("e_pw_match"); return; }
                        Store.SetPassword(a, pw);
                        Store.ClearRemember(a);
                        string code = Store.NewRecoveryCode(a);
                        try { Store.Save(accounts); }
                        catch (Exception ex) { err.Text = L("e_save") + ex.Message; return; }
                        Cursor = Cursors.Default;
                        ShowRecoveryCode(code);
                        authMode = 0;
                        SignIn(a, false, false);
                        Log(L("log_pw_reset"), K_OK);
                    }
                    else
                    {
                        // ---- Anmelden ----
                        Account a = FindAccount(email);
                        if (a == null || !Store.Verify(a, pw)) { err.Text = L("e_login"); tbPw.Clear(); tbPw.Focus(); return; }
                        SignIn(a, false, remember.Checked);
                    }
                }
                finally { Cursor = Cursors.Default; }
            };

            if (authMode == 0 && lastEmail.Length > 0) tbPw.Select();
            else if (authMode == 2 && lastEmail.Length > 0) tbCode.Select();
            else tbEmail.Select();
        }

        Account FindAccount(string email)
        {
            foreach (Account a in accounts) if (a.Email == email) return a;
            return null;
        }

        // remember: true = merken, false = vergessen, null = unverändert lassen (Auto-Login)
        void SignIn(Account a, bool isNew, bool? remember)
        {
            Telemetry.SessionEnd(false);      // evtl. alte Sitzung beenden
            user = a;
            Telemetry.UserName = a.Name ?? "";
            AdminApi.LoadFor(a.Email); AdminApi.Allowed = false;
            Telemetry.NewSession();
            sessionAuto = remember == null;
            lastEmail = a.Email;
            I18n.Lang = a.Lang == 1 ? 1 : 0;
            Theme.Apply(a.Theme);
            Store.SavePrefs(lastEmail, I18n.Lang, Theme.Current);
            if (remember == true) { Store.IssueRemember(a); SaveAccountsQuiet(); }
            else if (remember == false && !string.IsNullOrEmpty(a.RememberHash)) { Store.ClearRemember(a); SaveAccountsQuiet(); }
            ApplyColors();
            currentPage = 0;
            logLines.Clear();
            Log(LF("log_init", Telemetry.VERSION), K_MUTED);
            if (!IsAdmin()) Log(L("log_admin_no"), K_WARN);
            Log(hotF7 ? L("log_hk_ck") : LF("log_hk_fail", "F7"), hotF7 ? K_MUTED : K_WARN);
            Log(hotF8 ? L("log_hk_mv") : LF("log_hk_fail", "F8"), hotF8 ? K_MUTED : K_WARN);
            Log(LF(isNew ? "log_register" : "log_login", a.Email), K_OK);
            if (remember == null) Log(L("log_auto"), K_MUTED);
            if (string.IsNullOrEmpty(a.RecHash)) Log(L("log_no_code"), K_WARN);
            EnsureSession();
            BuildUi();
        }

        void SignOut()
        {
            moverTimer.Stop();
            SetThreadExecutionState(0x80000000);   // Ruhemodus wieder normal erlauben
            clickTimer.Stop();
            Telemetry.SessionEnd(false);
            Store.ClearRemember(user);
            SaveAccountsQuiet();
            user = null;
            AdminApi.Key = ""; AdminApi.Allowed = false; AdminApi.Access = null;
            AdminApi.Stats = null; AdminApi.Sessions = null; AdminApi.LastUpdate = DateTime.MinValue;
            authMode = 0;
            logLines.Clear();
            BuildUi();
        }

        // ---------------- Dialoge ----------------
        void ShowRecoveryCode(string code)
        {
            DarkDialog d = new DarkDialog(L("rc_title"), 460, 300, k);
            LblBox(d.Root, L("rc_text"), 16, 52, 428, 54, Theme.Ui(9.5f), Theme.Text);
            Card box = new Card();
            box.SetBounds(16, 112, 428, 64);
            d.Root.Controls.Add(box);
            Label lc = LblBox(box, code, 8, 8, 412, 48, Theme.Code(18f, true), Theme.Text);
            lc.TextAlign = ContentAlignment.MiddleCenter;

            HackButton cp = new HackButton(L("rc_copy"), false);
            cp.SetBounds(16, 192, 206, 34);
            cp.Click += delegate { try { Clipboard.SetText(code); cp.Text = L("rc_copied"); } catch { } };
            d.Root.Controls.Add(cp);
            HackButton ok = new HackButton(L("rc_ok"), true);
            ok.SetBounds(238, 192, 206, 34);
            ok.Click += delegate { d.DialogResult = DialogResult.OK; };
            d.Root.Controls.Add(ok);
            LblBox(d.Root, L("rc_hint"), 16, 240, 428, 44, Theme.Ui(8.5f), Theme.Muted);

            d.AcceptButton = ok;
            d.Finish();
            d.ShowDialog(this);
            d.Dispose();
        }

        // Fragt Passwortfelder ab; validate gibt null (ok) oder eine Fehlermeldung zurück
        string[] Prompt(string title, string intro, string[] labels, string okText, Func<string[], string> validate, bool mask = true)
        {
            int n = labels.Length;
            int h = 96 + n * 58 + 78;
            DarkDialog d = new DarkDialog(title, 420, h, k);
            LblBox(d.Root, intro, 16, 52, 388, 36, Theme.Ui(9.5f), Theme.Muted);
            TextBox[] tbs = new TextBox[n];
            int y = 96;
            for (int i = 0; i < n; i++)
            {
                FieldLabel(d.Root, labels[i], 16, y);
                tbs[i] = Input(d.Root, 16, y + 19, 388, mask);
                y += 58;
            }
            Label err = LblBox(d.Root, "", 16, y - 2, 388, 20, Theme.Ui(9f), Theme.Danger);

            HackButton cancel = new HackButton(L("cancel"), false);
            cancel.SetBounds(16, y + 24, 186, 34);
            cancel.Click += delegate { d.DialogResult = DialogResult.Cancel; };
            d.Root.Controls.Add(cancel);
            HackButton ok = new HackButton(okText, true);
            ok.SetBounds(218, y + 24, 186, 34);
            d.Root.Controls.Add(ok);

            string[] result = null;
            ok.Click += delegate
            {
                string[] v = new string[n];
                for (int i = 0; i < n; i++) v[i] = tbs[i].Text;
                string e = validate(v);
                if (e != null) { err.Text = e; return; }
                result = v;
                d.DialogResult = DialogResult.OK;
            };
            d.AcceptButton = ok;
            d.CancelButton = cancel;
            d.Finish();
            if (n > 0) d.Shown += delegate { tbs[0].Select(); };
            d.ShowDialog(this);
            d.Dispose();
            return result;
        }

        void ChangePassword()
        {
            string[] v = Prompt(L("chpw"), L("chpw_intro"), new string[] { L("f_oldpw"), L("f_newpw"), L("f_pw2") }, L("chpw_ok"),
                delegate (string[] x)
                {
                    if (!Store.Verify(user, x[0])) return L("e_oldpw");
                    if (x[1].Length < 8) return L("e_pw_len");
                    if (x[1] != x[2]) return L("e_pw_match");
                    return null;
                });
            if (v == null) return;
            bool remembered = !string.IsNullOrEmpty(user.RememberHash);
            Store.SetPassword(user, v[1]);
            if (remembered) Store.IssueRemember(user);   // dieses Gerät bleibt angemeldet
            SaveAccountsQuiet();
            Log(L("log_pw_changed"), K_OK);
        }

        void ChangeName()
        {
            string[] v = Prompt(L("chname"), L("chname_intro"), new string[] { L("f_name") }, L("chname_ok"),
                delegate (string[] x) { string n = x[0].Trim(); return (n.Length < 2 || n.Length > 24) ? L("e_name") : null; }, false);
            if (v == null) return;
            user.Name = v[0].Trim();
            Telemetry.UserName = user.Name;
            SaveAccountsQuiet();
            Telemetry.SetName();
            Log(L("log_name"), K_OK);
            BuildUi();
        }

        void NewRecoveryCode()
        {
            string[] v = Prompt(L("newcode_t"), L("newcode_intro"), new string[] { L("f_oldpw") }, L("newcode_ok"),
                delegate (string[] x) { return Store.Verify(user, x[0]) ? null : L("e_oldpw"); });
            if (v == null) return;
            string code = Store.NewRecoveryCode(user);
            SaveAccountsQuiet();
            ShowRecoveryCode(code);
            Log(L("log_code_new"), K_OK);
            BuildUi();
        }

        void SetLanguage(int lang)
        {
            I18n.Lang = lang;
            if (user != null) { user.Lang = lang; SaveAccountsQuiet(); }
            Store.SavePrefs(lastEmail, I18n.Lang, Theme.Current);
            if (user != null) Log(L("log_lang"), K_OK);
            BuildUi();
        }

        void SetTheme(int theme)
        {
            Theme.Apply(theme);
            if (user != null) { user.Theme = theme; SaveAccountsQuiet(); }
            Store.SavePrefs(lastEmail, I18n.Lang, Theme.Current);
            ApplyColors();
            Log(LF("log_theme", L("th" + theme)), K_OK);
            BuildUi();
        }

        void SaveAccountsQuiet()
        {
            try { Store.Save(accounts); } catch { }
        }

        // =================================================================
        //  Hauptbereich
        // =================================================================
        void BuildMain(Panel r)
        {
            AcceptButton = null;
            List<Panel> pl = new List<Panel> { BuildToolsPage(), BuildSecurityPage(), BuildNetworkPage(), BuildSystemPage(), BuildOptimizePage(), BuildKeyboardPage(), BuildFilesPage(), BuildPrivacyPage(), BuildSettingsPage() };
            adStatus = null;
            if (AdminVisible) pl.Add(BuildAdminPage());
            pages = pl.ToArray();
            if (currentPage >= pages.Length) currentPage = 0;
            foreach (Panel p in pages) r.Controls.Add(p);
            BuildSide(r);
            BuildTerminal(r);
            ShowPage(currentPage, false);
        }

        // Seitenleiste links: Konto, Bereiche, unten Live-Werte und Hinweise
        void BuildSide(Panel r)
        {
            side = new SideBar();
            side.Dpi = k;
            side.SetBounds(0, 0, SIDEW, UIH);
            List<string> nm = new List<string> { L("nav_tools"), L("nav_sec"), L("nav_net"), L("nav_sys"), L("nav_opt"), L("nav_kbd"), L("nav_files"), L("nav_priv"), L("nav_set") };
            List<int> ic = new List<int> { Glyph.Tools, Glyph.Shield, Glyph.Net, Glyph.Chip, Glyph.Gauge, Glyph.Keys, Glyph.File, Glyph.Eye, Glyph.Gear };
            if (AdminVisible) { nm.Add(L("nav_admin")); ic.Add(Glyph.Key); }
            side.Items = nm.ToArray();
            side.Icons = ic.ToArray();
            side.SplitBefore = 8;
            side.UserName = string.IsNullOrEmpty(user.Name) ? user.Email.Split('@')[0] : user.Name;
            side.UserMail = user.Email;
            side.NotAdmin = !IsAdmin();
            side.NotAdminText = L("no_admin");
            side.Credit = LF("credit", Telemetry.VERSION, CREATOR);
            side.UpdateText = Updater.State == 3 || Updater.State == 5 ? LF("up_notice", Updater.Latest) : "";
            side.Cpu = cpuNow; side.Ram = ramNow; side.Online = Telemetry.Online;
            side.OnlineText = Telemetry.Online >= 0 ? LF("online_n", Telemetry.Online) : "";
            side.ItemClick += delegate (int i) { ShowPage(i); };
            side.AccountClick += delegate { ShowPage(8); };
            side.UpdateClick += delegate { ShowPage(8); };
            side.HotChanged += delegate (int h)
            {
                // tooltip mit tastenkürzel (strg+1 … strg+0) für den bereich unter der maus
                string t = h >= 0 ? LF("nav_key", (h + 1) % 10) + (h == ADMIN_PAGE ? "\n" + L("ad_nav_tip") : "")
                         : h == -2 ? L("acc_tip") : h == -3 ? L("up_tip") : "";
                tip.Hide(side);
                tip.SetToolTip(side, t);
            };
            r.Controls.Add(side);
        }

        void ShowPage(int index) { ShowPage(index, true); }

        void ShowPage(int index, bool animate)
        {
            if (pages == null || index < 0 || index >= pages.Length) return;
            currentPage = index;
            for (int i = 0; i < pages.Length; i++) pages[i].Visible = i == index;
            if (side != null) side.Select(index, animate);
        }

        // Verlauf unter der Seite: Uhrzeit und was passiert ist
        void BuildTerminal(Panel r)
        {
            Card c = new Card();
            c.Title = L("term_title");
            c.SetBounds(PAGEX + 24, LOGY, PAGEW - 48, UIH - 16 - LOGY);

            term = new RichTextBox();
            term.SetBounds(16, 38, c.Width - 32, c.Height - 38 - 10);
            term.BackColor = Theme.Surface;
            term.ForeColor = Theme.Text;
            term.BorderStyle = BorderStyle.None;
            term.ReadOnly = true;
            term.DetectUrls = false;
            term.Font = Theme.Ui(9f);
            term.ScrollBars = RichTextBoxScrollBars.None;   // mit dem Mausrad scrollbar
            term.TabStop = false;
            c.Controls.Add(term);
            // die zeilen kommen erst in BuildUi dazu, wenn das feld im fenster hängt und seine echte breite hat

            r.Controls.Add(c);
        }

        // =================================================================
        //  Externe Tools: Auto-Clicker und Mausbeweger
        // =================================================================
        Panel BuildToolsPage()
        {
            Panel p = NewPage(L("pg_tools_h"), L("pg_tools_hint"));
            const int top = 86, fw = 722, colL = 16, colR = 376, colW = 330;

            // vorhandene auswahl merken (bei sprach-/darstellungswechsel)
            int ckB = ckButtonSel != null ? ckButtonSel.SelectedIndex : 0;
            int ckT = ckType != null ? ckType.SelectedIndex : 0;
            int vH = ckH != null ? (int)ckH.Value : 0;
            int vM = ckM != null ? (int)ckM.Value : 0;
            int vS = ckS != null ? (int)ckS.Value : 0;
            int vMs = ckMs != null ? (int)ckMs.Value : 100;
            int vRep = ckRepCount != null ? (int)ckRepCount.Value : 10;
            bool repN = ckRepN != null && ckRepN.Checked;
            bool posFix = ckPosFix != null && ckPosFix.Checked;
            int vPx = ckPosX != null ? (int)ckPosX.Value : 0;
            int vPy = ckPosY != null ? (int)ckPosY.Value : 0;

            // ---- Auto-Clicker ----
            Card ck = new Card();
            ck.Title = L("ck_title");
            ck.SetBounds(24, top, fw, 324);
            p.Controls.Add(ck);

            ckBadge = Badge(ck, fw);
            LblBox(ck, L("ck_desc"), 16, 40, 560, 36, Theme.Ui(9.5f), Theme.Muted);

            // links oben: klick-intervall (std/min/sek/ms)
            FieldLabel(ck, L("ck_interval"), colL, 84);
            int fwi = (colW - 3 * 8) / 4;     // vier felder
            ckH  = Num(ck, colL + 0 * (fwi + 8), 104, fwi, 0, 23, vH);
            ckM  = Num(ck, colL + 1 * (fwi + 8), 104, fwi, 0, 59, vM);
            ckS  = Num(ck, colL + 2 * (fwi + 8), 104, fwi, 0, 59, vS);
            ckMs = Num(ck, colL + 3 * (fwi + 8), 104, fwi, 0, 999, vMs);
            Lbl(ck, L("ck_u_h"),  colL + 0 * (fwi + 8) + 2, 132, Theme.Ui(8.5f), Theme.Muted);
            Lbl(ck, L("ck_u_m"),  colL + 1 * (fwi + 8) + 2, 132, Theme.Ui(8.5f), Theme.Muted);
            Lbl(ck, L("ck_u_s"),  colL + 2 * (fwi + 8) + 2, 132, Theme.Ui(8.5f), Theme.Muted);
            Lbl(ck, L("ck_u_ms"), colL + 3 * (fwi + 8) + 2, 132, Theme.Ui(8.5f), Theme.Muted);

            // links unten: maustaste + klick-art
            int half = (colW - 12) / 2;
            FieldLabel(ck, L("ck_button"), colL, 160);
            ckButtonSel = Combo(ck, colL, 180, half, ckB, L("ck_left"), L("ck_middle"), L("ck_right"));
            FieldLabel(ck, L("ck_type"), colL + half + 12, 160);
            ckType = Combo(ck, colL + half + 12, 180, half, ckT, L("ck_single"), L("ck_double"));

            // rechts oben: wiederholung (eigenes panel = eigene radio-gruppe)
            FieldLabel(ck, L("ck_rep"), colR, 84);
            Card repPanel = new Card();
            repPanel.Flat = true;
            repPanel.SetBounds(colR, 102, colW, 54);
            ck.Controls.Add(repPanel);
            ckRepN = Radio(repPanel, "", 0, 2, 22, repN);
            ckRepCount = Num(repPanel, 26, 2, 80, 1, 1000000, vRep);
            Lbl(repPanel, L("ck_rep_n"), 112, 5, Theme.Ui(9.5f), Theme.Text);
            ckRepUntil = Radio(repPanel, L("ck_rep_until"), 0, 30, colW - 10, !repN);

            // rechts unten: ziel-position (eigenes panel = eigene radio-gruppe)
            FieldLabel(ck, L("ck_pos"), colR, 160);
            Card posPanel = new Card();
            posPanel.Flat = true;
            posPanel.SetBounds(colR, 178, colW, 86);
            ck.Controls.Add(posPanel);
            ckPosCur = Radio(posPanel, L("ck_pos_cur"), 0, 2, colW - 10, !posFix);
            ckPosFix = Radio(posPanel, L("ck_pos_fix"), 0, 28, 130, posFix);
            ckPickBtn = new HackButton(L("ck_pick"), false);
            ckPickBtn.SetBounds(134, 27, 120, 26);
            ckPickBtn.Click += delegate { PickClickPoint(); };
            posPanel.Controls.Add(ckPickBtn);
            ckPosX = Num(posPanel, 0, 58, 90, 0, 32000, vPx);
            Lbl(posPanel, "X", 94, 61, Theme.Ui(9f), Theme.Muted);
            ckPosY = Num(posPanel, 112, 58, 90, 0, 32000, vPy);
            Lbl(posPanel, "Y", 206, 61, Theme.Ui(9f), Theme.Muted);

            ckType.SelectedIndexChanged += delegate { UpdateClickerUi(); };
            ckH.ValueChanged += delegate { UpdateClickerUi(); };
            ckM.ValueChanged += delegate { UpdateClickerUi(); };
            ckS.ValueChanged += delegate { UpdateClickerUi(); };
            ckMs.ValueChanged += delegate { UpdateClickerUi(); };

            // start/stopp + zähler
            ckButton = new HackButton("", true);
            ckButton.SetBounds(colL, 274, 200, 34);
            ckButton.Click += delegate { ToggleClicker(); };
            ck.Controls.Add(ckButton);
            ckStats1 = Lbl(ck, "", colR, 274, Theme.Ui(9.5f), Theme.Text);
            ckStats2 = Lbl(ck, "", colR, 293, Theme.Ui(9f), Theme.Muted);
            UpdateClickerUi();

            // ---- Mausbeweger ----
            int mvSel = mvMode != null ? mvMode.SelectedIndex : 0;
            int mvVal = mvInterval != null ? (int)mvInterval.Value : 15;
            Card mv = new Card();
            mv.Title = L("mv_title");
            mv.SetBounds(24, top + 324 + 16, fw, 196);
            p.Controls.Add(mv);

            mvBadge = Badge(mv, fw);
            LblBox(mv, L("mv_desc"), 16, 40, 560, 36, Theme.Ui(9.5f), Theme.Muted);

            FieldLabel(mv, L("mv_interval"), colL, 84);
            mvInterval = Num(mv, colL, 104, 150, 1, 3600, mvVal);
            FieldLabel(mv, L("mv_mode"), colR, 84);
            mvMode = Combo(mv, colR, 104, colW, mvSel, L("mv_mode0"), L("mv_mode1"));

            mvButton = new HackButton("", true);
            mvButton.SetBounds(colL, 146, 200, 34);
            mvButton.Click += delegate { ToggleMover(); };
            mv.Controls.Add(mvButton);
            mvStats1 = Lbl(mv, "", colR, 146, Theme.Ui(9.5f), Theme.Text);
            mvStats2 = Lbl(mv, "", colR, 165, Theme.Ui(9f), Theme.Muted);
            UpdateMoverUi();

            return p;
        }

        void PickClickPoint()
        {
            Form ov = new Form();
            ov.FormBorderStyle = FormBorderStyle.None;
            ov.StartPosition = FormStartPosition.Manual;
            ov.Bounds = SystemInformation.VirtualScreen;
            ov.BackColor = Color.Black;
            ov.Opacity = 0.35;
            ov.TopMost = true;
            ov.ShowInTaskbar = false;
            ov.Cursor = Cursors.Cross;
            ov.KeyPreview = true;
            Label hint = new Label();
            hint.Text = L("ck_pick_hint");
            hint.AutoSize = true;
            hint.Font = Theme.UiSemi(12f);
            hint.ForeColor = Color.White;
            hint.BackColor = Color.FromArgb(40, 40, 40);
            hint.Location = new Point(40, 40);
            ov.Controls.Add(hint);
            ov.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { ov.DialogResult = DialogResult.Cancel; ov.Close(); } };
            ov.MouseDown += delegate (object s, MouseEventArgs e)
            {
                Point pc = Cursor.Position;
                if (ckPosX != null) ckPosX.Value = Math.Max(ckPosX.Minimum, Math.Min(ckPosX.Maximum, pc.X));
                if (ckPosY != null) ckPosY.Value = Math.Max(ckPosY.Minimum, Math.Min(ckPosY.Maximum, pc.Y));
                if (ckPosFix != null) ckPosFix.Checked = true;
                ov.DialogResult = DialogResult.OK;
                ov.Close();
            };
            try { ov.ShowDialog(this); } catch { } finally { ov.Dispose(); }
        }

        // =================================================================
        //  Tastatur-Sperre (zum Reinigen) – Maus bleibt aktiv
        // =================================================================
        IntPtr KbHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && kbLocked) return (IntPtr)1;   // alle Tasten schlucken
            return CallNextHookEx(kbHook, nCode, wParam, lParam);
        }

        void ToggleKeyboard()
        {
            if (kbLocked) UnlockKeyboard(false);
            else LockKeyboard();
        }

        void LockKeyboard()
        {
            if (kbLocked) return;
            if (kbProc == null) kbProc = KbHookProc;   // einmalig, als Feld gehalten
            kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, kbProc, GetModuleHandle(null), 0);
            if (kbHook == IntPtr.Zero) { Log(L("log_kbd_fail"), K_ERR); return; }
            kbLocked = true;
            kbWatch = StartLockWatch();
            kbRemain = kbSeconds != null ? (int)kbSeconds.Value : 60;
            kbTimer.Interval = 1000;
            kbTimer.Start();
            Log(LF("log_kbd_on", kbRemain), K_ACC);
            UpdateKeyboardUi();
        }

        void UnlockKeyboard(bool auto)
        {
            kbTimer.Stop();
            if (kbHook != IntPtr.Zero) { UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }
            if (kbLocked) Log(L(auto ? "log_kbd_auto" : "log_kbd_off"), K_OK);
            kbLocked = false;
            UpdateKeyboardUi();
        }

        // Hat gerade unser eigener Desktop die Eingabe? Bei Strg+Alt+Entf, Sperrbildschirm oder UAC-Abfrage
        // schaltet Windows auf einen gesicherten Desktop um – dann heben wir Maus- und Tastatursperre auf.
        static string DesktopName(IntPtr h)
        {
            if (h == IntPtr.Zero) return null;
            StringBuilder sb = new StringBuilder(256);
            int need;
            return GetUserObjectInformation(h, 2, sb, sb.Capacity * 2, out need) ? sb.ToString() : null;   // 2 = UOI_NAME
        }

        static bool OwnDesktopHasInput()
        {
            IntPtr h = OpenInputDesktop(0, false, 0x0001);   // DESKTOP_READOBJECTS
            if (h == IntPtr.Zero) return false;              // kein Zugriff -> gesicherter Desktop ist aktiv
            try
            {
                string inp = DesktopName(h), own = DesktopName(GetThreadDesktop(GetCurrentThreadId()));
                return inp == null || own == null || string.Equals(inp, own, StringComparison.OrdinalIgnoreCase);
            }
            finally { CloseDesktop(h); }
        }

        // läuft alle 200 ms, solange eine Sperre aktiv ist
        void LockWatchTick(object sender, EventArgs e)
        {
            if (!kbLocked && !msLocked) { lockWatch.Stop(); return; }
            bool ok;
            try { ok = OwnDesktopHasInput(); } catch { ok = true; }
            if (ok) return;
            if (kbLocked && kbWatch) UnlockKeyboard(false);
            if (msLocked && msWatch) UnlockMouse(false);
        }

        // Nur überwachen, wenn die Prüfung beim Sperren funktioniert – sonst würde die Sperre sofort wieder aufgehen.
        bool StartLockWatch()
        {
            bool ok;
            try { ok = OwnDesktopHasInput(); } catch { ok = false; }
            if (ok && !lockWatch.Enabled) lockWatch.Start();
            return ok;
        }

        void KbTick(object sender, EventArgs e)
        {
            kbRemain--;
            if (kbRemain <= 0) { UnlockKeyboard(true); return; }
            UpdateKeyboardUi();
        }

        void UpdateKeyboardUi()
        {
            if (kbButton == null || kbButton.IsDisposed) return;
            kbButton.Text = kbLocked ? L("kbd_unlock") : L("kbd_lock");
            if (kbLocked) kbButton.SetRunning(); else kbButton.SetPrimary();
            SetBadge(kbBadge, kbLocked, kbLocked ? L("kbd_locked") : L("kbd_ready"));
            if (kbCountdown != null && !kbCountdown.IsDisposed)
                kbCountdown.Text = kbLocked ? LF("kbd_remain", kbRemain) : "";
            if (kbSeconds != null && !kbSeconds.IsDisposed) kbSeconds.Enabled = !kbLocked;
        }

        Panel BuildKeyboardPage()
        {
            Panel p = NewPage(L("pg_kbd_h"), L("pg_kbd_hint"));
            const int cw = 353, ch = 300;

            Card c = new Card();
            c.Title = L("kbd_title");
            c.SetBounds(24, 86, cw, ch);
            p.Controls.Add(c);
            kbBadge = Badge(c, cw);
            LblBox(c, L("kbd_desc"), 16, 40, cw - 32, 52, Theme.Ui(9.5f), Theme.Muted);
            FieldLabel(c, L("kbd_seconds"), 16, 100);
            int secVal = kbSeconds != null ? (int)kbSeconds.Value : 60;
            kbSeconds = Num(c, 16, 120, 120, 5, 600, secVal);
            kbButton = new HackButton("", true);
            kbButton.SetBounds(16, 164, cw - 32, 36);
            kbButton.Click += delegate { ToggleKeyboard(); };
            c.Controls.Add(kbButton);
            kbCountdown = Lbl(c, "", 16, 210, Theme.UiSemi(11f), Theme.Accent);
            LblBox(c, L("kbd_safe"), 16, 242, cw - 32, 46, Theme.Ui(8.5f), Theme.Muted);
            UpdateKeyboardUi();

            Card mc = new Card();
            mc.Title = L("ms_title");
            mc.SetBounds(24 + cw + 16, 86, cw, ch);
            p.Controls.Add(mc);
            msBadge = Badge(mc, cw);
            LblBox(mc, L("ms_desc"), 16, 40, cw - 32, 52, Theme.Ui(9.5f), Theme.Muted);
            FieldLabel(mc, L("kbd_seconds"), 16, 100);
            int msVal = msSeconds != null ? (int)msSeconds.Value : 60;
            msSeconds = Num(mc, 16, 120, 120, 5, 600, msVal);
            msButton = new HackButton("", true);
            msButton.SetBounds(16, 164, cw - 32, 36);
            msButton.Click += delegate { ToggleMouse(); };
            mc.Controls.Add(msButton);
            msCountdown = Lbl(mc, "", 16, 210, Theme.UiSemi(11f), Theme.Accent);
            LblBox(mc, L("ms_safe"), 16, 242, cw - 32, 46, Theme.Ui(8.5f), Theme.Muted);
            UpdateMouseUi();

            Card info = new Card();
            info.Title = L("kbd_info_t");
            info.SetBounds(24, 86 + ch + 16, 722, 190);
            p.Controls.Add(info);
            LblBox(info, L("kbd_info"), 16, 40, 690, 140, Theme.Ui(9.5f), Theme.Muted);   // platz für alle zeilen
            return p;
        }

        // ---- Maus-Sperre ----
        IntPtr MsHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && msLocked) return (IntPtr)1;
            return CallNextHookEx(msHook, nCode, wParam, lParam);
        }
        void ToggleMouse() { if (msLocked) UnlockMouse(false); else LockMouse(); }
        void LockMouse()
        {
            if (msLocked) return;
            if (msProc == null) msProc = MsHookProc;
            msHook = SetWindowsHookEx(WH_MOUSE_LL, msProc, GetModuleHandle(null), 0);
            if (msHook == IntPtr.Zero) { Log(L("log_ms_fail"), K_ERR); return; }
            msHotReg = RegisterHotKey(Handle, HK_MOUSEUNLOCK, 0x0002 | 0x0004, 0x4D);   // Strg+Umschalt+M
            msLocked = true;
            msWatch = StartLockWatch();
            msRemain = msSeconds != null ? (int)msSeconds.Value : 60;
            msTimer.Interval = 1000; msTimer.Start();
            Log(LF("log_ms_on", msRemain), K_ACC);
            UpdateMouseUi();
        }
        void UnlockMouse(bool auto)
        {
            msTimer.Stop();
            if (msHook != IntPtr.Zero) { UnhookWindowsHookEx(msHook); msHook = IntPtr.Zero; }
            if (msHotReg) { UnregisterHotKey(Handle, HK_MOUSEUNLOCK); msHotReg = false; }
            if (msLocked) Log(L(auto ? "log_ms_auto" : "log_ms_off"), K_OK);
            msLocked = false;
            UpdateMouseUi();
        }
        void MsTick(object sender, EventArgs e) { msRemain--; if (msRemain <= 0) { UnlockMouse(true); return; } UpdateMouseUi(); }
        void UpdateMouseUi()
        {
            if (msButton == null || msButton.IsDisposed) return;
            msButton.Text = msLocked ? L("ms_unlock") : L("ms_lock");
            if (msLocked) msButton.SetRunning(); else msButton.SetPrimary();
            SetBadge(msBadge, msLocked, msLocked ? L("kbd_locked") : L("kbd_ready"));
            if (msCountdown != null && !msCountdown.IsDisposed) msCountdown.Text = msLocked ? LF("ms_remain", msRemain) : "";
            if (msSeconds != null && !msSeconds.IsDisposed) msSeconds.Enabled = !msLocked;
        }

        // ---- Bildschirm sperren ----
        void LockScreen()
        {
            try { if (!LockWorkStation()) throw new System.ComponentModel.Win32Exception(); Log(L("log_lockscreen"), K_ACC); }
            catch (Exception ex) { Log(LF("log_error", L("t_lockscreen"), ex.Message), K_ERR); }
        }

        // ---- Datei-Werkzeuge ----
        void FileHash()
        {
            using (OpenFileDialog od = new OpenFileDialog())
            {
                od.Title = L("t_hash");
                if (od.ShowDialog(this) != DialogResult.OK) return;
                RunInWindow(L("t_hash"),
                    "$f = '" + Q(od.FileName) + "'\n" +
                    "Write-Host ('  ' + '" + Q(L("hash_file")) + "'.Replace('{0}', $f)) -ForegroundColor Cyan; Write-Host ''\n" +
                    "'MD5','SHA1','SHA256' | ForEach-Object { $h = (Get-FileHash -Algorithm $_ -LiteralPath $f -ErrorAction SilentlyContinue).Hash; Write-Host ('  {0,-8} {1}' -f $_, $h) -ForegroundColor White }\n" +
                    "Write-Host ''; Write-Host '  " + Q(L("hash_tip")) + "' -ForegroundColor DarkGray\n");
            }
        }
        void FindDupes()
        {
            using (FolderBrowserDialog fb = new FolderBrowserDialog())
            {
                fb.Description = L("dup_pick");
                fb.ShowNewFolderButton = false;
                if (fb.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(fb.SelectedPath)) return;
                RunInWindow(L("t_dupes"), PsDupes(fb.SelectedPath));
            }
        }
        // Doppelte Dateien: erst nach Größe vorsortieren (Hashtabelle statt Group-Object, das in
        // Windows PowerShell 5.1 bei vielen Dateien sehr langsam ist), dann nur gleich große Dateien
        // per SHA1 vergleichen. -LiteralPath, damit Ordner mit [ ] im Namen funktionieren.
        // Leere Dateien und reine Cloud-Dateien (OneDrive „nur online“) werden ausgelassen.
        string PsDupes(string folder)
        {
            string s = @"$ErrorActionPreference = 'SilentlyContinue'
$d = '§DIR§'
$cr = [string][char]13
function Fmt([double]$b) { if ($b -ge 1GB) { return ('{0:N2} GB' -f ($b / 1GB)) }; if ($b -ge 1MB) { return ('{0:N1} MB' -f ($b / 1MB)) }; if ($b -ge 1KB) { return ('{0:N0} KB' -f ($b / 1KB)) }; return ('{0:N0} B' -f $b) }
Write-Host ('  ' + '§FOLDER§'.Replace('{0}', $d)) -ForegroundColor Cyan
if (-not (Test-Path -LiteralPath $d -PathType Container)) { Write-Host '  §NOFOLDER§' -ForegroundColor Red; return }
if ($d.Length -le 3) { Write-Host '  §DRIVE§' -ForegroundColor DarkYellow }
Write-Host ''

$sw = [System.Diagnostics.Stopwatch]::StartNew()
$bySize = @{}
$n = 0; $cloud = 0
Get-ChildItem -LiteralPath $d -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object {
    $n++
    if ($sw.ElapsedMilliseconds -ge 250) { $sw.Restart(); Write-Host -NoNewline ($cr + '  ' + '§COLLECT§'.Replace('{0}', $n.ToString('N0'))) -ForegroundColor DarkGray }
    $len = $_.Length
    if ($len -le 0) { return }
    if (([int64]$_.Attributes -band 0x441000) -ne 0) { $cloud++; return }
    $l = $bySize[$len]
    if ($null -eq $l) { $l = New-Object System.Collections.Generic.List[string]; $bySize[$len] = $l }
    $l.Add($_.FullName)
}
Write-Host ($cr + '  ' + '§COLLECT§'.Replace('{0}', $n.ToString('N0'))) -ForegroundColor DarkGray

$cand = New-Object System.Collections.Generic.List[object]
$total = 0
foreach ($k in $bySize.Keys) { $l = $bySize[$k]; if ($l.Count -gt 1) { $cand.Add([pscustomobject]@{ Size = [int64]$k; Paths = $l }); $total += $l.Count } }
$bySize = $null
$alg = [System.Security.Cryptography.SHA1]::Create()
$groups = New-Object System.Collections.Generic.List[object]
$done = 0
foreach ($c in $cand) {
    $byHash = @{}
    foreach ($p in $c.Paths) {
        $done++
        if ($sw.ElapsedMilliseconds -ge 250) { $sw.Restart(); Write-Host -NoNewline ($cr + '  ' + '§COMPARE§'.Replace('{0}', $done.ToString('N0')).Replace('{1}', $total.ToString('N0'))) -ForegroundColor DarkGray }
        $h = $null
        try { $fs = [System.IO.File]::OpenRead($p); try { $h = [System.BitConverter]::ToString($alg.ComputeHash($fs)) } finally { $fs.Dispose() } } catch { $h = $null }
        if ($h) { $g = $byHash[$h]; if ($null -eq $g) { $g = New-Object System.Collections.Generic.List[string]; $byHash[$h] = $g }; $g.Add($p) }
    }
    foreach ($g in $byHash.Values) { if ($g.Count -gt 1) { $groups.Add([pscustomobject]@{ Size = $c.Size; Paths = $g }) } }
}
if ($total -gt 0) { Write-Host ($cr + '  ' + '§COMPARE§'.Replace('{0}', $done.ToString('N0')).Replace('{1}', $total.ToString('N0'))) -ForegroundColor DarkGray }

Write-Host ''
if ($groups.Count -eq 0) {
    Write-Host '  §NONE§' -ForegroundColor Green
} else {
    Write-Host '  §ORDER§' -ForegroundColor DarkGray
    $extra = 0; $free = [int64]0
    foreach ($g in @($groups | Sort-Object { $_.Size * ($_.Paths.Count - 1) })) {
        Write-Host ''
        Write-Host ('  ' + '§GROUP§'.Replace('{0}', [string]$g.Paths.Count).Replace('{1}', (Fmt $g.Size))) -ForegroundColor Yellow
        foreach ($p in @($g.Paths | Sort-Object)) { Write-Host ('     ' + $p) }
        $extra += $g.Paths.Count - 1
        $free += $g.Size * ($g.Paths.Count - 1)
    }
    Write-Host ''
    Write-Host ('  ' + '§FOUND§'.Replace('{0}', $extra.ToString('N0')).Replace('{1}', $groups.Count.ToString('N0')).Replace('{2}', (Fmt $free))) -ForegroundColor Green
}
if ($cloud -gt 0) { Write-Host ('  ' + '§CLOUD§'.Replace('{0}', $cloud.ToString('N0'))) -ForegroundColor DarkYellow }
Write-Host '  §TIP§' -ForegroundColor DarkGray
";
            return Head(L("t_dupes")) + s
                .Replace("§FOLDER§", Q(L("dup_folder")))
                .Replace("§NOFOLDER§", Q(L("dup_nofolder")))
                .Replace("§DRIVE§", Q(L("dup_drive")))
                .Replace("§COLLECT§", Q(L("dup_collect")))
                .Replace("§COMPARE§", Q(L("dup_compare")))
                .Replace("§NONE§", Q(L("dup_none")))
                .Replace("§ORDER§", Q(L("dup_order")))
                .Replace("§GROUP§", Q(L("dup_group")))
                .Replace("§FOUND§", Q(L("dup_found")))
                .Replace("§CLOUD§", Q(L("dup_cloud")))
                .Replace("§TIP§", Q(L("dup_tip")))
                .Replace("§DIR§", Q(folder));   // zuletzt: Ordnernamen dürfen selbst § enthalten
        }
        void ShredFile()
        {
            using (OpenFileDialog od = new OpenFileDialog())
            {
                od.Title = L("t_shred");
                if (od.ShowDialog(this) != DialogResult.OK) return;
                if (!Confirm(L("t_shred"), LF("c_shred", od.FileName))) return;
                RunInWindow(L("t_shred"), PsShred(od.FileName));
            }
        }

        // Überschreibt die Datei einmal mit Zufallsdaten, schreibt das sicher auf den Datenträger (Flush)
        // und löscht sie dann. Schreibgeschützte Dateien werden vorher freigegeben.
        string PsShred(string file)
        {
            string s = @"$f = '§FILE§'
if (Test-Path -LiteralPath $f -PathType Leaf) {
  try {
    $it = Get-Item -LiteralPath $f -Force -ErrorAction Stop
    if ($it.IsReadOnly) { $it.IsReadOnly = $false }
    $len = [int64]$it.Length
    $fs = [System.IO.File]::Open($f, 'Open', 'Write', 'None')
    try {
      $buf = New-Object byte[] 65536; $r = New-Object System.Random; $w = [int64]0
      while ($w -lt $len) { $r.NextBytes($buf); $n = [int][Math]::Min([int64]$buf.Length, $len - $w); $fs.Write($buf, 0, $n); $w += $n }
      $fs.Flush($true)
    } finally { $fs.Close() }
    Remove-Item -LiteralPath $f -Force -ErrorAction Stop
    Write-Host '  §DONE§' -ForegroundColor Green
  } catch { Write-Host ('  §FAIL§ ' + $_.Exception.Message) -ForegroundColor Red }
} else { Write-Host '  §NOTFOUND§' -ForegroundColor Red }
";
            return s.Replace("§DONE§", Q(L("sh_done"))).Replace("§FAIL§", Q(L("sh_fail")))
                    .Replace("§NOTFOUND§", Q(L("sh_notfound"))).Replace("§FILE§", Q(file));
        }

        void ToggleMover()
        {
            if (moverTimer.Enabled)
            {
                moverTimer.Stop();
                SetThreadExecutionState(0x80000000);   // ES_CONTINUOUS -> Ruhemodus wieder normal erlauben
                Log(LF("log_mv_stop", mvCount), K_MUTED);
            }
            else
            {
                moverTimer.Interval = (int)mvInterval.Value * 1000;
                moverTimer.Start();
                SetThreadExecutionState(0x80000000 | 0x00000001 | 0x00000002);   // CONTINUOUS | SYSTEM_REQUIRED | DISPLAY_REQUIRED
                Telemetry.Track("mover");
                Log(LF("log_mv_start", mvInterval.Value), K_ACC);
            }
            UpdateMoverUi();
        }

        void UpdateMoverUi()
        {
            if (mvButton == null || mvButton.IsDisposed) return;
            bool on = moverTimer.Enabled;
            mvButton.Text = on ? L("stop") + " (F8)" : L("start") + " (F8)";
            if (on) mvButton.SetRunning(); else mvButton.SetPrimary();
            SetBadge(mvBadge, on, on ? L("active") : L("inactive"));
            mvInterval.Enabled = !on;
            UpdateMoverStats();
        }

        void UpdateMoverStats()
        {
            if (mvStats1 == null || mvStats1.IsDisposed) return;
            mvStats1.Text = LF("mv_moves", mvCount);
            mvStats2.Text = mvLast == "" ? L("mv_nopos") : LF("mv_lastpos", mvLast);
        }

        void MoverTick(object sender, EventArgs e)
        {
            Rectangle scr = SystemInformation.VirtualScreen;
            Point cur = Cursor.Position;
            int x, y;
            if (mvMode == null || mvMode.SelectedIndex == 0)
            {
                x = rnd.Next(scr.Left + 20, scr.Right - 20);
                y = rnd.Next(scr.Top + 20, scr.Bottom - 20);
            }
            else
            {
                x = Math.Min(Math.Max(cur.X + rnd.Next(-50, 51), scr.Left), scr.Right - 1);
                y = Math.Min(Math.Max(cur.Y + rnd.Next(-50, 51), scr.Top), scr.Bottom - 1);
            }
            Cursor.Position = new Point(x, y);
            // SetCursorPos allein zählt für Windows nicht als Eingabe -> zusätzlich eine echte
            // (unsichtbare) Mausbewegung senden, damit Bildschirmschoner und "abwesend" nicht anspringen
            mouse_event(0x0001, 0, 0, 0, UIntPtr.Zero);   // MOUSEEVENTF_MOVE, 0/0
            mvCount++;
            mvLast = x + ", " + y;
            UpdateMoverStats();
        }

        int ClickIntervalMs()
        {
            if (ckMs == null) return 100;
            int ms = ((int)ckH.Value * 3600 + (int)ckM.Value * 60 + (int)ckS.Value) * 1000 + (int)ckMs.Value;
            return Math.Max(1, ms);
        }

        void ToggleClicker()
        {
            if (clickTimer.Enabled)
            {
                clickTimer.Stop();
                Log(LF("log_ck_stop", ckCount), K_MUTED);
            }
            else
            {
                ckRunCount = 0;
                clickTimer.Interval = ClickIntervalMs();
                clickTimer.Start();
                Telemetry.Track("clicker");
                Log(LF("log_ck_start", ClickIntervalMs(), ckButtonSel.Text.ToLowerInvariant(), ckType.Text.ToLowerInvariant()), K_ACC);
            }
            UpdateClickerUi();
        }

        void UpdateClickerUi()
        {
            if (ckButton == null || ckButton.IsDisposed) return;
            bool on = clickTimer.Enabled;
            ckButton.Text = on ? L("stop") + " (F7)" : L("start") + " (F7)";
            if (on) ckButton.SetRunning(); else ckButton.SetPrimary();
            SetBadge(ckBadge, on, on ? L("active") : L("inactive"));
            Control[] fields = { ckH, ckM, ckS, ckMs, ckButtonSel, ckType, ckRepN, ckRepUntil, ckRepCount, ckPosCur, ckPosFix, ckPosX, ckPosY, ckPickBtn };
            foreach (Control f in fields) if (f != null) f.Enabled = !on;
            ckStats1.Text = LF("ck_clicks", ckCount);
            double cps = 1000.0 / ClickIntervalMs() * (ckType.SelectedIndex == 1 ? 2 : 1);
            ckStats2.Text = LF("ck_rate", cps.ToString(cps < 10 ? "0.0" : "0"));
        }

        void ClickTick(object sender, EventArgs e)
        {
            uint down, up;
            int btn = ckButtonSel != null ? ckButtonSel.SelectedIndex : 0;
            switch (btn)   // reihenfolge: links / mitte / rechts
            {
                case 1: down = 0x0020; up = 0x0040; break;   // mitte
                case 2: down = 0x0008; up = 0x0010; break;   // rechts
                default: down = 0x0002; up = 0x0004; break;  // links
            }
            if (ckPosFix != null && ckPosFix.Checked)
                SetCursorPos((int)ckPosX.Value, (int)ckPosY.Value);
            int times = ckType != null && ckType.SelectedIndex == 1 ? 2 : 1;
            for (int i = 0; i < times; i++)
            {
                mouse_event(down, 0, 0, 0, UIntPtr.Zero);
                mouse_event(up, 0, 0, 0, UIntPtr.Zero);
            }
            ckCount += times;
            ckRunCount++;
            if (ckStats1 != null && !ckStats1.IsDisposed) ckStats1.Text = LF("ck_clicks", ckCount);

            // "N-mal wiederholen" -> nach erreichter anzahl stoppen
            if (ckRepN != null && ckRepN.Checked && ckRunCount >= (int)ckRepCount.Value)
            {
                clickTimer.Stop();
                Log(LF("log_ck_stop", ckCount), K_MUTED);
                UpdateClickerUi();
            }
        }

        // =================================================================
        //  02  Sicherheit
        // =================================================================
        Panel BuildSecurityPage()
        {
            Panel p = NewPage(L("pg_sec_h"), L("pg_sec_hint"));

            Tool[] tools = {
                new Tool("winget", "$ winget upgrade --all", false,           delegate { RunInWindow(L("t_winget"), PsWinget()); }),
                new Tool("quick", "$ MpCmdRun.exe -Scan -ScanType 1", false, delegate { RunInWindow(L("t_quick"), PsScan(1)); }),
                new Tool("full", "$ MpCmdRun.exe -Scan -ScanType 2", false, delegate { RunInWindow(L("t_full"), PsScan(2)); }),
                new Tool("defender", "$ Get-MpComputerStatus\n$ Get-MpThreatDetection", false, delegate { RunInWindow(L("t_defender"), PsDefender()); }),
                new Tool("sfc", "$ sfc /scannow", false,                   delegate { RunInWindow(L("t_sfc"), PsSfc()); }),
                new Tool("dism", "$ DISM /Online /Cleanup-Image /RestoreHealth", false, delegate { RunInWindow(L("t_dism"), PsDism()); }),
                new Tool("firewall", "$ Get-NetFirewallProfile", false,         delegate { RunInWindow(L("t_firewall"), PsFirewall()); }),
                new Tool("temp", "$ del %temp%\\*\n$ del C:\\Windows\\Temp\\*", true,
                    delegate { if (ConfirmTempDelete()) RunInWindow(L("t_temp"), PsTemp()); }),
                new Tool("ports", "$ Get-NetTCPConnection -State Listen", false, delegate { RunInWindow(L("t_ports"), PsPorts()); }),
                new Tool("events", "$ Get-WinEvent -Level 1,2", false, delegate { RunInWindow(L("t_events"), PsEvents()); }),
                new Tool("hosts", "$ Get-Content $env:windir\\System32\\drivers\\etc\\hosts", false, delegate { RunInWindow(L("t_hosts"), PsHosts()); }),
            };
            int y = AddTiles(p, tools, 2, 86, 64, Glyph.Shield);

            // Komplett-Check: mehrere Schritte nacheinander in einem Fenster
            Card all = new Card();
            all.Title = L("all_title");
            all.SetBounds(24, y + 8, 722, 84);
            p.Controls.Add(all);
            LblBox(all, L("all_desc"), 16, 38, 480, 36, Theme.Ui(9f), Theme.Muted);
            HackButton go = new HackButton(L("all_btn"), true);
            go.SetBounds(722 - 16 - 200, 25, 200, 34);
            go.Click += delegate
            {
                if (!ConfirmTempDelete()) return;
                Telemetry.Track("full_check");
                string nl = "Write-Host ''\n";
                RunInWindow(L("all_title"), PsWinget() + nl + PsScan(1) + nl + PsDism() + nl + PsSfc() + nl + PsTemp());
            };
            all.Controls.Add(go);
            return p;
        }

        // =================================================================
        //  03  Netzwerk
        // =================================================================
        Panel BuildNetworkPage()
        {
            Panel p = NewPage(L("pg_net_h"), L("pg_net_hint"));

            Tool[] tools = {
                new Tool("devices", "$ Ping.SendPingAsync (/24)\n$ Get-NetNeighbor + Dns.GetHostEntry", false, delegate { RunInWindow(L("t_devices"), PsDevices()); }),
                new Tool("ipconfig", "$ ipconfig /all", false,                  delegate { RunInWindow(L("t_ipconfig"), PsIpconfig()); }),
                new Tool("pubip", "$ Invoke-RestMethod https://api.ipify.org", false, delegate { RunInWindow(L("t_pubip"), PsPubIp()); }),
                new Tool("ping", "$ ping 8.8.8.8\n$ ping google.com", false, delegate { RunInWindow(L("t_ping"), PsPing()); }),
                new Tool("tracert", "$ tracert -d 8.8.8.8", false,             delegate { RunInWindow(L("t_tracert"), PsTracert()); }),
                new Tool("conn", "$ Get-NetTCPConnection -State Established", false, delegate { RunInWindow(L("t_conn"), PsConnections()); }),
                new Tool("wlan", "$ netsh wlan show profiles\n$ netsh wlan show interfaces", false, delegate { RunInWindow(L("t_wlan"), PsWlan()); }),
                new Tool("dns", "$ ipconfig /flushdns", false,             delegate { RunInWindow(L("t_dns"), PsDns()); }),
                new Tool("netreset", "$ netsh winsock reset\n$ netsh int ip reset\n$ ipconfig /release + /renew", true, delegate
                {
                    if (Confirm(L("t_netreset"), L("c_net"))) RunInWindow(L("t_netreset"), PsNetReset());
                }),
                new Tool("wlanpw", "$ netsh wlan show profile key=clear", false, delegate { RunInWindow(L("t_wlanpw"), PsWlanPw()); }),
                new Tool("dnscf", "$ Set-DnsClientServerAddress 1.1.1.1", true, delegate { if (Confirm(L("t_dnscf"), L("c_dnscf"))) RunInWindow(L("t_dnscf"), PsDnsCf()); }),
                new Tool("speedtest", "$ start https://fast.com", false, delegate { Launch(L("t_speedtest"), "https://fast.com"); }),
            };
            AddTiles(p, tools, 2, 86, 64, Glyph.Net);
            return p;
        }

        // =================================================================
        //  04  System
        // =================================================================
        Panel BuildSystemPage()
        {
            Panel p = NewPage(L("pg_sys_h"), L("pg_sys_hint"));

            Card mon = new Card();
            mon.Title = L("monitor");
            mon.SetBounds(24, 86, 722, 116);
            p.Controls.Add(mon);

            mCpu = new MeterBar();  mCpu.Caption = "CPU";   mCpu.SetBounds(14, 42, 432, 20);  mon.Controls.Add(mCpu);
            mRam = new MeterBar();  mRam.Caption = "RAM";   mRam.SetBounds(14, 64, 432, 20);  mon.Controls.Add(mRam);
            mDisk = new MeterBar(); mDisk.Caption = "C:";   mDisk.SetBounds(14, 86, 432, 20); mon.Controls.Add(mDisk);

            // rechts: was für ein PC das ist
            string[] keys = { L("mon_os"), L("mon_cpu"), L("mon_up") };
            string[] vals = { OsName(), CpuName(), "–" };
            for (int i = 0; i < 3; i++)
            {
                LblBox(mon, keys[i], 476, 43 + i * 22, 80, 18, Theme.Ui(9f), Theme.Muted).AutoEllipsis = true;
                Label v = LblBox(mon, vals[i], 558, 43 + i * 22, 150, 18, Theme.Ui(9f), Theme.Text);
                v.AutoEllipsis = true;
                if (i < 2) tip.SetToolTip(v, vals[i]);
                if (i == 2) lUptime = v;
            }

            Tool[] tools = {
                new Tool("sysinfo", "$ systeminfo", false,                delegate { RunInWindow(L("t_sysinfo"), PsSysinfo()); }),
                new Tool("programs", "$ Get-ItemProperty HKLM:\\...\\Uninstall\\*", false, delegate { RunInWindow(L("t_programs"), PsPrograms()); }),
                new Tool("autostart", "$ Get-CimInstance Win32_StartupCommand", false, delegate { RunInWindow(L("t_autostart"), PsAutostart()); }),
                new Tool("battery", "$ powercfg /batteryreport", false,   delegate { RunInWindow(L("t_battery"), PsBattery()); }),
                new Tool("cleanmgr", "$ cleanmgr.exe", false,              delegate { Launch(L("t_cleanmgr"), "cleanmgr.exe"); }),
                new Tool("recycle", "$ Clear-RecycleBin -Force", true,    delegate
                {
                    if (Confirm(L("t_recycle"), L("c_recycle"))) RunInWindow(L("t_recycle"), PsRecycle());
                }),
                new Tool("taskmgr", "$ taskmgr.exe", false,               delegate { Launch(L("t_taskmgr"), "taskmgr.exe"); }),
                new Tool("devmgr", "$ devmgmt.msc", false,               delegate { Launch(L("t_devmgr"), "devmgmt.msc"); }),
                new Tool("services", "$ services.msc", false,              delegate { Launch(L("t_services"), "services.msc"); }),
                new Tool("bigfiles", "$ Get-ChildItem $env:USERPROFILE -Recurse -File\n$ Sort-Object Length -Descending", false, delegate { RunInWindow(L("t_bigfiles"), PsBigFiles()); }),
                new Tool("winkey", "$ OA3xOriginalProductKey", false, delegate { RunInWindow(L("t_winkey"), PsWinKey()); }),
                new Tool("envvars", "$ Get-ChildItem Env:", false, delegate { RunInWindow(L("t_envvars"), PsEnvVars()); }),
            };
            AddTiles(p, tools, 2, 218, 64, Glyph.Chip);
            return p;
        }

        double cpuNow = -1, ramNow = -1;   // live-werte für titelkurve und statusleiste

        void UpdateMonitor()
        {
            double ramUsed = 0, ramTot = 0;
            try
            {
                long idle, kernel, usr;
                if (GetSystemTimes(out idle, out kernel, out usr))
                {
                    long dIdle = idle - lastIdle, dTotal = (kernel - lastKernel) + (usr - lastUser);
                    if (lastKernel != 0 && dTotal > 0) cpuNow = Math.Max(0, Math.Min(100, (1.0 - (double)dIdle / dTotal) * 100));
                    lastIdle = idle; lastKernel = kernel; lastUser = usr;
                }
                MEMSTAT m = new MEMSTAT();
                m.dwLength = (uint)Marshal.SizeOf(typeof(MEMSTAT));
                if (GlobalMemoryStatusEx(ref m))
                {
                    ramNow = m.dwMemoryLoad;
                    ramTot = m.ullTotalPhys / 1073741824.0; ramUsed = (m.ullTotalPhys - m.ullAvailPhys) / 1073741824.0;
                }
            }
            catch { }

            if (side != null && !side.IsDisposed)
            {
                side.Cpu = cpuNow; side.Ram = ramNow; side.Online = Telemetry.Online;
                side.OnlineText = Telemetry.Online >= 0 ? LF("online_n", Telemetry.Online) : "";
                side.Invalidate();
            }

            if (mCpu == null || mCpu.IsDisposed) return;
            try
            {
                if (cpuNow >= 0) { mCpu.Value = cpuNow; mCpu.Detail = Environment.ProcessorCount + L("threads"); mCpu.Invalidate(); }
                if (ramNow >= 0) { mRam.Value = ramNow; mRam.Detail = ramUsed.ToString("0.0") + " / " + ramTot.ToString("0.0") + " GB"; mRam.Invalidate(); }

                DriveInfo d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                if (d.IsReady)
                {
                    double tot = d.TotalSize / 1073741824.0, used = (d.TotalSize - d.TotalFreeSpace) / 1073741824.0;
                    mDisk.Value = used / tot * 100;
                    mDisk.Detail = used.ToString("0") + " / " + tot.ToString("0") + " GB";
                    mDisk.Invalidate();
                }

                TimeSpan up = TimeSpan.FromMilliseconds(GetTickCount64());
                lUptime.Text = up.Days > 0 ? LF("mon_up_d", up.Days, up.Hours) : LF("mon_up_h", up.Hours, up.Minutes);
            }
            catch { }
        }

        static string OsName()
        {
            try
            {
                using (RegistryKey rk = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    string name = (string)rk.GetValue("ProductName");
                    string build = (string)rk.GetValue("CurrentBuildNumber");
                    int b;
                    if (int.TryParse(build, out b) && b >= 22000) name = name.Replace("Windows 10", "Windows 11");
                    return name + " (" + build + ")";
                }
            }
            catch { return "Windows"; }
        }

        static string CpuName()
        {
            try
            {
                using (RegistryKey rk = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    return ((string)rk.GetValue("ProcessorNameString")).Trim();
            }
            catch { return "?"; }
        }

        // =================================================================
        //  05  Optimierung (inkl. Chris Titus WinUtil)
        // =================================================================
        Panel BuildOptimizePage()
        {
            Panel p = NewPage(L("pg_opt_h"), L("pg_opt_hint"));

            Tool[] tools = {
                new Tool("winutil",  "$ irm https://christitus.com/win | iex", true, delegate
                {
                    if (Confirm(L("t_winutil"), L("c_winutil"))) RunInWindow(L("t_winutil"), PsWinUtil());
                }),
                new Tool("restore",  "$ Checkpoint-Computer -RestorePointType MODIFY_SETTINGS", false, delegate { RunInWindow(L("t_restore"), PsRestorePoint()); }),
                new Tool("rstrui",   "$ rstrui.exe", false,                       delegate { Launch(L("t_rstrui"), "rstrui.exe"); }),
                new Tool("ultimate", "$ powercfg -duplicatescheme e9a42b02-...\n$ powercfg /setactive", false, delegate { RunInWindow(L("t_ultimate"), PsUltimate()); }),
                new Tool("powercfg", "$ powercfg.cpl", false,                     delegate { Launch(L("t_powercfg"), "powercfg.cpl"); }),
                new Tool("optimize", "$ Optimize-Volume -DriveLetter C -Verbose", false, delegate { RunInWindow(L("t_optimize"), PsOptimize()); }),
                new Tool("wucache",  "$ Stop-Service wuauserv, bits\n$ del C:\\Windows\\SoftwareDistribution\\Download\\*", true, delegate
                {
                    if (Confirm(L("t_wucache"), L("c_wucache"))) RunInWindow(L("t_wucache"), PsWuCache());
                }),
                new Tool("visualfx", "$ SystemPropertiesPerformance.exe", false, delegate { Launch(L("t_visualfx"), "SystemPropertiesPerformance.exe"); }),
                new Tool("startupmgr", "$ ms-settings:startupapps", false, delegate { Launch(L("t_startupmgr"), "ms-settings:startupapps"); }),
                new Tool("ramclean", "$ EmptyWorkingSet", true, delegate { if (Confirm(L("t_ramclean"), L("c_ramclean"))) RunInWindow(L("t_ramclean"), PsRamClean()); }),
            };
            int y = AddTiles(p, tools, 2, 86, 64, Glyph.Gauge);

            Card info = new Card();
            info.Title = L("opt_info_t");
            info.SetBounds(24, y + 8, 722, 84);
            p.Controls.Add(info);
            LblBox(info, L("opt_info"), 16, 40, 690, 36, Theme.Ui(9f), Theme.Muted);
            return p;
        }

        string PsWinUtil()
        {
            return Head(L("t_winutil")) +
                "Write-Host '" + Q(L("ps_winutil_load")) + "' -ForegroundColor Yellow\n" +
                "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12\n" +
                "irm 'https://christitus.com/win' | iex\n";
        }

        string PsRestorePoint()
        {
            return Head(L("t_restore")) +
                "try { Enable-ComputerRestore -Drive \"$env:SystemDrive\\\" -ErrorAction Stop } catch { }\n" +
                "$k = 'HKLM:\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\SystemRestore'\n" +
                "$old = (Get-ItemProperty $k -Name SystemRestorePointCreationFrequency -ErrorAction SilentlyContinue).SystemRestorePointCreationFrequency\n" +
                "Set-ItemProperty $k -Name SystemRestorePointCreationFrequency -Value 0 -Type DWord   # Windows-Sperre (1x pro 24 h) kurz aufheben\n" +
                "try { Checkpoint-Computer -Description 'ToolBox' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; Write-Host '" + Q(L("ps_rp_ok")) + "' -ForegroundColor Green }\n" +
                "catch { Write-Host ('" + Q(L("ps_rp_fail")) + ": ' + $_.Exception.Message) -ForegroundColor Red }\n" +
                "if ($null -eq $old) { Remove-ItemProperty $k -Name SystemRestorePointCreationFrequency -ErrorAction SilentlyContinue }\n" +
                "else { Set-ItemProperty $k -Name SystemRestorePointCreationFrequency -Value $old -Type DWord }\n" +
                "Write-Host ''\n" + Head(L("ps_rp_list")) +
                "Get-ComputerRestorePoint | Select-Object -Last 5 | Select-Object @{n='" + Q(L("col_time")) + "';e={$_.ConvertToDateTime($_.CreationTime)}}, Description | Format-Table -AutoSize\n";
        }

        string PsUltimate()
        {
            return Head(L("t_ultimate")) +
                "$list = (powercfg /list) -join \"`n\"\n" +
                "$m = [regex]::Match($list, '([0-9a-f-]{36})\\s+\\((Ultimative Leistung|Ultimate Performance)\\)')\n" +
                "if ($m.Success) { $id = $m.Groups[1].Value }\n" +
                "else { $out = (powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61) -join ' '; $id = [regex]::Match($out, '[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}').Value }\n" +
                "if ($id) { powercfg /setactive $id; Write-Host '" + Q(L("ps_ult_ok")) + "' -ForegroundColor Green }\n" +
                "else { Write-Host '" + Q(L("ps_ult_fail")) + "' -ForegroundColor Red }\n" +
                "powercfg /getactivescheme\n";
        }

        string PsOptimize()
        {
            return Head(L("t_optimize")) +
                "Get-PhysicalDisk | Format-Table FriendlyName, MediaType, @{n='GB';e={[math]::Round($_.Size/1GB)}} -AutoSize\n" +
                "Optimize-Volume -DriveLetter ($env:SystemDrive.TrimEnd(':')) -Verbose\n";
        }

        string PsWuCache()
        {
            return Head(L("t_wucache")) +
                "$svc = 'wuauserv', 'bits', 'cryptsvc'\n" +
                "Stop-Service $svc -Force -ErrorAction SilentlyContinue\n" +
                "$p = \"$env:SystemRoot\\SoftwareDistribution\\Download\"\n" +
                "$size = (Get-ChildItem $p -Recurse -Force -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum\n" +
                "Remove-Item \"$p\\*\" -Recurse -Force -ErrorAction SilentlyContinue\n" +
                "Start-Service $svc -ErrorAction SilentlyContinue\n" +
                "Write-Host ('" + Q(L("ps_freed")) + ": ' + [math]::Round($size / 1MB, 1) + ' MB') -ForegroundColor Green\n";
        }

        // =================================================================
        //  06  Einstellungen
        // =================================================================
        Panel BuildSettingsPage()
        {
            Panel p = NewPage(L("pg_set_h"), L("pg_set_hint"));
            const int cw = 353, xl = 24, xr = 24 + cw + 16;
            int half = (cw - 32 - 12) / 2;

            // ---- Konto ----
            Card acc = new Card();
            acc.Title = L("acc");
            acc.SetBounds(xl, 86, cw, 284);
            p.Controls.Add(acc);
            bool rem = Store.IsRemembered(user), hasCode = !string.IsNullOrEmpty(user.RecHash);
            bool hasName = !string.IsNullOrEmpty(user.Name);
            LblBox(acc, hasName ? user.Name : L("name_none"), 16, 40, cw - 32 - 100, 22, Theme.UiSemi(11f), hasName ? Theme.Text : Theme.Muted).AutoEllipsis = true;
            HackButton chn = new HackButton(hasName ? L("name_edit") : L("name_set"), false);
            chn.SetLink();
            chn.TextAlign = ContentAlignment.MiddleRight;
            chn.SetBounds(cw - 16 - 100, 40, 100, 24);
            chn.Click += delegate { ChangeName(); };
            acc.Controls.Add(chn);
            LblBox(acc, user.Email, 16, 66, cw - 32, 20, Theme.Ui(9.5f), Theme.Muted).AutoEllipsis = true;

            string[] rk = { L("acc_created"), L("acc_remember"), L("acc_code") };
            string[] rv = { new DateTime(user.Created).ToString("dd.MM.yyyy"), rem ? L("on") : L("off"), hasCode ? L("code_yes") : L("code_no") };
            Color[] rc = { Theme.Text, Theme.Text, hasCode ? Theme.Text : Theme.Warn };
            for (int i = 0; i < 3; i++)
            {
                LblBox(acc, rk[i], 16, 100 + i * 24, 190, 20, Theme.Ui(9.5f), Theme.Muted);
                Label v = LblBox(acc, rv[i], cw - 16 - 130, 100 + i * 24, 130, 20, Theme.Ui(9.5f), rc[i]);
                v.TextAlign = ContentAlignment.TopRight;
            }

            HackButton cpw = new HackButton(L("chpw"), false);
            cpw.SetBounds(16, 190, half, 32);
            cpw.Click += delegate { ChangePassword(); };
            acc.Controls.Add(cpw);
            HackButton nc = new HackButton(hasCode ? L("newcode_btn") : L("newcode_btn0"), !hasCode);
            nc.SetBounds(16 + half + 12, 190, half, 32);
            nc.Click += delegate { NewRecoveryCode(); };
            acc.Controls.Add(nc);
            HackButton lo = new HackButton(L("logout"), false);
            lo.SetBounds(16, 232, cw - 32, 32);
            lo.Click += delegate { SignOut(); };
            acc.Controls.Add(lo);

            // ---- Sprache ----
            Card lang = new Card();
            lang.Title = L("lang");
            lang.SetBounds(xl, 386, cw, 124);
            p.Controls.Add(lang);
            LblBox(lang, L("lang_desc"), 16, 40, cw - 32, 36, Theme.Ui(9f), Theme.Muted);
            HackButton de = new HackButton("Deutsch", I18n.Lang == 0);
            de.SetBounds(16, 80, half, 30);
            de.Click += delegate { if (I18n.Lang != 0) SetLanguage(0); };
            lang.Controls.Add(de);
            HackButton en = new HackButton("English", I18n.Lang == 1);
            en.SetBounds(16 + half + 12, 80, half, 30);
            en.Click += delegate { if (I18n.Lang != 1) SetLanguage(1); };
            lang.Controls.Add(en);

            // ---- Darstellung: Folie für Knöpfe, Markierungen und Überschriften ----
            Card des = new Card();
            des.Title = L("design");
            des.SetBounds(xr, 86, cw, 210);
            p.Controls.Add(des);
            LblBox(des, L("design_desc"), 16, 40, cw - 32, 36, Theme.Ui(9f), Theme.Muted);
            int sw = (cw - 32 - 16) / 3;   // breite der farbfelder; jedes hat rundum 4 px platz für den auswahl-ring
            for (int i = 0; i < Theme.Count; i++)
            {
                int idx = i;
                Swatch s = new Swatch(i, L("th" + i), i == Theme.Current);
                s.SetBounds(12 + (i % 3) * (sw + 8), 80 + (i / 3) * 38, sw + 8, 38);   // drei reihen à 38, die karte bleibt gleich hoch
                s.Click += delegate { if (idx != Theme.Current) SetTheme(idx); };
                des.Controls.Add(s);
            }

            // ---- Statistik ----
            Card st = new Card();
            st.Title = L("st_title");
            st.SetBounds(xr, 312, cw, 88);
            p.Controls.Add(st);
            bool on = Telemetry.Enabled;
            LblBox(st, !Telemetry.Configured ? L("st_nocfg") : (on ? L("st_on_desc") : L("st_off_desc")), 16, 40, cw - 32, 36, Theme.Ui(9f), Theme.Muted);
            if (Telemetry.Configured)
            {
                Toggle tg = new Toggle();
                tg.On = on; tg.OnText = L("on"); tg.OffText = L("off");
                tg.SetBounds(cw - 16 - 100, 8, 100, 28);
                tg.Click += delegate { SetStats(!Telemetry.Enabled); };
                st.Controls.Add(tg);
            }

            // ---- Updates ----
            Card up = new Card();
            up.Title = L("up_title");
            up.SetBounds(xr, 416, cw, 94);
            p.Controls.Add(up);
            Lbl(up, LF("up_ver", Telemetry.VERSION), 16, 40, Theme.Ui(9.5f), Theme.Text);
            upStatus = LblBox(up, "", 16, 62, cw - 32, 18, Theme.Ui(9f), Theme.Muted);
            upStatus.AutoEllipsis = true;
            // der knopf sitzt wie der schalter bei "Statistik" rechts in der kopfzeile der karte
            upButton = new HackButton(L("up_btn_check"), false);
            upButton.SetBounds(cw - 16 - 168, 8, 168, 28);
            upButton.Click += delegate { UpdateButtonClick(); };
            up.Controls.Add(upButton);
            RefreshUpdateCard();

            // ---- Effekte: Start-Animation und Animationen in der Oberfläche ----
            Card fx = new Card();
            fx.Title = L("fx_card");
            fx.SetBounds(xl, 526, 722, 130);
            p.Controls.Add(fx);
            string[] fn = { L("intro_title"), L("fx_title") };
            string[] fd = { L("intro_desc"), L("fx_desc") };
            bool[] fo = { Store.IntroEnabled != 0, Store.FxEnabled != 0 };
            for (int i = 0; i < 2; i++)
            {
                int x = i == 0 ? 16 : 376;
                Lbl(fx, fn[i], x, 44, Theme.UiSemi(9.5f), Theme.Text);
                LblBox(fx, fd[i], x, 68, 330, 50, Theme.Ui(9f), Theme.Muted);
                Toggle t = new Toggle();
                t.On = fo[i]; t.OnText = L("on"); t.OffText = L("off");
                t.SetBounds(x + 330 - 100, 38, 100, 28);
                if (i == 0) t.Click += delegate { SetIntro(Store.IntroEnabled == 0); };
                else t.Click += delegate { SetFx(Store.FxEnabled == 0); };
                fx.Controls.Add(t);
            }
            return p;
        }

        // =================================================================
        //  PowerShell-Skripte (Texte in der gewählten Sprache)
        // =================================================================
        // ---- PowerShell-Helfer für neue Tools ----
        string PsWlanPw()
        {
            // Nur echte Profilzeilen ("    Profil für alle Benutzer : Name") – nicht die Überschriften
            // ("Benutzerprofile", "Gruppenrichtlinienprofile …"), die früher als Fantasie-Netze auftauchten.
            string s = @"$names = @(netsh wlan show profiles | ForEach-Object { if ($_ -match '^\s+\S.*?\s+:\s+(.+)$') { $Matches[1].Trim() } })
if ($names.Count -eq 0) { Write-Host '  §NONE§' -ForegroundColor Yellow }
foreach ($n in $names) {
  $x = netsh wlan show profile name=""$n"" key=clear
  $k = $x | Select-String 'Key Content|Schl.sselinhalt' | Select-Object -First 1
  $pw = if ($k) { ($k.Line -replace '^[^:]*:\s*', '').Trim() } else { '§OPEN§' }
  Write-Host ('  ' + $n) -ForegroundColor Cyan
  Write-Host ('      ' + $pw) -ForegroundColor White
}
";
            return Head(L("t_wlanpw")) + s.Replace("§NONE§", Q(L("wpw_none"))).Replace("§OPEN§", Q(L("wpw_open")));
        }
        string PsDnsCf()
        {
            // Der Adapter mit Standard-Gateway (= Internet), echte Netzwerkkarten vor VPN/virtuellen Adaptern
            string s = @"$cfg = Get-NetIPConfiguration | Where-Object { $_.IPv4DefaultGateway -and $_.NetAdapter.Status -eq 'Up' } | Sort-Object { -not $_.NetAdapter.HardwareInterface }, { $_.NetIPv4Interface.InterfaceMetric } | Select-Object -First 1
if ($cfg) {
  try {
    Set-DnsClientServerAddress -InterfaceIndex $cfg.InterfaceIndex -ServerAddresses '1.1.1.1', '1.0.0.1' -ErrorAction Stop
    Clear-DnsClientCache
    Write-Host ('  ' + '§SET§'.Replace('{0}', [string]$cfg.InterfaceAlias)) -ForegroundColor Green
    Write-Host '  §UNDO§' -ForegroundColor DarkGray
  } catch { Write-Host ('  §FAIL§ ' + $_.Exception.Message) -ForegroundColor Red }
} else { Write-Host '  §NONE§' -ForegroundColor Yellow }
";
            return Head(L("t_dnscf")) + s.Replace("§SET§", Q(L("dcf_set"))).Replace("§UNDO§", Q(L("dcf_undo")))
                                         .Replace("§FAIL§", Q(L("dcf_fail"))).Replace("§NONE§", Q(L("dcf_none")));
        }
        string PsPorts()
        {
            return Head(L("t_ports")) +
                "Get-NetTCPConnection -State Listen | Sort-Object LocalPort | Select-Object LocalAddress, LocalPort, @{n='" + Q(L("ps_process")) + "';e={(Get-Process -Id $_.OwningProcess -ErrorAction SilentlyContinue).ProcessName}} | Format-Table -AutoSize\n";
        }
        string PsEvents()
        {
            return Head(L("t_events")) +
                "Get-WinEvent -FilterHashtable @{LogName='System','Application'; Level=1,2} -MaxEvents 25 -ErrorAction SilentlyContinue | Select-Object TimeCreated, LevelDisplayName, ProviderName, Id, @{n='" + Q(L("col_msg")) + "';e={($_.Message -split \"`n\")[0]}} | Format-Table -AutoSize -Wrap\n";
        }
        string PsHosts()
        {
            return Head(L("t_hosts")) +
                "$h = \"$env:windir\\System32\\drivers\\etc\\hosts\"\n" +
                "Write-Host $h -ForegroundColor Cyan; Write-Host ''\n" +
                "Get-Content $h\n";
        }
        string PsBigFiles()
        {
            return Head(L("t_bigfiles")) +
                "Write-Host ('  ' + '" + Q(L("big_search")) + "'.Replace('{0}', $env:USERPROFILE)) -ForegroundColor Cyan; Write-Host ''\n" +
                "Get-ChildItem -LiteralPath $env:USERPROFILE -Recurse -File -ErrorAction SilentlyContinue | Sort-Object Length -Descending | Select-Object -First 30 @{n='MB';e={[math]::Round($_.Length/1MB,1)}}, FullName | Format-Table -AutoSize\n";
        }
        string PsWinKey()
        {
            return Head(L("t_winkey")) +
                "$k = (Get-CimInstance -ClassName SoftwareLicensingService).OA3xOriginalProductKey\n" +
                "if ($k) { Write-Host ('  " + Q(L("wk_found")) + " ' + $k) -ForegroundColor Green } else { Write-Host '  " + Q(L("wk_none")) + "' -ForegroundColor Yellow }\n";
        }
        string PsEnvVars()
        {
            return Head(L("t_envvars")) +
                "Get-ChildItem Env: | Sort-Object Name | Format-Table -AutoSize Name, Value\n";
        }
        string PsRamClean()
        {
            return Head(L("t_ramclean")) +
                "Add-Type @'\nusing System;using System.Runtime.InteropServices;public class WS{[DllImport(\"psapi.dll\")]public static extern bool EmptyWorkingSet(IntPtr h);}\n'@\n" +
                "$n = 0\n" +
                "Get-Process | ForEach-Object { try { if ([WS]::EmptyWorkingSet($_.Handle)) { $n++ } } catch {} }\n" +
                "Write-Host ('  ' + '" + Q(L("ram_done")) + "'.Replace('{0}', [string]$n)) -ForegroundColor Green\n";
        }
        string PsTelemetry()
        {
            return Head(L("t_telemetry")) +
                "$p = 'HKLM:\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection'\n" +
                "if (-not (Test-Path $p)) { New-Item $p -Force | Out-Null }\n" +
                "Set-ItemProperty $p -Name AllowTelemetry -Value 0 -Type DWord -Force\n" +
                "Stop-Service DiagTrack -Force -ErrorAction SilentlyContinue\n" +
                "Set-Service DiagTrack -StartupType Disabled -ErrorAction SilentlyContinue\n" +
                "Write-Host '  " + Q(L("tel_done")) + "' -ForegroundColor Green\n";
        }
        string PsTraces()
        {
            return Head(L("t_traces")) +
                "Remove-Item \"$env:TEMP\\*\" -Recurse -Force -ErrorAction SilentlyContinue\n" +
                "Remove-Item \"$env:windir\\Prefetch\\*\" -Force -ErrorAction SilentlyContinue\n" +
                "Remove-Item \"$env:APPDATA\\Microsoft\\Windows\\Recent\\*\" -Force -ErrorAction SilentlyContinue\n" +
                "cmd /c 'echo off | clip'\n" +
                "Write-Host '  " + Q(L("tr_done")) + "' -ForegroundColor Green\n";
        }
        string PsAdId()
        {
            return Head(L("t_adid")) +
                "$p = 'HKCU:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo'\n" +
                "if (-not (Test-Path $p)) { New-Item $p -Force | Out-Null }\n" +
                "Set-ItemProperty $p -Name Enabled -Value 0 -Type DWord -Force\n" +
                "Write-Host '  " + Q(L("adid_done")) + "' -ForegroundColor Green\n";
        }
        Panel BuildFilesPage()
        {
            Panel p = NewPage(L("pg_files_h"), L("pg_files_hint"));
            Tool[] tools = {
                new Tool("hash", "$ Get-FileHash (MD5/SHA1/SHA256)", false, delegate { FileHash(); }),
                new Tool("dupes", "$ Get-ChildItem -Recurse -File\n$ SHA1 (files of equal size)", false, delegate { FindDupes(); }),
                new Tool("shred", "$ [IO.File]::Open() -> random bytes\n$ Remove-Item", true, delegate { ShredFile(); }),
            };
            AddTiles(p, tools, 2, 86, 64, Glyph.File);
            return p;
        }
        Panel BuildPrivacyPage()
        {
            Panel p = NewPage(L("pg_priv_h"), L("pg_priv_hint"));
            Tool[] tools = {
                new Tool("telemetry", "$ AllowTelemetry = 0\n$ Set-Service DiagTrack -StartupType Disabled", true, delegate { if (Confirm(L("t_telemetry"), L("c_telemetry"))) RunInWindow(L("t_telemetry"), PsTelemetry()); }),
                new Tool("traces", "$ del %TEMP%\\*, Prefetch\\*, Recent\\*\n$ echo off | clip", true, delegate { if (Confirm(L("t_traces"), L("c_traces"))) RunInWindow(L("t_traces"), PsTraces()); }),
                new Tool("adid", "$ AdvertisingInfo\\Enabled = 0", false, delegate { RunInWindow(L("t_adid"), PsAdId()); }),
                new Tool("lockscreen", "$ LockWorkStation", false, delegate { LockScreen(); }),
            };
            AddTiles(p, tools, 2, 86, 64, Glyph.Eye);
            return p;
        }

        // Überschrift im PowerShell-Fenster (in der Akzentfarbe)
        string Head(string text) { return "Write-Host '" + Q(text) + "' -ForegroundColor " + Theme.PsColors[Theme.Current] + "\n"; }
        const string MPCMD = "& \"$env:ProgramFiles\\Windows Defender\\MpCmdRun.exe\"";

        string PsWinget()
        {
            return Head(L("t_winget")) +
                "if (Get-Command winget -ErrorAction SilentlyContinue) { winget upgrade --all --accept-source-agreements --accept-package-agreements }\n" +
                "else { Write-Host '  " + Q(L("wg_missing")) + "' -ForegroundColor Yellow }\n";
        }

        string PsScan(int type)
        {
            return Head(L("ps_sig")) + MPCMD + " -SignatureUpdate\nWrite-Host ''\n" +
                   Head(L(type == 1 ? "t_quick" : "t_full") + (type == 2 ? " – " + L("ps_long") : "")) +
                   MPCMD + " -Scan -ScanType " + type + "\n";
        }

        string PsSfc() { return Head(L("t_sfc")) + "sfc /scannow\n"; }
        string PsDism() { return Head(L("t_dism") + " – " + L("ps_long")) + "DISM /Online /Cleanup-Image /RestoreHealth\n"; }

        string PsDefender()
        {
            return Head(L("t_defender")) +
                "Get-MpComputerStatus | Format-List AntivirusEnabled,RealTimeProtectionEnabled,BehaviorMonitorEnabled,AntivirusSignatureVersion,AntivirusSignatureLastUpdated,QuickScanEndTime,FullScanEndTime\n" +
                Head(L("ps_threats")) +
                "$t = Get-MpThreatDetection -ErrorAction SilentlyContinue\n" +
                "if ($t) { $t | Format-Table InitialDetectionTime,ThreatID,ActionSuccess,Resources -AutoSize -Wrap }\n" +
                "else { Write-Host '" + Q(L("ps_no_threats")) + "' -ForegroundColor Green }\n";
        }

        string PsFirewall() { return Head(L("t_firewall")) + "Get-NetFirewallProfile | Format-Table Name,Enabled,DefaultInboundAction,DefaultOutboundAction -AutoSize\n"; }

        string PsTemp()
        {
            return Head(L("t_temp")) +
                "foreach ($p in @($env:TEMP, \"$env:SystemRoot\\Temp\")) {\n" +
                "    Write-Host ('" + Q(L("ps_cleaning")) + " ' + $p + ' ...') -ForegroundColor Yellow\n" +
                "    $ok = 0; $skip = 0\n" +
                "    Get-ChildItem -LiteralPath $p -Force -ErrorAction SilentlyContinue | ForEach-Object {\n" +
                "        try { Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction Stop; $ok++ } catch { $skip++ }\n" +
                "    }\n" +
                "    Write-Host ('  " + Q(L("ps_deleted")) + ": ' + $ok + '   " + Q(L("ps_skipped")) + ": ' + $skip)\n" +
                "}\n";
        }

        string PsIpconfig() { return Head(L("t_ipconfig")) + "ipconfig /all\n"; }

        string PsPubIp()
        {
            return Head(L("t_pubip")) +
                "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12\n" +
                "try { $ip = Invoke-RestMethod -Uri 'https://api.ipify.org' -TimeoutSec 10; Write-Host ('" + Q(L("t_pubip")) + ": ' + $ip) -ForegroundColor Green }\n" +
                "catch { Write-Host '" + Q(L("ps_pubip_fail")) + "' -ForegroundColor Red }\n";
        }

        string PsPing()
        {
            return Head("Ping 8.8.8.8  (Google DNS)") + "ping 8.8.8.8 -n 4\nWrite-Host ''\n" +
                   Head("Ping google.com  (" + L("ps_ping_dns") + ")") + "ping google.com -n 4\n";
        }

        string PsTracert() { return Head(L("t_tracert")) + "tracert -d -h 20 8.8.8.8\n"; }

        string PsConnections()
        {
            string col = Q(L("ps_process"));
            return Head(L("t_conn")) +
                "Get-NetTCPConnection -State Established -ErrorAction SilentlyContinue |\n" +
                "    Select-Object @{n='" + col + "';e={(Get-Process -Id $_.OwningProcess -ErrorAction SilentlyContinue).ProcessName}}, @{n='PID';e={$_.OwningProcess}}, LocalAddress, LocalPort, RemoteAddress, RemotePort |\n" +
                "    Sort-Object '" + col + "' | Format-Table -AutoSize\n";
        }

        // Geräte im eigenen Netz: alle Adressen des Subnetzes kurz anpingen (füllt die ARP-Tabelle),
        // dann ARP-Tabelle + Namen auslesen. Nur lesend, nur das lokale Netz.
        string PsDevices()
        {
            string s = @"$ErrorActionPreference = 'SilentlyContinue'
$cfg = Get-NetIPConfiguration | Where-Object { $_.IPv4DefaultGateway -and $_.NetAdapter.Status -eq 'Up' } | Sort-Object { -not $_.NetAdapter.HardwareInterface }, { $_.NetIPv4Interface.InterfaceMetric } | Select-Object -First 1
if (-not $cfg) { Write-Host '  §NONE§' -ForegroundColor Yellow; return }
$a = $cfg.IPv4Address | Select-Object -First 1
$myIp = [string]$a.IPAddress
$prefix = [int]$a.PrefixLength
$gw = [string](@($cfg.IPv4DefaultGateway)[0].NextHop)
$ifx = $cfg.InterfaceIndex
function NormMac([string]$m) { $h = ($m -replace '[^0-9A-Fa-f]', '').ToUpper(); if ($h.Length -ne 12) { return '' }; $h -replace '(..)(?!$)', '$1-' }
$myMac = NormMac (Get-NetAdapter -InterfaceIndex $ifx).MacAddress

function ToNum([string]$ip) { $b = ([System.Net.IPAddress]::Parse($ip)).GetAddressBytes(); [Array]::Reverse($b); [BitConverter]::ToUInt32($b, 0) }
function ToIp([uint32]$n) { $b = [BitConverter]::GetBytes($n); [Array]::Reverse($b); (New-Object System.Net.IPAddress (,$b)).ToString() }

if ($prefix -lt 22 -or $prefix -gt 30) { $prefix = 24 }
$size = [uint32][math]::Pow(2, 32 - $prefix)
$mask = [uint32]([uint64]4294967296 - $size)
$net = [uint32]((ToNum $myIp) -band $mask)
$targets = New-Object System.Collections.Generic.List[string]
for ($i = 1; $i -lt ($size - 1); $i++) { $targets.Add((ToIp ([uint32]($net + $i)))) }
Write-Host ('  ' + '§SCAN§'.Replace('{0}', [string]$targets.Count).Replace('{1}', (ToIp $net) + '/' + $prefix)) -ForegroundColor DarkGray
Write-Host ''

$alive = @{}
for ($s = 0; $s -lt $targets.Count; $s += 256) {
    $batch = $targets.GetRange($s, [math]::Min(256, $targets.Count - $s))
    $jobs = foreach ($t in $batch) { $p = New-Object System.Net.NetworkInformation.Ping; [pscustomobject]@{ Ip = $t; Task = $p.SendPingAsync($t, 800) } }
    try { [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]@($jobs | ForEach-Object { $_.Task })) } catch { }
    foreach ($j in $jobs) { if ($j.Task.Status -eq 'RanToCompletion' -and $j.Task.Result.Status -eq 'Success') { $alive[$j.Ip] = $true } }
}
Start-Sleep -Milliseconds 400

$devs = @{}
$last = [uint32]($net + $size - 1)
Get-NetNeighbor -AddressFamily IPv4 -InterfaceIndex $ifx | ForEach-Object {
    if ($_.State -eq 'Unreachable' -or $_.State -eq 'Incomplete') { return }
    $mac = NormMac $_.LinkLayerAddress
    if ($mac -eq '' -or $mac -eq 'FF-FF-FF-FF-FF-FF' -or $mac -eq '00-00-00-00-00-00' -or $mac -like '01-00-5E*') { return }
    $n = ToNum $_.IPAddress
    if (($n -band $mask) -ne $net -or $n -eq $net -or $n -eq $last) { return }
    $devs[[string]$_.IPAddress] = $mac
}
foreach ($ip in $alive.Keys) { if (-not $devs.ContainsKey($ip)) { $devs[$ip] = '' } }
$devs[$myIp] = $myMac

$names = @{}
$dt = @{}
foreach ($ip in @($devs.Keys)) { if ($ip -ne $myIp) { $dt[$ip] = [System.Net.Dns]::GetHostEntryAsync($ip) } }
if ($dt.Count -gt 0) { try { [void][System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]@($dt.Values), 5000) } catch { } }
foreach ($ip in @($dt.Keys)) { $t = $dt[$ip]; if ($t.Status -eq 'RanToCompletion' -and $t.Result.HostName -and $t.Result.HostName -ne $ip) { $names[$ip] = [string]$t.Result.HostName } }
$names[$myIp] = $env:COMPUTERNAME

$fmt = '  {0,-16} {1,-28} {2,-18} {3}'
Write-Host ($fmt -f '§C_IP§', '§C_NAME§', '§C_MAC§', '§C_TYPE§') -ForegroundColor DarkGray
Write-Host ('  ' + ('-' * 84)) -ForegroundColor DarkGray
foreach ($ip in @($devs.Keys | Sort-Object { ToNum $_ })) {
    $mac = [string]$devs[$ip]
    $name = [string]$names[$ip]
    if ($name.Length -gt 27) { $name = $name.Substring(0, 25) + '..' }
    $type = '§DEVICE§'; $col = 'Gray'
    if ($ip -eq $gw) { $type = '§ROUTER§'; $col = 'Cyan' }
    elseif ($ip -eq $myIp) { $type = '§SELF§'; $col = 'Green' }
    elseif ($mac -match '^.[26AE]') { $type = '§PRIVATE§' }
    Write-Host ($fmt -f $ip, $name, $mac, $type) -ForegroundColor $col
}
Write-Host ''
Write-Host ('  ' + '§FOUND§'.Replace('{0}', [string]$devs.Count)) -ForegroundColor Green
Write-Host '  §TIP§' -ForegroundColor DarkGray
";
            return Head(L("t_devices")) + s
                .Replace("§NONE§", Q(L("dev_none")))
                .Replace("§SCAN§", Q(L("dev_scan")))
                .Replace("§C_IP§", Q(L("dev_c_ip")))
                .Replace("§C_NAME§", Q(L("dev_c_name")))
                .Replace("§C_MAC§", Q(L("dev_c_mac")))
                .Replace("§C_TYPE§", Q(L("dev_c_type")))
                .Replace("§DEVICE§", Q(L("dev_device")))
                .Replace("§ROUTER§", Q(L("dev_router")))
                .Replace("§SELF§", Q(L("dev_self")))
                .Replace("§PRIVATE§", Q(L("dev_private")))
                .Replace("§FOUND§", Q(L("dev_found")))
                .Replace("§TIP§", Q(L("dev_tip")));
        }

        string PsWlan() { return Head(L("t_wlan")) + "netsh wlan show profiles\nWrite-Host ''\n" + Head(L("ps_wlan_cur")) + "netsh wlan show interfaces\n"; }
        string PsDns() { return Head(L("t_dns")) + "ipconfig /flushdns\n"; }

        string PsNetReset()
        {
            return Head(L("t_netreset")) +
                "netsh winsock reset\nnetsh int ip reset\nipconfig /release\nipconfig /renew\nipconfig /flushdns\n" +
                "Write-Host ''\nWrite-Host '" + Q(L("ps_reboot")) + "' -ForegroundColor Yellow\n";
        }

        string PsSysinfo() { return Head(L("t_sysinfo")) + "systeminfo\n"; }

        string PsPrograms()
        {
            return Head(L("t_programs")) +
@"$keys = 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*',
        'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*',
        'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*'
$list = Get-ItemProperty $keys -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName } | Sort-Object DisplayName -Unique
$list | Format-Table DisplayName, DisplayVersion, Publisher -AutoSize
" + "Write-Host ('" + Q(L("ps_count")) + ": ' + $list.Count) -ForegroundColor Green\n";
        }

        string PsAutostart() { return Head(L("t_autostart")) + "Get-CimInstance Win32_StartupCommand | Select-Object Name, Command, Location | Format-Table -AutoSize -Wrap\n"; }

        string PsBattery()
        {
            return Head(L("t_battery")) +
                "$out = Join-Path ([Environment]::GetFolderPath('Desktop')) '" + Q(L("ps_battery_file")) + "'\n" +
                "powercfg /batteryreport /output \"$out\"\n" +
                "if (Test-Path -LiteralPath $out) { Write-Host ('" + Q(L("ps_saved")) + ": ' + $out) -ForegroundColor Green; Start-Process -FilePath \"$env:windir\\explorer.exe\" -ArgumentList ('\"' + $out + '\"') }\n" +
                "else { Write-Host '" + Q(L("ps_nobattery")) + "' -ForegroundColor Yellow }\n";
        }

        string PsRecycle()
        {
            return Head(L("t_recycle")) + "Clear-RecycleBin -Force -ErrorAction SilentlyContinue\n" +
                   "Write-Host '" + Q(L("ps_recycled")) + "' -ForegroundColor Green\n";
        }

        // =================================================================
        //  Ausführen
        // =================================================================
        bool Confirm(string title, string text)
        {
            DialogResult r = MessageBox.Show(this, text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) Log(LF("log_cancel", title), K_MUTED);
            return r == DialogResult.Yes;
        }

        bool ConfirmTempDelete()
        {
            string t1 = Environment.GetEnvironmentVariable("TEMP");
            string t2 = Environment.GetEnvironmentVariable("SystemRoot") + "\\Temp";
            return Confirm(L("t_temp"), LF("c_temp", t1, t2));
        }

        void Launch(string title, string file)
        {
            try
            {
                if (file.Contains("://") || file.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase))
                    OpenUnelevated(file);   // Webseiten/Einstellungen ohne Adminrechte öffnen
                else
                {
                    ProcessStartInfo psi = new ProcessStartInfo(SysPath(file));
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                Log(LF("log_opened", title), K_ACC);
            }
            catch (Exception ex)
            {
                Log(LF("log_error", title, ex.Message), K_ERR);
            }
        }

        // Systemprogramme immer mit vollem Pfad aus System32 starten. Sonst sucht Windows zuerst im Ordner
        // der ToolBox (z. B. Downloads) – eine dort abgelegte gleichnamige Datei liefe mit Adminrechten.
        internal static string SysPath(string file)
        {
            if (Path.IsPathRooted(file)) return file;
            string p = Path.Combine(Environment.SystemDirectory, file);
            return File.Exists(p) ? p : file;
        }

        internal static string PowerShellExe
        {
            get
            {
                string p = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
                return File.Exists(p) ? p : "powershell.exe";
            }
        }

        // Öffnet Webseiten und Dateien über den Explorer des angemeldeten Nutzers – also OHNE die
        // Adminrechte der ToolBox (ein Browser sollte nie als Administrator laufen).
        internal static void OpenUnelevated(string target)
        {
            ProcessStartInfo psi = new ProcessStartInfo(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                "\"" + target.Replace("\"", "") + "\"");
            psi.UseShellExecute = false;
            Process.Start(psi);
        }

        void RunInWindow(string title, string script)
        {
            string full =
                "$Host.UI.RawUI.WindowTitle = '" + Q(title) + " – ToolBox'\n" +
                "$Host.UI.RawUI.BackgroundColor = 'Black'; $Host.UI.RawUI.ForegroundColor = 'Gray'; Clear-Host\n" +
                "Write-Host '" + Q(LF("credit", Telemetry.VERSION, CREATOR)) + "' -ForegroundColor DarkGray\n" +
                "Write-Host ''\n" +
                script +
                "Write-Host ''\nWrite-Host '" + Q(L("ps_done")) + "' -ForegroundColor Green\n";
            string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(full));
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(PowerShellExe,
                    "-NoExit -NoProfile -ExecutionPolicy Bypass -EncodedCommand " + enc);
                psi.UseShellExecute = true;
                Process.Start(psi);
                Log(LF("log_started", title), K_ACC);
            }
            catch (Exception ex)
            {
                Log(LF("log_error", title, ex.Message), K_ERR);
            }
        }
    }
}
