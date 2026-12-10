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
[assembly: System.Reflection.AssemblyVersion("6.2.0.0")]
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
    //  CMD-Intro: ASCII-Animation in einem Konsolenfenster vor dem Start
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
            {
                Console.Title = "C:\\Windows\\system32\\cmd.exe  -  TOOLBOX";
                try { Console.SetWindowSize(Math.Min(92, Console.LargestWindowWidth), Math.Min(28, Console.LargestWindowHeight)); } catch { }
                Console.BackgroundColor = ConsoleColor.Black;
                Console.Clear();
                try { Console.CursorVisible = false; } catch { }
                int w = 80;
                try { w = Console.WindowWidth; } catch { }

                // 1) Banner: jede Zeile wird von links nach rechts "eingescannt"
                Console.WriteLine();
                Console.WriteLine();
                int pad = Math.Max(0, (w - Art[0].Length) / 2);
                foreach (string line in Art)
                {
                    Console.Write(new string(' ', pad));
                    Console.ForegroundColor = acc;
                    for (int i = 0; i < line.Length; i += 6)
                    {
                        Console.Write(line.Substring(i, Math.Min(6, line.Length - i)));
                        Pause(4);
                    }
                    Console.WriteLine();
                }
                Console.WriteLine();

                // 2) Untertitel wird getippt
                Console.ForegroundColor = ConsoleColor.Gray;
                Type("[ system utility suite ]  ::  v" + Telemetry.VERSION + "  ::  by notnixxus", w, 7);
                Console.WriteLine();

                // 3) Boot-Zeilen
                string[] steps = de
                    ? new string[] { "lade module", "pruefe system", "starte oberflaeche" }
                    : new string[] { "loading modules", "checking system", "starting interface" };
                int bp = Math.Max(0, (w - 48) / 2);
                foreach (string s in steps)
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write(new string(' ', bp) + "> " + s + " " + new string('.', Math.Max(2, 30 - s.Length)) + " ");
                    Pause(160);
                    Console.ForegroundColor = acc;
                    Console.WriteLine("[ OK ]");
                }
                Console.WriteLine();

                // 4) Ladebalken
                const int N = 40;
                for (int i = 0; i <= N; i++)
                {
                    Console.ForegroundColor = acc;
                    Console.Write("\r" + new string(' ', bp) + "[" + new string('#', i) + new string('-', N - i) + "] " + (i * 100 / N).ToString().PadLeft(3) + "%");
                    Pause(16);
                }
                Console.WriteLine();
                Console.WriteLine();

                // 5) Weiter mit beliebiger Taste (wie "pause" in cmd)
                Console.ForegroundColor = ConsoleColor.White;
                string msg = de ? "Druecke eine beliebige Taste zum Fortfahren . . ." : "Press any key to continue . . .";
                Console.Write(new string(' ', Math.Max(0, (w - msg.Length) / 2)) + msg);
                if (waitKey) Console.ReadKey(true);
            }
        }

        // wartet, bricht aber sofort ab, sobald eine Taste gedrückt wurde (= Intro überspringen)
        static void Pause(int ms)
        {
            try { if (Console.KeyAvailable) return; } catch { }
            System.Threading.Thread.Sleep(ms);
        }

        static void Type(string s, int w, int delay)
        {
            Console.Write(new string(' ', Math.Max(0, (w - s.Length) / 2)));
            foreach (char c in s) { Console.Write(c); Pause(delay); }
            Console.WriteLine();
        }
    }

    // =====================================================================
    //  Farben & Schriften (Akzentfarbe umschaltbar)
    // =====================================================================
    static class Theme
    {
        // "Prüfstand"-Palette: kühles Graphit wie ein Messgeräte-Gehäuse
        public static readonly Color Bg       = Color.FromArgb(15, 18, 22);    // gehäuse (seitenfläche)
        public static readonly Color Side     = Color.FromArgb(8, 9, 11);      // rahmen: titel- und kanalleiste
        public static readonly Color Surface  = Color.FromArgb(22, 26, 32);    // paneel (karten, kacheln)
        public static readonly Color Surface2 = Color.FromArgb(31, 36, 43);    // blende (eingaben, nebenknöpfe)
        public static readonly Color Border   = Color.FromArgb(44, 51, 61);    // haarlinie
        public static readonly Color Text     = Color.FromArgb(221, 227, 234); // phosphor
        public static readonly Color Muted    = Color.FromArgb(130, 140, 154);
        public static readonly Color Faint    = Color.FromArgb(76, 85, 97);
        public static readonly Color Ok       = Color.FromArgb(51, 209, 122);
        public static readonly Color Warn     = Color.FromArgb(255, 194, 61);

        public static readonly Color[] Accents = {
            Color.FromArgb(230, 22, 45),   // Blutrot
            Color.FromArgb(0, 225, 110),   // Matrix
            Color.FromArgb(35, 140, 255),  // Cyber-Blau
            Color.FromArgb(175, 75, 255),  // Neon-Lila
            Color.FromArgb(255, 145, 0),   // Amber
            Color.FromArgb(0, 215, 235),   // Eis
        };
        public static readonly string[] PsColors = { "Red", "Green", "Blue", "Magenta", "DarkYellow", "Cyan" };

        public static int Current;
        public static Color Accent, AccentHi, AccentDim, AccentDark, AccentHover;

        static Theme() { InitFonts(); Apply(0); }

        public static void Apply(int i)
        {
            if (i < 0 || i >= Accents.Length) i = 0;
            Current = i;
            Color c = Accents[i];
            Accent = c;
            AccentHi = Lighten(c, 0.25);
            AccentDim = Scale(c, 0.52);
            AccentDark = Scale(c, 0.17);
            AccentHover = Scale(c, 0.13);
        }

        public static Color Scale(Color c, double f)
        {
            return Color.FromArgb((int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }

        public static Color Lighten(Color c, double f)
        {
            return Color.FromArgb(c.R + (int)((255 - c.R) * f), c.G + (int)((255 - c.G) * f), c.B + (int)((255 - c.B) * f));
        }

        public static Color Alpha(int a, Color c) { return Color.FromArgb(a, c.R, c.G, c.B); }

        // Maschinen-Ausgabe (Terminal, Werte, Uhr): Consolas
        public const string Mono = "Consolas";
        public static Font F(float size)  { return new Font(Mono, size); }
        public static Font FB(float size) { return new Font(Mono, size, FontStyle.Bold); }

        // Oberflächen-Sprache: Bahnschrift (DIN) -> Segoe UI -> Consolas
        static string dispReg = Mono, dispSemi = Mono, dispLight = Mono;
        static bool semiBold = true;
        public static bool HasDin;

        static void InitFonts()
        {
            try
            {
                HashSet<string> have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (InstalledFontCollection fc = new InstalledFontCollection())
                    foreach (FontFamily ff in fc.Families) have.Add(ff.Name);
                string[][] pref = {
                    new string[] { "Bahnschrift", "Bahnschrift SemiBold", "Bahnschrift Light" },
                    new string[] { "Segoe UI", "Segoe UI Semibold", "Segoe UI Light" } };
                foreach (string[] f in pref)
                {
                    if (!have.Contains(f[0])) continue;
                    dispReg = f[0];
                    if (have.Contains(f[1])) { dispSemi = f[1]; semiBold = false; } else { dispSemi = f[0]; semiBold = true; }
                    dispLight = have.Contains(f[2]) ? f[2] : f[0];
                    HasDin = f[0] == "Bahnschrift";
                    break;
                }
            }
            catch { }
        }

        public static Font D(float size)  { return new Font(dispReg, size); }
        public static Font DB(float size) { return semiBold ? new Font(dispSemi, size, FontStyle.Bold) : new Font(dispSemi, size); }
        public static Font DL(float size) { return new Font(dispLight, size); }

        // Fläche mit abgeschrägter Ecke oben rechts (wie eine gefräste Frontblende)
        public static GraphicsPath Bevel(RectangleF r, float c)
        {
            GraphicsPath p = new GraphicsPath();
            c = Math.Max(0, Math.Min(c, Math.Min(r.Width, r.Height) / 2));
            p.AddPolygon(new PointF[] { new PointF(r.Left, r.Top), new PointF(r.Right - c, r.Top),
                new PointF(r.Right, r.Top + c), new PointF(r.Right, r.Bottom), new PointF(r.Left, r.Bottom) });
            return p;
        }

        // Ecke einer Fläche in Hintergrundfarbe "ausschneiden"
        public static void CutCorner(Graphics g, int W, int c, Color bg)
        {
            if (c <= 0) return;
            using (SolidBrush b = new SolidBrush(bg))
                g.FillPolygon(b, new Point[] { new Point(W - c - 1, -1), new Point(W + 1, -1), new Point(W + 1, c + 1) });
        }
    }

    // =====================================================================
    //  Piktogramme der Kategorien (Linien-Symbole wie auf Messgeräten)
    // =====================================================================
    static class Glyph
    {
        public const int Tools = 0, Shield = 1, Net = 2, Chip = 3, Gauge = 4, Keys = 5, File = 6, Eye = 7, Gear = 8, Key = 9;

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
                        g.DrawRectangle(p, x + .06f * w, y + .26f * h, .88f * w, .50f * h);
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
            A("nav_tools", "Externe Tools", "External Tools");
            A("nav_sec", "Sicherheit", "Security");
            A("nav_net", "Netzwerk", "Network");
            A("nav_sys", "System", "System");
            A("nav_opt", "Optimierung", "Optimize");
            A("nav_kbd", "Maus & Tastatur", "Mouse & Keyboard");
            A("nav_set", "Einstellungen", "Settings");
            A("pg_kbd_h", "Maus- & Tastatursperre", "Mouse & keyboard lock");
            A("pg_kbd_hint", "Sperrt Maus oder Tastatur zum Reinigen. Entsperren per Taste, Zeitablauf oder Strg+Alt+Entf.", "Locks mouse or keyboard for cleaning. Unlock with a key, the timer or Ctrl+Alt+Del.");
            A("kbd_title", "TASTATUR-SPERRE", "KEYBOARD LOCK");
            A("kbd_desc", "Sperrt vorübergehend alle Tasten, damit du die Tastatur abwischen kannst, ohne versehentlich etwas einzugeben. Die Maus bleibt nutzbar.", "Temporarily blocks all keys so you can wipe the keyboard without typing anything by accident. The mouse stays usable.");
            A("kbd_seconds", "automatisch entsperren nach (sekunden)", "auto-unlock after (seconds)");
            A("kbd_lock", "TASTATUR SPERREN", "LOCK KEYBOARD");
            A("kbd_unlock", "TASTATUR ENTSPERREN", "UNLOCK KEYBOARD");
            A("kbd_locked", "\u25CF GESPERRT", "\u25CF LOCKED");
            A("kbd_ready", "\u25CF BEREIT", "\u25CF READY");
            A("kbd_remain", "automatische entsperrung in {0} s", "auto-unlock in {0} s");
            A("kbd_safe", "Zum Entsperren den Knopf anklicken (Maus) oder Strg+Alt+Entf drücken.", "To unlock, click the button (mouse) or press Ctrl+Alt+Del.");
            A("kbd_info_t", "SICHERHEIT", "SAFETY");
            A("kbd_info", "So funktioniert es:\n\n\u2022  Sperren blockiert alle Tasten – die Maus bleibt aktiv.\n\u2022  Entsperren: den Knopf anklicken (Maus) oder Strg+Alt+Entf.\n\u2022  Nach Ablauf der eingestellten Zeit wird automatisch entsperrt.\n\u2022  Beim Schließen der ToolBox wird die Sperre sofort aufgehoben.\n\nStrg+Alt+Entf kann Windows nie blockieren – das ist immer dein Notausgang.", "How it works:\n\n\u2022  Locking blocks all keys – the mouse stays active.\n\u2022  Unlock: click the button (mouse) or press Ctrl+Alt+Del.\n\u2022  After the set time it unlocks automatically.\n\u2022  Closing ToolBox lifts the lock immediately.\n\nWindows can never block Ctrl+Alt+Del – that is always your way out.");
            A("log_kbd_on", "[ !! ] tastatur gesperrt  ::  auto-entsperrung in {0}s", "[ !! ] keyboard locked  ::  auto-unlock in {0}s");
            A("log_kbd_off", "[ OK ] tastatur entsperrt", "[ OK ] keyboard unlocked");
            A("log_kbd_auto", "[ OK ] tastatur automatisch entsperrt", "[ OK ] keyboard auto-unlocked");
            A("log_kbd_fail", "[ !! ] tastatur-sperre fehlgeschlagen", "[ !! ] keyboard lock failed");
            A("nav_files", "Dateien", "Files");
            A("nav_priv", "Privatsphäre", "Privacy");
            A("pg_files_h", "Dateien", "Files");
            A("pg_files_hint", "Prüfsummen berechnen, doppelte Dateien finden und Dateien sicher löschen.", "Calculate checksums, find duplicate files and delete files securely.");
            A("pg_priv_h", "Privatsphäre", "Privacy");
            A("pg_priv_hint", "Weniger Datensammlung: Telemetrie, Nutzungsspuren und Werbe-ID.", "Less data collection: telemetry, usage traces and advertising ID.");
            A("t_wlanpw", "WLAN-PASSWÖRTER", "WIFI PASSWORDS");
            A("d_wlanpw", "Zeigt die Passwörter der WLAN-Netzwerke, die auf diesem PC gespeichert sind.", "Shows the passwords of the Wi-Fi networks saved on this PC.");
            A("t_dnscf", "DNS: CLOUDFLARE", "DNS: CLOUDFLARE");
            A("d_dnscf", "Stellt den DNS-Server – das „Telefonbuch“ für Webadressen – auf Cloudflare (1.1.1.1) um. Oft schneller und datenschutzfreundlicher.", "Switches the DNS server – the 'phone book' for web addresses – to Cloudflare (1.1.1.1). Often faster and more private.");
            A("t_speedtest", "SPEEDTEST", "SPEED TEST");
            A("d_speedtest", "Öffnet eine Webseite, die deine Internet-Geschwindigkeit misst.", "Opens a website that measures your internet speed.");
            A("t_devices", "GERÄTE IM NETZWERK", "NETWORK DEVICES");
            A("d_devices", "Zeigt alle Geräte, die gerade mit deinem Netzwerk verbunden sind – mit Name, IP- und MAC-Adresse.", "Shows every device currently connected to your network – with name, IP and MAC address.");
            A("dev_none", "kein aktives netzwerk gefunden – bist du per wlan oder kabel verbunden?", "no active network found – are you connected via wi-fi or cable?");
            A("dev_scan", "durchsuche {0} adressen im netz {1} ...", "scanning {0} addresses in {1} ...");
            A("dev_c_ip", "IP-ADRESSE", "IP ADDRESS");
            A("dev_c_name", "NAME", "NAME");
            A("dev_c_mac", "MAC-ADRESSE", "MAC ADDRESS");
            A("dev_c_type", "HINWEIS", "NOTE");
            A("dev_router", "router", "router");
            A("dev_self", "dieser pc", "this pc");
            A("dev_private", "private mac (meist handy/tablet)", "private mac (usually phone/tablet)");
            A("dev_device", "gerät", "device");
            A("dev_found", "{0} geräte gefunden", "{0} devices found");
            A("dev_tip", "tipp: geräte im standby antworten nicht immer – bei bedarf einfach nochmal starten.", "tip: devices in standby don't always answer – just run it again if needed.");
            A("t_ports", "OFFENE PORTS", "OPEN PORTS");
            A("d_ports", "Zeigt, welche Programme auf deinem PC auf Verbindungen aus dem Netzwerk warten.", "Shows which programs on your PC are waiting for incoming network connections.");
            A("t_events", "LETZTE FEHLER", "RECENT ERRORS");
            A("d_events", "Zeigt die letzten Fehlermeldungen von Windows und Programmen – hilft beim Finden von Problemen.", "Shows the latest error messages from Windows and programs – helps to find problems.");
            A("t_hosts", "HOSTS-DATEI", "HOSTS FILE");
            A("d_hosts", "Zeigt eine Windows-Datei, die einzelne Webadressen umleiten kann (eher für Fortgeschrittene).", "Shows a Windows file that can redirect individual web addresses (for advanced users).");
            A("t_bigfiles", "GROSSE DATEIEN", "LARGE FILES");
            A("d_bigfiles", "Sucht die größten Dateien in deinem persönlichen Ordner – praktisch, um Speicherplatz zu finden.", "Finds the largest files in your personal folder – useful to reclaim disk space.");
            A("t_winkey", "WINDOWS-SCHLÜSSEL", "WINDOWS KEY");
            A("d_winkey", "Zeigt den Windows-Produktschlüssel, der im BIOS des PCs hinterlegt ist – meist bei PCs mit vorinstalliertem Windows.", "Shows the Windows product key stored in the PC's BIOS – usually on PCs that came with Windows.");
            A("t_envvars", "UMGEBUNGSVARIABLEN", "ENVIRONMENT VARS");
            A("d_envvars", "Zeigt technische Windows-Einstellungen, die Programmen den Weg zu Ordnern weisen (für Fortgeschrittene).", "Shows technical Windows settings that point programs to folders (for advanced users).");
            A("t_startupmgr", "AUTOSTART VERWALTEN", "MANAGE STARTUP");
            A("d_startupmgr", "Öffnet die Übersicht der Autostart-Programme, um sie ein- oder auszuschalten.", "Opens the list of startup programs to switch them on or off.");
            A("t_ramclean", "RAM FREIGEBEN", "FREE RAM");
            A("d_ramclean", "Gibt Arbeitsspeicher frei, den Programme gerade nicht aktiv brauchen – hilft kurzfristig, wenn der RAM knapp ist.", "Frees memory that programs aren't actively using – a short-term help when RAM is running low.");
            A("t_hash", "DATEI-HASH", "FILE HASH");
            A("d_hash", "Berechnet den digitalen Fingerabdruck einer Datei – damit prüfst du, ob ein Download echt und unverändert ist.", "Calculates a file's digital fingerprint – lets you verify a download is genuine and unchanged.");
            A("t_dupes", "DOPPELTE DATEIEN", "DUPLICATE FILES");
            A("d_dupes", "Findet doppelt vorhandene Dateien in einem Ordner und zeigt, wie viel Platz frei werden könnte. Gelöscht wird nichts.", "Finds duplicate files in a folder and shows how much space could be freed. Nothing is deleted.");
            A("dup_pick", "Welchen Ordner soll ich durchsuchen? Am besten einen bestimmten Ordner wie Bilder, Downloads oder Dokumente.", "Which folder should be searched? Ideally a specific one like Pictures, Downloads or Documents.");
            A("dup_folder", "ordner: {0}", "folder: {0}");
            A("dup_nofolder", "ordner nicht gefunden.", "folder not found.");
            A("dup_drive", "ganzes laufwerk gewählt – das kann eine weile dauern.", "whole drive selected – this can take a while.");
            A("dup_collect", "{0} dateien gefunden ...", "{0} files found ...");
            A("dup_compare", "vergleiche {0} von {1} dateien mit gleicher größe ...", "comparing {0} of {1} files with the same size ...");
            A("dup_none", "keine doppelten dateien gefunden.", "no duplicate files found.");
            A("dup_order", "sortiert nach größe – die größten stehen ganz unten.", "sorted by size – the biggest are at the bottom.");
            A("dup_group", "{0}x dieselbe datei · je {1}", "{0}x the same file · {1} each");
            A("dup_found", "{0} doppelte dateien in {1} gruppen – {2} könnten frei werden.", "{0} duplicate files in {1} groups – {2} could be freed.");
            A("dup_cloud", "{0} dateien liegen nur in der cloud (z. b. onedrive) und wurden übersprungen, damit nichts heruntergeladen wird.", "{0} files are cloud-only (e.g. onedrive) and were skipped so nothing gets downloaded.");
            A("dup_tip", "tipp: behalte von jeder gruppe eine datei und lösche die anderen selbst im explorer. es wird nichts automatisch gelöscht, leere dateien zählen nicht mit.", "tip: keep one file of each group and delete the others yourself in explorer. nothing is deleted automatically, empty files are not counted.");
            A("hash_file", "datei: {0}", "file: {0}");
            A("hash_tip", "tipp: vergleiche den SHA256-wert mit dem auf der download-seite – sind beide gleich, ist die datei echt und unverändert.", "tip: compare the SHA256 value with the one on the download page – if both match, the file is genuine and unchanged.");
            A("sh_done", "datei überschrieben und gelöscht.", "file overwritten and deleted.");
            A("sh_fail", "konnte nicht gelöscht werden:", "could not be deleted:");
            A("sh_notfound", "datei nicht gefunden.", "file not found.");
            A("wg_missing", "winget fehlt auf diesem pc – installiere „App-Installer“ aus dem Microsoft Store und starte die funktion dann erneut.", "winget is missing on this pc – install \"App Installer\" from the Microsoft Store and run this again.");
            A("wpw_none", "(keine wlan-profile gefunden)", "(no wi-fi profiles found)");
            A("wpw_open", "(kein passwort gespeichert)", "(no password saved)");
            A("dcf_set", "dns auf 1.1.1.1 / 1.0.0.1 (cloudflare) gesetzt – adapter: {0}", "dns set to 1.1.1.1 / 1.0.0.1 (cloudflare) – adapter: {0}");
            A("dcf_undo", "zurück auf automatisch: netzwerkadapter > eigenschaften > IPv4 > dns-server automatisch beziehen.", "back to automatic: network adapter > properties > IPv4 > obtain dns server automatically.");
            A("dcf_none", "kein aktiver netzwerkadapter mit internet gefunden.", "no active network adapter with internet found.");
            A("dcf_fail", "dns konnte nicht geändert werden:", "dns could not be changed:");
            A("col_msg", "Meldung", "Message");
            A("col_time", "Zeit", "Time");
            A("big_search", "suche die größten dateien in {0} – das kann einen moment dauern ...", "searching the biggest files in {0} – this can take a moment ...");
            A("wk_found", "im bios gespeicherter windows-schlüssel:", "windows key stored in the bios:");
            A("wk_none", "kein windows-schlüssel im bios gespeichert – bei einer digitalen lizenz ist das normal.", "no windows key stored in the bios – that is normal with a digital license.");
            A("ram_done", "arbeitsspeicher von {0} programmen freigegeben.", "freed memory of {0} programs.");
            A("tel_done", "telemetrie reduziert: AllowTelemetry=0 gesetzt und dienst DiagTrack abgeschaltet.", "telemetry reduced: AllowTelemetry=0 set and DiagTrack service disabled.");
            A("tr_done", "temp-dateien, prefetch, zuletzt verwendet und zwischenablage geleert.", "temp files, prefetch, recent items and clipboard cleared.");
            A("adid_done", "werbe-id ist jetzt ausgeschaltet.", "advertising id is now turned off.");
            A("t_shred", "SICHER LÖSCHEN", "SECURE DELETE");
            A("d_shred", "Überschreibt eine Datei mit Zufallsdaten und löscht sie dann endgültig. Auf SSDs, USB-Sticks und in Cloud-Ordnern (z. B. OneDrive) ist das nicht 100 % sicher.", "Overwrites a file with random data, then deletes it for good. On SSDs, USB sticks and in cloud folders (e.g. OneDrive) this is not 100% guaranteed.");
            A("t_telemetry", "TELEMETRIE AUS", "TELEMETRY OFF");
            A("d_telemetry", "Verringert, wie viele Nutzungsdaten Windows automatisch an Microsoft sendet.", "Reduces how much usage data Windows automatically sends to Microsoft.");
            A("t_traces", "SPUREN LÖSCHEN", "CLEAR TRACES");
            A("d_traces", "Entfernt Nutzungsspuren: temporäre Dateien, die Liste zuletzt geöffneter Dateien und den Inhalt der Zwischenablage.", "Removes usage traces: temporary files, the list of recently opened files and the clipboard contents.");
            A("t_adid", "WERBE-ID AUS", "AD-ID OFF");
            A("d_adid", "Schaltet die Werbe-Kennung ab, mit der Windows personalisierte Werbung anzeigt.", "Turns off the advertising ID Windows uses to show personalized ads.");
            A("t_lockscreen", "BILDSCHIRM SPERREN", "LOCK SCREEN");
            A("d_lockscreen", "Sperrt den PC sofort – zum Weiterarbeiten ist wieder die Anmeldung nötig.", "Locks the PC immediately – signing in is required to continue.");
            A("c_dnscf", "Der DNS-Server wird auf 1.1.1.1 / 1.0.0.1 (Cloudflare) umgestellt. Fortfahren?", "The DNS server will be set to 1.1.1.1 / 1.0.0.1 (Cloudflare). Continue?");
            A("c_ramclean", "Ungenutzter Arbeitsspeicher wird freigegeben. Das kann kurz hängen. Fortfahren?", "Unused memory will be freed. It may briefly hang. Continue?");
            A("c_telemetry", "Die Windows-Telemetrie wird reduziert und der Dienst DiagTrack deaktiviert. Fortfahren?", "Windows telemetry will be reduced and the DiagTrack service disabled. Continue?");
            A("c_traces", "Temp, Prefetch, 'zuletzt verwendet' und die Zwischenablage werden geleert. Fortfahren?", "Temp, prefetch, recent items and the clipboard will be cleared. Continue?");
            A("c_shred", "Diese Datei wird überschrieben und unwiederbringlich gelöscht:\n\n{0}\n\nWirklich fortfahren?", "This file will be overwritten and deleted beyond recovery:\n\n{0}\n\nReally continue?");
            A("ms_title", "MAUS-SPERRE", "MOUSE LOCK");
            A("ms_desc", "Sperrt vorübergehend die Maus (Klicks und Bewegung), damit du sie reinigen kannst. Die Tastatur bleibt nutzbar.", "Temporarily blocks the mouse (clicks and movement) so you can clean it. The keyboard stays usable.");
            A("ms_lock", "MAUS SPERREN", "LOCK MOUSE");
            A("ms_unlock", "MAUS ENTSPERREN", "UNLOCK MOUSE");
            A("ms_remain", "automatische entsperrung in {0} s", "auto-unlock in {0} s");
            A("ms_safe", "Entsperren: Strg+Umschalt+M, Auto-Zeit oder Strg+Alt+Entf.", "Unlock: Ctrl+Shift+M, auto-time or Ctrl+Alt+Del.");
            A("log_ms_on", "[ !! ] maus gesperrt  ::  strg+umschalt+m zum entsperren ({0}s)", "[ !! ] mouse locked  ::  ctrl+shift+m to unlock ({0}s)");
            A("log_ms_off", "[ OK ] maus entsperrt", "[ OK ] mouse unlocked");
            A("log_ms_auto", "[ OK ] maus automatisch entsperrt", "[ OK ] mouse auto-unlocked");
            A("log_ms_fail", "[ !! ] maus-sperre fehlgeschlagen", "[ !! ] mouse lock failed");
            A("log_lockscreen", "[ OK ] bildschirm gesperrt", "[ OK ] screen locked");
            A("nav_admin", "Admin", "Admin");
            A("ad_nav_tip", "live-statistik \u00b7 für freigeschaltete nutzer", "live stats \u00b7 for enabled users");
            A("ad_manage", "ZUGRIFF VERWALTEN", "MANAGE ACCESS");
            A("ad_manage_tip", "festlegen, wer den admin-reiter sehen darf", "choose who may see the admin tab");
            A("acc_title", "ADMIN-ZUGRIFF", "ADMIN ACCESS");
            A("acc_intro", "Schalte pro Nutzer frei, wer den Admin-Reiter sehen darf. Neue Nutzer stehen auf AUS. Oben stehen die, die gerade online sind.", "Enable per user who may see the admin tab. New users start OFF. Online users are listed first.");
            A("acc_none", "noch keine nutzer vorhanden", "no users yet");
            A("acc_online", "online", "online");
            A("acc_offline", "offline", "offline");
            A("close", "SCHLIESSEN", "CLOSE");
            A("log_ad_grant", "[ OK ] admin-reiter freigeschaltet: {0}", "[ OK ] admin tab enabled: {0}");
            A("log_ad_revoke", "[ OK ] admin-reiter entzogen: {0}", "[ OK ] admin tab disabled: {0}");
            A("log_ad_granted", "[ OK ] du wurdest für den admin-reiter freigeschaltet", "[ OK ] you were enabled for the admin tab");
            A("log_ad_revoked", "[ !! ] dein admin-zugriff wurde entzogen", "[ !! ] your admin access was removed");
            A("pg_ad_h", "Admin", "Admin");
            A("pg_ad_hint", "Nur für dich sichtbar. Live-Daten aus Supabase.", "Visible only to you. Live data from Supabase.");
            A("ad_unlock_t", "ADMIN FREISCHALTEN", "UNLOCK ADMIN");
            A("ad_unlock_intro", "Dashboard-Passwort eingeben. Es wird auf dem Server geprüft und verschlüsselt auf diesem PC gespeichert.", "Enter the dashboard password. It is checked on the server and stored encrypted on this PC.");
            A("ad_pw", "DASHBOARD-PASSWORT", "DASHBOARD PASSWORD");
            A("ad_unlock_ok", "FREISCHALTEN", "UNLOCK");
            A("ad_e_wrong", "Passwort falsch.", "Wrong password.");
            A("ad_e_net", "keine verbindung zum server", "no connection to the server");
            A("ad_lock", "SPERREN", "LOCK");
            A("ad_dash", "DASHBOARD", "DASHBOARD");
            A("ad_dash_tip", "öffnet dashboard.html im browser\n(beim ersten mal datei auswählen)", "opens dashboard.html in the browser\n(choose the file the first time)");
            A("ad_dash_pick", "dashboard.html auswählen", "Select dashboard.html");
            A("ad_refresh", "\u27F3 AKTUALISIEREN", "\u27F3 REFRESH");
            A("ad_loading", "lade ...", "loading ...");
            A("ad_k_online", "ONLINE", "ONLINE");
            A("ad_k_inst", "INSTALLATIONEN", "INSTALLS");
            A("ad_k_active", "AKTIV HEUTE", "ACTIVE TODAY");
            A("ad_k_dl", "DOWNLOADS", "DOWNLOADS");
            A("ad_s_online", "eingeloggt: {0}", "logged in: {0}");
            A("ad_s_online0", "user mit lebenszeichen", "users with heartbeat");
            A("ad_s_inst", "+{0} heute  ::  {1} starts", "+{0} today  ::  {1} launches");
            A("ad_s_active", "7 t: {0}  ::  30 t: {1}", "7 d: {0}  ::  30 d: {1}");
            A("ad_s_dl", "tool-aufrufe 30 t: {0}", "tool uses 30 d: {0}");
            A("ad_sess", "SITZUNGEN  ::  7 TAGE", "SESSIONS  ::  7 DAYS");
            A("ad_sess_head", "name          login         dauer  version tools", "name          login         time   version tools");
            A("ad_no_sess", "noch keine sitzungen", "no sessions yet");
            A("ad_no_sess_fn", "sitzungs-funktion fehlt (supabase-update-v4.3.sql)", "session function missing (supabase-update-v4.3.sql)");
            A("ad_tools", "TOP TOOLS  ::  30 TAGE", "TOP TOOLS  ::  30 DAYS");
            A("ad_no_tools", "noch keine daten", "no data yet");
            A("ad_today", "heute", "today");
            A("ad_yesterday", "gestern", "yest.");
            A("log_ad_on", "[ OK ] admin-bereich freigeschaltet", "[ OK ] admin area unlocked");
            A("log_ad_off", "[ OK ] admin-bereich gesperrt", "[ OK ] admin area locked");
            A("log_ad_wrong", "[ !! ] admin-passwort ungültig  ::  bereich gesperrt", "[ !! ] admin password invalid  ::  area locked");
            A("log_ad_dash", "[ OK ] dashboard geöffnet", "[ OK ] dashboard opened");
            A("yes", "JA", "YES");
            A("no", "NEIN", "NO");
            A("creator", "ersteller :: ", "creator :: ");
            A("ready", "bereit", "ready");
            A("not_signed_in", "nicht angemeldet  ::  bitte einloggen", "not signed in  ::  please log in");
            A("tip_click", "klick = ausführen", "click = run");

            // ---- Externe Tools ----
            A("pg_tools_h", "Externe Tools", "External Tools");
            A("pg_tools_hint", "Auto-Clicker und Mausbeweger. Beide laufen auch im Hintergrund weiter – Start und Stopp per F7 und F8.", "Auto clicker and mouse mover. Both keep running in the background – start and stop with F7 and F8.");
            A("mv_title", "MAUSBEWEGER", "MOUSE MOVER");
            A("mv_desc", "Bewegt den Mauszeiger automatisch im eingestellten Takt – so geht der PC nicht in den Ruhemodus und du wirst nicht als abwesend angezeigt.", "Automatically moves the mouse cursor at the set interval – keeps the PC awake and stops you from appearing away.");
            A("mv_interval", "INTERVALL [SEKUNDEN]", "INTERVAL [SECONDS]");
            A("mv_mode", "MODUS", "MODE");
            A("mv_mode0", "Zufällige Position auf dem Bildschirm", "Random position on the screen");
            A("mv_mode1", "Kleine Bewegung (± 50 Pixel)", "Small movement (± 50 pixels)");
            A("mv_moves", "bewegungen : ", "moves      : ");
            A("mv_lastpos", "letzte_pos : ", "last_pos   : ");
            A("start", "START", "START");
            A("stop", "STOPP", "STOP");
            A("active", "AKTIV", "ACTIVE");
            A("inactive", "INAKTIV", "INACTIVE");
            A("ck_title", "AUTO-CLICKER", "AUTO CLICKER");
            A("ck_desc", "Klickt automatisch in einem einstellbaren Takt – Taste, Tempo, Anzahl und Zielpunkt frei wählbar. Start und Stopp auch per Taste F7.", "Automatically clicks at an adjustable rate – button, speed, count and target point are freely selectable. Start and stop also with the F7 key.");
            A("ck_interval", "KLICK-INTERVALL", "CLICK INTERVAL");
            A("ck_u_h", "std", "hrs");
            A("ck_u_m", "min", "min");
            A("ck_u_s", "sek", "sec");
            A("ck_u_ms", "ms", "ms");
            A("ck_button", "MAUSTASTE", "MOUSE BUTTON");
            A("ck_left", "Links", "Left");
            A("ck_right", "Rechts", "Right");
            A("ck_middle", "Mitte", "Middle");
            A("ck_type", "KLICK-TYP", "CLICK TYPE");
            A("ck_single", "Einfach", "Single");
            A("ck_double", "Doppelt", "Double");
            A("ck_rep", "WIEDERHOLUNG", "REPEAT");
            A("ck_rep_n", "mal", "times");
            A("ck_rep_until", "bis gestoppt", "until stopped");
            A("ck_pos", "ZIEL-POSITION", "TARGET POSITION");
            A("ck_pos_cur", "aktueller mauszeiger", "current cursor");
            A("ck_pos_fix", "fester punkt", "fixed point");
            A("ck_pick", "punkt wählen", "pick point");
            A("ck_pick_hint", "Klicke den Zielpunkt an.  (Esc = abbrechen)", "Click the target point.  (Esc = cancel)");
            A("ck_clicks", "klicks     : ", "clicks     : ");
            A("ck_rate", "rate       : ~", "rate       : ~");
            A("ck_per_s", " klicks/sek", " clicks/sec");

            // ---- Log ----
            A("log_init", "[ OK ] toolbox v{0} initialisiert  ::  9 kategorien geladen", "[ OK ] toolbox v{0} initialized  ::  9 categories loaded");
            A("log_st_on", "[ OK ] anonyme statistik: an", "[ OK ] anonymous statistics: on");
            A("log_st_off", "[ OK ] anonyme statistik: aus", "[ OK ] anonymous statistics: off");
            A("intro_title", "START-ANIMATION", "START ANIMATION");
            A("intro_desc", "Zeigt beim Öffnen ein CMD-Fenster mit ASCII-Animation. Beliebige Taste = weiter.", "Shows a CMD window with an ASCII animation on startup. Any key = continue.");
            A("log_intro_on", "[ OK ] start-animation: an", "[ OK ] start animation: on");
            A("log_intro_off", "[ OK ] start-animation: aus", "[ OK ] start animation: off");
            A("fx_title", "ANIMATIONEN", "ANIMATIONS");
            A("term_title", "TERMINAL", "TERMINAL");
            A("fx_desc", "Gleitende Reiter, Raster-Scan beim Seitenwechsel und Tipp-Effekt im Terminal.", "Sliding tabs, a raster scan when switching pages and a typing effect in the terminal.");
            A("log_fx_on", "[ OK ] animationen: an", "[ OK ] animations: on");
            A("log_fx_off", "[ OK ] animationen: aus", "[ OK ] animations: off");
            A("st_title", "STATISTIK", "STATISTICS");
            A("up_title", "UPDATES", "UPDATES");
            A("up_idle", "nicht geprüft", "not checked");
            A("up_checking", "prüfe ...", "checking ...");
            A("up_ok", "\u2713 aktuell", "\u2713 up to date");
            A("up_new", "\u25B2 v{0} verfügbar", "\u25B2 v{0} available");
            A("up_err", "GitHub nicht erreichbar", "GitHub unreachable");
            A("up_dl", "download {0}%", "download {0}%");
            A("up_btn_check", "PRÜFEN", "CHECK");
            A("up_btn_install", "INSTALLIEREN", "INSTALL");
            A("up_btn_open", "DOWNLOAD", "DOWNLOAD");
            A("up_notice", "\u25B2 UPDATE v{0} VERFÜGBAR", "\u25B2 UPDATE v{0} AVAILABLE");
            A("up_ask_title", "Update verfügbar", "Update available");
            A("up_ask", "ToolBox v{0} ist verfügbar (du hast v{1}).\n\nJetzt herunterladen und installieren?\nDie ToolBox startet danach automatisch neu.", "ToolBox v{0} is available (you have v{1}).\n\nDownload and install now?\nToolBox will restart automatically afterwards.");
            A("log_up_new", "[ !! ] update verfügbar: v{0}  ::  einstellungen -> updates", "[ !! ] update available: v{0}  ::  settings -> updates");
            A("log_up_ok", "[ OK ] toolbox ist aktuell (v{0})", "[ OK ] toolbox is up to date (v{0})");
            A("log_up_err", "[ -- ] update-prüfung fehlgeschlagen (keine verbindung)", "[ -- ] update check failed (no connection)");
            A("log_up_dl", "[ .. ] lade v{0} herunter ...", "[ .. ] downloading v{0} ...");
            A("log_up_fail", "[ !! ] update fehlgeschlagen: {0}", "[ !! ] update failed: {0}");
            A("log_up_restart", "[ OK ] update geladen  ::  toolbox startet neu ...", "[ OK ] update downloaded  ::  toolbox restarting ...");
            A("st_on_desc", "Anonyme Nutzungsdaten werden gesendet (Online-Zähler).", "Anonymous usage data is sent (online counter).");
            A("st_off_desc", "Es werden keine Nutzungsdaten gesendet.", "No usage data is sent.");
            A("st_nocfg", "Kein Statistik-Server eingerichtet – es wird nichts gesendet.", "No statistics server set up – nothing is sent.");
            A("st_on", "AN", "ON");
            A("st_off", "AUS", "OFF");
            A("consent_title", "Anonyme Statistik", "Anonymous statistics");
            A("consent_text", "Darf die ToolBox anonyme Nutzungsstatistiken senden?\n\nGesendet werden nur:\n•  eine zufällige Installations-ID\n•  dein frei gewählter Benutzername\n•  Programm- und Windows-Version\n•  Sprache und Design\n•  welche Tools benutzt werden\n•  Login- und Logout-Zeitpunkte (Sitzungen)\n\nKeine E-Mail, kein Passwort, keine Dateien.\nDu kannst das jederzeit unter Einstellungen ändern.",
                                  "May the ToolBox send anonymous usage statistics?\n\nOnly this is sent:\n•  a random installation ID\n•  your freely chosen username\n•  program and Windows version\n•  language and theme\n•  which tools are used\n•  sign-in and sign-out times (sessions)\n\nNo email, no password, no files.\nYou can change this anytime in Settings.");
            A("log_admin_ok", "[ OK ] administratorrechte aktiv", "[ OK ] administrator rights active");
            A("log_admin_no", "[WARN] keine administratorrechte - sfc / dism / temp eingeschränkt", "[WARN] no administrator rights - sfc / dism / temp limited");
            A("log_hk_ok", "[ OK ] hotkey {0} -> {1}", "[ OK ] hotkey {0} -> {1}");
            A("log_hk_fail", "[WARN] {0} ist bereits von einem anderen programm belegt", "[WARN] {0} is already used by another program");
            A("log_login", "[ OK ] angemeldet als {0}", "[ OK ] signed in as {0}");
            A("log_register", "[ OK ] neues konto erstellt: {0}", "[ OK ] new account created: {0}");
            A("log_mv_start", "mausbeweger gestartet  ::  intervall {0} s", "mouse mover started  ::  interval {0} s");
            A("log_mv_stop", "mausbeweger gestoppt  ({0} bewegungen)", "mouse mover stopped  ({0} moves)");
            A("log_ck_start", "auto-clicker gestartet  ::  {0} ms  ::  {1} / {2}", "auto clicker started  ::  {0} ms  ::  {1} / {2}");
            A("log_ck_stop", "auto-clicker gestoppt  ({0} klicks)", "auto clicker stopped  ({0} clicks)");
            A("log_started", "gestartet: {0}", "started: {0}");
            A("log_opened", "geöffnet: {0}", "opened: {0}");
            A("log_error", "[FEHLER] {0}: {1}", "[ERROR] {0}: {1}");
            A("log_cancel", "{0} abgebrochen", "{0} cancelled");
            A("log_lang", "[ OK ] sprache: deutsch", "[ OK ] language: english");
            A("log_theme", "[ OK ] design: {0}", "[ OK ] theme: {0}");

            // ---- Sicherheit ----
            A("pg_sec_h", "Sicherheit", "Security");
            A("pg_sec_hint", "Virenschutz, Updates und Systemreparatur. Jede Aktion öffnet ein eigenes Fenster.", "Antivirus, updates and system repair. Each action opens its own window.");
            A("t_winget", "PROGRAMME AKTUALISIEREN", "UPDATE PROGRAMS");
            A("d_winget", "Sucht für alle installierten Programme neuere Versionen und aktualisiert sie automatisch.", "Checks all installed programs for newer versions and updates them automatically.");
            A("t_quick", "VIRENSCAN // SCHNELL", "VIRUS SCAN // QUICK");
            A("d_quick", "Durchsucht die wichtigsten Bereiche des PCs schnell nach Viren und Schadsoftware.", "Quickly scans the most important areas of the PC for viruses and malware.");
            A("t_full", "VIRENSCAN // VOLLSTÄNDIG", "VIRUS SCAN // FULL");
            A("d_full", "Durchsucht wirklich alle Dateien gründlich nach Viren – sehr sorgfältig, dauert aber länger.", "Thoroughly scans every file for viruses – very careful, but takes longer.");
            A("t_defender", "DEFENDER-STATUS", "DEFENDER STATUS");
            A("d_defender", "Zeigt, ob der Windows-Virenschutz aktiv ist und ob zuletzt Bedrohungen gefunden wurden.", "Shows whether Windows virus protection is active and if any threats were found recently.");
            A("t_sfc", "SYSTEMDATEIEN PRÜFEN", "CHECK SYSTEM FILES");
            A("d_sfc", "Prüft wichtige Windows-Dateien auf Beschädigungen und repariert sie automatisch – hilft bei Fehlern.", "Checks important Windows files for damage and repairs them automatically – helps with errors.");
            A("t_dism", "WINDOWS-ABBILD REPARIEREN", "REPAIR WINDOWS IMAGE");
            A("d_dism", "Repariert die Windows-Grunddateien, falls die normale Reparatur (sfc) nicht ausreicht.", "Repairs the core Windows files if the normal repair (sfc) is not enough.");
            A("t_firewall", "FIREWALL-STATUS", "FIREWALL STATUS");
            A("d_firewall", "Zeigt, ob die Windows-Firewall – der Schutz vor Angriffen aus dem Netzwerk – überall aktiv ist.", "Shows whether the Windows firewall – protection against network attacks – is active everywhere.");
            A("t_temp", "TEMPORÄRE DATEIEN LÖSCHEN", "DELETE TEMPORARY FILES");
            A("d_temp", "Entfernt überflüssige temporäre Dateien von Windows und Programmen und schafft so Speicherplatz.", "Removes unnecessary temporary files from Windows and programs to free up disk space.");
            A("all_btn", "\u25B6  KOMPLETT-CHECK:  UPDATE + SCAN + DISM + SFC + TEMP", "\u25B6  FULL CHECK:  UPDATE + SCAN + DISM + SFC + TEMP");
            A("all_desc", "führt 01 → 02 → 06 → 05 → 08 nacheinander in einem fenster aus", "runs 01 → 02 → 06 → 05 → 08 one after another in one window");
            A("all_title", "Komplett-Check", "Full check");

            // ---- Netzwerk ----
            A("pg_net_h", "Netzwerk", "Network");
            A("pg_net_hint", "Verbindung prüfen, Adressen anzeigen und Netzwerkprobleme beheben.", "Check the connection, show addresses and fix network problems.");
            A("t_ipconfig", "IP-KONFIGURATION", "IP CONFIGURATION");
            A("d_ipconfig", "Zeigt die Netzwerk-Adressen deines PCs, zum Beispiel IP-Adresse und Router.", "Shows your PC's network addresses, such as IP address and router.");
            A("t_pubip", "ÖFFENTLICHE IP", "PUBLIC IP");
            A("d_pubip", "Zeigt die Adresse, unter der dein PC im Internet nach außen sichtbar ist.", "Shows the address your PC is visible under on the internet.");
            A("t_ping", "PING-TEST", "PING TEST");
            A("d_ping", "Prüft, ob die Internetverbindung funktioniert und wie schnell sie antwortet.", "Checks whether the internet connection works and how fast it responds.");
            A("t_tracert", "TRACEROUTE", "TRACEROUTE");
            A("d_tracert", "Zeigt den Weg deiner Daten ins Internet mit allen Zwischenstationen.", "Shows the path your data takes to the internet, with every hop along the way.");
            A("t_conn", "AKTIVE VERBINDUNGEN", "ACTIVE CONNECTIONS");
            A("d_conn", "Zeigt, welche Programme gerade aktiv mit dem Internet verbunden sind.", "Shows which programs are currently connected to the internet.");
            A("t_wlan", "WLAN-PROFILE", "WI-FI PROFILES");
            A("d_wlan", "Zeigt deine gespeicherten WLAN-Netzwerke und Infos zur aktuellen Verbindung.", "Shows your saved Wi-Fi networks and details about the current connection.");
            A("t_dns", "DNS-CACHE LEEREN", "FLUSH DNS CACHE");
            A("d_dns", "Leert den Zwischenspeicher für Webadressen – hilft, wenn Webseiten nicht richtig laden.", "Clears the web address cache – helps when websites do not load correctly.");
            A("t_netreset", "NETZWERK ZURÜCKSETZEN", "RESET NETWORK");
            A("d_netreset", "Setzt alle Netzwerk-Einstellungen auf Standard zurück – der letzte Ausweg bei Internetproblemen.", "Resets all network settings to default – a last resort for stubborn internet problems.");

            // ---- System ----
            A("pg_sys_h", "System", "System");
            A("pg_sys_hint", "Live-Auslastung, Systeminfos und die wichtigsten Windows-Werkzeuge.", "Live usage, system info and the key Windows tools.");
            A("monitor", "LIVE-MONITOR", "LIVE MONITOR");
            A("threads", " threads", " threads");
            A("t_sysinfo", "SYSTEMINFO", "SYSTEM INFO");
            A("d_sysinfo", "Zeigt eine Übersicht über deinen PC: Hardware, Windows-Version und Installationsdatum.", "Shows an overview of your PC: hardware, Windows version and install date.");
            A("t_programs", "PROGRAMME", "PROGRAMS");
            A("d_programs", "Zeigt eine Liste aller auf dem PC installierten Programme.", "Shows a list of all programs installed on the PC.");
            A("t_autostart", "AUTOSTART", "STARTUP");
            A("d_autostart", "Zeigt, welche Programme mit Windows automatisch starten (nur Anzeige – ändern unter Optimierung).", "Shows which programs start automatically with Windows (view only – change them under Optimize).");
            A("t_battery", "AKKUBERICHT", "BATTERY REPORT");
            A("d_battery", "Erstellt bei Laptops einen Bericht über den Zustand des Akkus.", "Creates a report about the battery's health (for laptops).");
            A("t_cleanmgr", "DATENTRÄGER-CLEANUP", "DISK CLEANUP");
            A("d_cleanmgr", "Öffnet das Windows-Werkzeug, mit dem du unnötige Dateien entfernst und Speicher freigibst.", "Opens the Windows tool to remove unnecessary files and free up space.");
            A("t_recycle", "PAPIERKORB LEEREN", "EMPTY RECYCLE BIN");
            A("d_recycle", "Leert den Papierkorb und löscht die enthaltenen Dateien endgültig.", "Empties the recycle bin and deletes its files permanently.");
            A("t_taskmgr", "TASK-MANAGER", "TASK MANAGER");
            A("d_taskmgr", "Öffnet den Task-Manager: zeigt laufende Programme und wie stark der PC ausgelastet ist.", "Opens Task Manager: shows running programs and how busy the PC is.");
            A("t_devmgr", "GERÄTE-MANAGER", "DEVICE MANAGER");
            A("d_devmgr", "Öffnet den Geräte-Manager, um angeschlossene Hardware und Treiber zu verwalten.", "Opens Device Manager to manage connected hardware and drivers.");
            A("t_services", "DIENSTE", "SERVICES");
            A("d_services", "Öffnet die Windows-Dienste – Hintergrundprogramme, die man starten oder stoppen kann.", "Opens Windows Services – background programs you can start or stop.");

            // ---- Optimierung ----
            A("pg_opt_h", "Optimierung", "Optimization");
            A("pg_opt_hint", "Windows aufräumen und beschleunigen. Erstelle vorher einen Wiederherstellungspunkt.", "Clean up and speed up Windows. Create a restore point first.");
            A("t_winutil", "CHRIS TITUS WINUTIL", "CHRIS TITUS WINUTIL");
            A("d_winutil", "Startet ein bekanntes Zusatz-Werkzeug (Chris Titus), um Windows aufzuräumen, unnötige Apps zu entfernen und Einstellungen zu verbessern.", "Launches a well-known extra tool (Chris Titus) to clean up Windows, remove unneeded apps and improve settings.");
            A("t_restore", "WIEDERHERSTELLUNGSPUNKT", "CREATE RESTORE POINT");
            A("d_restore", "Legt einen Sicherungspunkt an, zu dem du Windows später zurücksetzen kannst, falls etwas schiefgeht.", "Creates a restore point you can roll Windows back to later if something goes wrong.");
            A("t_rstrui", "SYSTEMWIEDERHERSTELLUNG", "SYSTEM RESTORE");
            A("d_rstrui", "Öffnet die Windows-Funktion, mit der du den PC auf einen früheren, funktionierenden Zustand zurücksetzt.", "Opens the Windows feature to restore the PC to an earlier, working state.");
            A("t_ultimate", "ULTIMATIVE LEISTUNG", "ULTIMATE PERFORMANCE");
            A("d_ultimate", "Aktiviert einen versteckten Energieplan für maximale Leistung (verbraucht etwas mehr Strom).", "Enables a hidden power plan for maximum performance (uses a bit more energy).");
            A("t_powercfg", "ENERGIEOPTIONEN", "POWER OPTIONS");
            A("d_powercfg", "Öffnet die Energieoptionen, um zwischen Stromsparen und Leistung zu wechseln.", "Opens the power options to switch between saving energy and performance.");
            A("t_optimize", "LAUFWERK OPTIMIEREN", "OPTIMIZE DRIVE");
            A("d_optimize", "Optimiert das Windows-Laufwerk C: (Festplatte oder SSD), damit es zuverlässig schnell bleibt.", "Optimizes the Windows drive C: (hard drive or SSD) so it stays reliably fast.");
            A("t_wucache", "UPDATE-CACHE LEEREN", "CLEAR UPDATE CACHE");
            A("d_wucache", "Löscht bereits heruntergeladene Update-Dateien – hilft, wenn Windows-Updates hängen bleiben.", "Deletes already downloaded update files – helps when Windows updates get stuck.");
            A("t_visualfx", "VISUELLE EFFEKTE", "VISUAL EFFECTS");
            A("d_visualfx", "Öffnet die Leistungsoptionen von Windows. Dort schaltest du Animationen und optische Effekte ab – ältere PCs laufen dann flüssiger.", "Opens the Windows performance options. Turn off animations and visual effects there – older PCs then run smoother.");
            A("opt_info_t", "HINWEIS ZU WINUTIL", "ABOUT WINUTIL");
            A("opt_info", "Open-Source-Tool von Chris Titus Tech (github.com/ChrisTitusTech/winutil) – wird bei jedem Start frisch geladen und mit Admin-Rechten ausgeführt. Vorher Kachel 02 nutzen!",
                          "Open-source tool by Chris Titus Tech (github.com/ChrisTitusTech/winutil) – downloaded fresh on every start and run with admin rights. Use tile 02 first!");
            A("c_winutil", "Chris Titus WinUtil wird jetzt aus dem Internet geladen (christitus.com/win) und mit Administratorrechten ausgeführt.\n\nEs ist ein Open-Source-Tool eines Drittanbieters. Es kann Programme installieren oder entfernen und viele Windows-Einstellungen ändern.\n\nTipp: Vorher einen Wiederherstellungspunkt erstellen (Kachel 02).\n\nFortfahren?",
                             "Chris Titus WinUtil will now be downloaded (christitus.com/win) and run with administrator rights.\n\nIt is a third-party open-source tool. It can install or remove programs and change many Windows settings.\n\nTip: create a restore point first (tile 02).\n\nContinue?");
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
            A("pg_set_hint", "Konto, Sprache, Design und Updates. Alles wird für dein Konto gespeichert.", "Account, language, theme and updates. Everything is saved to your account.");
            A("acc", "KONTO", "ACCOUNT");
            A("acc_name", "name     : ", "name     : ");
            A("acc_email", "e-mail   : ", "email    : ");
            A("name_none", "(keiner)", "(none)");
            A("name_edit", "ÄNDERN", "EDIT");
            A("chname", "BENUTZERNAME ÄNDERN", "CHANGE USERNAME");
            A("chname_intro", "Dein Anzeigename (2–24 Zeichen). Bei eingeschalteter Statistik sieht ihn auch der Ersteller.", "Your display name (2–24 characters). With statistics on, the creator can see it too.");
            A("chname_ok", "SPEICHERN", "SAVE");
            A("log_name", "[ OK ] benutzername geändert", "[ OK ] username changed");
            A("acc_created", "erstellt : ", "created  : ");
            A("acc_store", "speicher : lokal (dieser pc)", "storage  : local (this pc)");
            A("logout", "\u23FB  ABMELDEN", "\u23FB  SIGN OUT");
            A("lang", "SPRACHE", "LANGUAGE");
            A("lang_desc", "Sprache der gesamten Oberfläche und der Terminal-Fenster.", "Language of the entire interface and terminal windows.");
            A("design", "DESIGN", "THEME");
            A("design_desc", "Akzentfarbe für das gesamte Programm.", "Accent color for the entire program.");
            A("th0", "BLUTROT", "BLOOD RED");
            A("th1", "MATRIX", "MATRIX");
            A("th2", "CYBER-BLAU", "CYBER BLUE");
            A("th3", "NEON-LILA", "NEON PURPLE");
            A("th4", "AMBER", "AMBER");
            A("th5", "EIS", "ICE");

            // ---- Login / Registrierung ----
            A("login_title", "LOGIN", "SIGN IN");
            A("reg_title", "KONTO ERSTELLEN", "CREATE ACCOUNT");
            A("login_sub", "Melde dich an, um die ToolBox zu nutzen.", "Sign in to use the ToolBox.");
            A("reg_sub", "Lege ein Konto mit Benutzername, E-Mail und Passwort an.", "Create an account with username, email and password.");
            A("f_email", "E-MAIL", "EMAIL");
            A("f_pw", "PASSWORT", "PASSWORD");
            A("f_name", "BENUTZERNAME", "USERNAME");
            A("f_pw2", "PASSWORT WIEDERHOLEN", "REPEAT PASSWORD");
            A("btn_login", "\u25B6  ANMELDEN", "\u25B6  SIGN IN");
            A("btn_reg", "\u25B6  KONTO ERSTELLEN", "\u25B6  CREATE ACCOUNT");
            A("to_reg", "Noch kein Konto?  Jetzt registrieren  →", "No account yet?  Register now  →");
            A("to_login", "Schon ein Konto?  Zur Anmeldung  →", "Already have an account?  Sign in  →");
            A("local_note", "Konto nur lokal auf diesem PC  ::  Passwort als sicherer Hash", "Account stored locally on this PC  ::  password as secure hash");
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
            A("forgot_title", "PASSWORT ZURÜCKSETZEN", "RESET PASSWORD");
            A("forgot_sub", "Neues Passwort mit deinem Wiederherstellungscode setzen.", "Set a new password with your recovery code.");
            A("f_code", "WIEDERHERSTELLUNGSCODE", "RECOVERY CODE");
            A("f_newpw", "NEUES PASSWORT", "NEW PASSWORD");
            A("f_oldpw", "AKTUELLES PASSWORT", "CURRENT PASSWORD");
            A("btn_reset", "▶  PASSWORT ZURÜCKSETZEN", "▶  RESET PASSWORD");
            A("back_login", "←  Zurück zur Anmeldung", "←  Back to sign in");
            A("e_nocode", "Für dieses Konto gibt es keinen Wiederherstellungscode.", "This account has no recovery code.");
            A("e_code", "E-Mail oder Wiederherstellungscode ist falsch.", "Wrong email or recovery code.");
            A("e_oldpw", "Das aktuelle Passwort ist falsch.", "The current password is wrong.");
            A("rc_title", "WIEDERHERSTELLUNGSCODE", "RECOVERY CODE");
            A("rc_text", "Mit diesem Code kannst du dein Passwort zurücksetzen, falls du es vergisst. Er wird nur jetzt angezeigt – schreib ihn auf oder speichere ihn sicher.",
                         "Use this code to reset your password if you forget it. It is shown only now – write it down or store it somewhere safe.");
            A("rc_hint", "Ohne diesen Code kann ein vergessenes Passwort nicht zurückgesetzt werden. Einen neuen Code bekommst du jederzeit unter Einstellungen → Konto.",
                         "Without this code a forgotten password cannot be reset. You can create a new code anytime under Settings → Account.");
            A("rc_copy", "KOPIEREN", "COPY");
            A("rc_copied", "KOPIERT ✓", "COPIED ✓");
            A("rc_ok", "GESPEICHERT", "SAVED");
            A("cancel", "ABBRECHEN", "CANCEL");
            A("chpw", "PASSWORT ÄNDERN", "CHANGE PASSWORD");
            A("chpw_intro", "Gib dein aktuelles Passwort und zweimal dein neues Passwort ein.", "Enter your current password and your new password twice.");
            A("chpw_ok", "ÄNDERN", "CHANGE");
            A("newcode_t", "NEUER WIEDERHERSTELLUNGSCODE", "NEW RECOVERY CODE");
            A("newcode_btn", "NEUER CODE", "NEW CODE");
            A("newcode_btn0", "CODE ERSTELLEN", "CREATE CODE");
            A("newcode_intro", "Erstellt einen neuen Wiederherstellungscode. Ein alter Code wird damit ungültig.", "Creates a new recovery code. Any old code stops working.");
            A("newcode_ok", "ERSTELLEN", "CREATE");
            A("acc_remember", "merken   : ", "remember : ");
            A("acc_code", "code     : ", "code     : ");
            A("on", "an", "on");
            A("off", "aus", "off");
            A("code_yes", "vorhanden", "set up");
            A("code_no", "fehlt!", "missing!");
            A("log_auto", "[ OK ] automatisch angemeldet (anmeldung gemerkt)", "[ OK ] signed in automatically (remembered)");
            A("log_no_code", "[WARN] kein wiederherstellungscode - unter einstellungen erstellen", "[WARN] no recovery code - create one in settings");
            A("log_pw_changed", "[ OK ] passwort geändert", "[ OK ] password changed");
            A("log_pw_reset", "[ OK ] passwort zurückgesetzt  ::  neuer wiederherstellungscode erstellt", "[ OK ] password reset  ::  new recovery code created");
            A("log_code_new", "[ OK ] neuer wiederherstellungscode erstellt", "[ OK ] new recovery code created");

            // ---- Texte in den Terminal-Fenstern ----
            A("ps_done", "[ OK ] Fertig. Dieses Fenster kann geschlossen werden.", "[ OK ] Done. You can close this window.");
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

        public static void SavePrefs(string lastEmail, int lang, int theme)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(PrefFile, (lastEmail ?? "") + "\t" + lang + "\t" + theme + "\t" + StatsConsent + "\t" + IntroEnabled + "\t" + FxEnabled, Encoding.UTF8);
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
    //  Paneel mit abgeschrägter Ecke; baut sich per Raster-Scan auf
    // =====================================================================
    class Card : Panel
    {
        public string Title;
        public bool Corners = true;      // abgeschrägte ecke oben rechts
        float appear = 1f;

        public Card()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Surface;
        }

        // Raster-Scan: eine Linie läuft von oben nach unten, darüber ist das Paneel fertig.
        // Bedienelemente erscheinen, sobald die Linie sie erreicht.
        public void PlayAppear(int delay)
        {
            if (!Fx.Enabled) return;
            List<Control> kids = new List<Control>();
            foreach (Control c in Controls) if (c.Visible) kids.Add(c);
            foreach (Control c in kids) c.Visible = false;
            Fx.Tween(420, delay, delegate (double t)
            {
                if (IsDisposed) return;
                appear = (float)t;
                int ry = (int)(Height * t);
                foreach (Control c in kids) if (!c.IsDisposed && !c.Visible && c.Top < ry) c.Visible = true;
                Invalidate();
            }, delegate { foreach (Control c in kids) if (!c.IsDisposed) c.Visible = true; }, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            Color pb = Parent != null ? Parent.BackColor : Theme.Bg;
            int c = Corners ? (int)Math.Round(14 * s) : 0;

            Theme.CutCorner(g, W, c, pb);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0.5f, 0.5f, W - 1, H - 1), c))
            using (Pen p = new Pen(Theme.Border)) g.DrawPath(p, gp);
            if (c > 0)   // die abgeschrägte kante trägt die akzentfarbe
                using (Pen p = new Pen(Theme.Accent, Math.Max(1.5f, 2f * s)))
                    g.DrawLine(p, W - c - 0.5f, 0.5f, W - 0.5f, c + 0.5f);
            g.SmoothingMode = SmoothingMode.None;

            if (!string.IsNullOrEmpty(Title))
            {
                using (Font f = Theme.DB(10.5f))
                    TextRenderer.DrawText(g, Title, f, new Point((int)(16 * s), (int)(12 * s)), Theme.Text, TextFormatFlags.NoPrefix);
                int ly = (int)(40 * s);
                using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, (int)(16 * s), ly, W - (int)(16 * s), ly);
            }

            if (appear < 1f)
            {
                int ry = (int)(H * appear);
                using (SolidBrush cover = new SolidBrush(pb)) g.FillRectangle(cover, 0, ry, W, H - ry);
                ScanLine(g, 0, ry, W, s);
            }
        }

        // leuchtende abtastlinie (auch von den kacheln benutzt)
        public static void ScanLine(Graphics g, int x, int y, int w, float s)
        {
            int gh = (int)(14 * s);
            if (y > 1)
                using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(x, y - gh - 1, Math.Max(1, w), gh + 1),
                           Theme.Alpha(0, Theme.Accent), Theme.Alpha(70, Theme.Accent), 90f))
                    g.FillRectangle(lg, x, Math.Max(0, y - gh), w, Math.Min(gh, y));
            using (SolidBrush b = new SolidBrush(Theme.AccentHi)) g.FillRectangle(b, x, y - 1, w, Math.Max(1, (int)Math.Round(2 * s)));
        }
    }

    // =====================================================================
    //  Buttons
    // =====================================================================
    class HackButton : Button
    {
        int mode;                 // 0 = primär, 1 = neben, 2 = läuft, 3 = link
        bool down;
        float hv, hvTarget;
        readonly Func<bool> hoverJob, pulseJob;

        public HackButton(string text, bool primary)
        {
            Text = text;
            FlatStyle = FlatStyle.Flat;
            Font = Theme.FB(10f);
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
            FlatAppearance.BorderSize = 1;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            hoverJob = delegate { if (IsDisposed) return false; bool m = Fx.Approach(ref hv, hvTarget, 110f); Invalidate(); return m; };
            pulseJob = delegate { if (IsDisposed || mode != 2) { if (!IsDisposed) Invalidate(); return false; } Invalidate(); return true; };
            if (primary) SetPrimary(); else SetSecondary();
        }

        public void SetPrimary()   { mode = 0; Invalidate(); }
        public void SetSecondary() { mode = 1; Invalidate(); }
        public void SetRunning()   { mode = 2; Invalidate(); if (Fx.Enabled) Fx.Run(pulseJob); }
        public void SetLink()      { mode = 3; Font = Theme.F(9f); Invalidate(); }

        protected override void OnMouseEnter(EventArgs e) { hvTarget = 1f; if (Fx.Enabled) Fx.Run(hoverJob); else { hv = 1f; Invalidate(); } base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hvTarget = 0f; down = false; if (Fx.Enabled) Fx.Run(hoverJob); else { hv = 0f; Invalidate(); } base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            Color pb = Parent != null ? Parent.BackColor : Theme.Surface;
            g.Clear(pb);
            TextFormatFlags tf = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                 TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

            if (mode == 3)   // link: nur text
            {
                using (Font f = Theme.D(Font.SizeInPoints + 0.5f))
                    TextRenderer.DrawText(g, Text, f, new Rectangle(0, 0, W, H), Fx.Mix(Theme.Muted, Theme.Accent, hv), tf);
                return;
            }

            Color fill, edge, txt;
            Color a = Theme.Accent;
            bool bright = (0.299 * a.R + 0.587 * a.G + 0.114 * a.B) > 130;
            if (!Enabled) { fill = Theme.Surface2; edge = Theme.Border; txt = Theme.Faint; }
            else if (mode == 0)
            {
                fill = down ? Theme.AccentDim : Fx.Mix(a, Theme.AccentHi, hv * 0.7);
                edge = fill; txt = bright ? Color.Black : Color.White;
            }
            else if (mode == 2)
            {
                fill = down ? Theme.AccentDim : Fx.Mix(Theme.AccentDark, Theme.Scale(a, 0.28), hv);
                double ph = Fx.Enabled ? 0.5 + 0.5 * Math.Sin(Fx.Now / 1100.0 * 2 * Math.PI) : 1;
                edge = Fx.Mix(Theme.AccentDim, Theme.AccentHi, ph); txt = Theme.AccentHi;
            }
            else
            {
                fill = down ? Theme.AccentDark : Fx.Mix(Theme.Surface2, Theme.Lighten(Theme.Surface2, 0.06), hv);
                edge = Fx.Mix(Theme.Border, a, hv); txt = Fx.Mix(Theme.Text, Color.White, hv);
            }

            int c = (int)Math.Round(7 * s);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0, 0, W, H), c))
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0.5f, 0.5f, W - 1, H - 1), c))
            using (Pen p = new Pen(edge, mode == 2 ? Math.Max(1f, 1.6f * s) : 1f)) g.DrawPath(p, gp);
            g.SmoothingMode = SmoothingMode.None;

            Rectangle tr = new Rectangle(0, 0, W, H);
            if (mode == 2)   // laufend: pulsierende status-led vor dem text
            {
                double ph = Fx.Enabled ? 0.5 + 0.5 * Math.Sin(Fx.Now / 1100.0 * 2 * Math.PI) : 1;
                int d = (int)Math.Round(7 * s), lx = (int)(14 * s), ly = (H - d) / 2;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush gl = new SolidBrush(Theme.Alpha((int)(50 + 70 * ph), Theme.AccentHi))) g.FillEllipse(gl, lx - d / 2f, ly - d / 2f, d * 2f, d * 2f);
                using (SolidBrush led = new SolidBrush(Fx.Mix(Theme.Accent, Theme.Lighten(Theme.AccentHi, 0.4), ph))) g.FillEllipse(led, lx, ly, d, d);
                g.SmoothingMode = SmoothingMode.None;
            }
            using (Font f = Theme.DB(Font.SizeInPoints + 0.5f))
                TextRenderer.DrawText(g, Text, f, tr, txt, tf);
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
            g.Clear(Parent != null ? Parent.BackColor : Theme.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int box = (int)(16 * s), y = (Height - box) / 2, c = (int)Math.Round(4 * s);
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0, y, box, box), c))
            using (SolidBrush b = new SolidBrush(chk ? Theme.Accent : Theme.Surface2)) g.FillPath(b, gp);
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0.5f, y + 0.5f, box - 1, box - 1), c))
            using (Pen p = new Pen(chk || hover || Focused ? Theme.Accent : Theme.Border)) g.DrawPath(p, gp);
            if (chk)
            {
                Color a = Theme.Accent;
                Color mark = (0.299 * a.R + 0.587 * a.G + 0.114 * a.B) > 130 ? Color.Black : Color.White;
                using (Pen p = new Pen(mark, 2 * s))
                    g.DrawLines(p, new PointF[] { new PointF(3.5f * s, y + 8 * s), new PointF(6.5f * s, y + 11.5f * s), new PointF(12.5f * s, y + 4.5f * s) });
            }
            g.SmoothingMode = SmoothingMode.None;
            using (Font f = Theme.D(9.5f))
                TextRenderer.DrawText(g, Text, f, new Rectangle(box + (int)(9 * s), 0, Width, Height),
                    chk || hover ? Theme.Text : Theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    // =====================================================================
    //  Fensterknopf (minimieren / schließen) für die randlosen Fenster
    // =====================================================================
    class WinButton : Control
    {
        public const int Min = 0, Close = 1;
        readonly int kind;
        bool hover;

        public WinButton(int kind)
        {
            this.kind = kind;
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
            Color bg = Parent != null ? Parent.BackColor : Theme.Side;
            g.Clear(hover ? (kind == Close ? Color.FromArgb(196, 43, 43) : Theme.Surface2) : bg);
            float m = 5 * s, cx = Width / 2f, cy = Height / 2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(hover ? Color.White : Theme.Muted, Math.Max(1f, 1.3f * s)))
            {
                if (kind == Close) { g.DrawLine(p, cx - m, cy - m, cx + m, cy + m); g.DrawLine(p, cx - m, cy + m, cx + m, cy - m); }
                else g.DrawLine(p, cx - m, cy, cx + m, cy);
            }
        }
    }

    // =====================================================================
    //  Status-LED mit kurzem Text ("aktiv" / "inaktiv")
    // =====================================================================
    class LedChip : Label
    {
        public LedChip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            g.Clear(BackColor);
            bool on = Text.StartsWith("\u25CF");
            string t = Text.TrimStart('\u25CF', '\u25CB', ' ');
            using (Font f = Theme.DB(9f))
            {
                TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
                int tw = TextRenderer.MeasureText(g, t, f, Size.Empty, fl).Width;
                int x = Width - tw - 2;
                TextRenderer.DrawText(g, t, f, new Rectangle(x, 0, tw + 2, Height), on ? Theme.Text : Theme.Faint, fl);
                int d = (int)Math.Round(7 * s), lx = x - d - (int)(8 * s), ly = (Height - d) / 2;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (on)
                {
                    using (SolidBrush gl = new SolidBrush(Theme.Alpha(70, ForeColor))) g.FillEllipse(gl, lx - d * 0.6f, ly - d * 0.6f, d * 2.2f, d * 2.2f);
                    using (SolidBrush b = new SolidBrush(ForeColor)) g.FillEllipse(b, lx, ly, d, d);
                }
                else using (Pen p = new Pen(Theme.Faint, Math.Max(1f, 1.2f * s))) g.DrawEllipse(p, lx, ly, d, d);
            }
        }
    }

    // =====================================================================
    //  Dialogfenster im gleichen Stil (randlos, verschiebbar, Esc schließt)
    // =====================================================================
    class DarkDialog : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);

        public Card Root;
        readonly float k;

        public DarkDialog(string title, int w, int h, float k)
        {
            this.k = k;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "TOOLBOX  //  " + title;
            BackColor = Theme.Side;
            ForeColor = Theme.Text;
            Font = Theme.F(10f);
            KeyPreview = true;
            ClientSize = new Size((int)Math.Round(w * k), (int)Math.Round(h * k));
            Root = new Card();
            Root.Title = title;
            Root.SetBounds(0, 0, w, h);
            Root.MouseDown += delegate (object sn, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left || e.Y > 40 * k) return;
                try { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } catch { }
            };
            WinButton x = new WinButton(WinButton.Close);
            x.SetBounds(w - 16 - 14 - 26, 8, 26, 26);
            x.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Root.Controls.Add(x);
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }   // schatten
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            return base.ProcessDialogKey(keyData);
        }

        public void Finish()
        {
            Root.Scale(new SizeF(k, k));
            Controls.Add(Root);
        }
    }

    // =====================================================================
    //  Anklickbare Aktions-Kachel mit Beschreibung
    // =====================================================================
    class ActionTile : Control
    {
        public string Index, Caption, Desc;
        public bool Warn;
        bool down;
        float hv, hvTarget, appear = 1f, flash;
        readonly Func<bool> hoverJob;

        public ActionTile(string index, string caption, string desc)
        {
            Index = index; Caption = caption; Desc = desc;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            hoverJob = delegate
            {
                if (IsDisposed) return false;
                bool m = Fx.Approach(ref hv, hvTarget, hvTarget > hv ? 90f : 170f);
                Invalidate();
                return m;
            };
        }

        // Raster-Scan beim Seitenwechsel
        public void PlayAppear(int delay)
        {
            Fx.Tween(300, delay, delegate (double t) { appear = (float)t; if (!IsDisposed) Invalidate(); }, null, true);
        }

        // kurzer Lichtblitz als Rückmeldung beim Starten
        void Flash()
        {
            if (!Fx.Enabled) return;
            Fx.Tween(450, 0, delegate (double t) { flash = (float)(1 - t); if (!IsDisposed) Invalidate(); }, null);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hvTarget = 1f; if (Fx.Enabled) Fx.Run(hoverJob); else { hv = 1f; Invalidate(); }
            base.OnMouseEnter(e);
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            hvTarget = 0f; down = false; if (Fx.Enabled) Fx.Run(hoverJob); else { hv = 0f; Invalidate(); }
            base.OnMouseLeave(e);
        }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnClick(EventArgs e) { Flash(); base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            float h = hv;
            Color pb = Parent != null ? Parent.BackColor : Theme.Bg;
            Color mark = Warn ? Theme.Warn : Theme.Accent;
            int c = (int)Math.Round(10 * s);
            g.Clear(pb);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = down ? Theme.AccentDark : Fx.Mix(Theme.Surface, Fx.Mix(Theme.Surface, Theme.AccentHover, 0.85), h);
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0, 0, W, H), c))
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
            if (flash > 0)
                using (GraphicsPath gp = Theme.Bevel(new RectangleF(0, 0, W, H), c))
                using (SolidBrush b = new SolidBrush(Theme.Alpha((int)(110 * flash), mark))) g.FillPath(b, gp);
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0.5f, 0.5f, W - 1, H - 1), c))
            using (Pen p = new Pen(Fx.Mix(Theme.Border, Theme.Scale(mark, 0.85), h))) g.DrawPath(p, gp);
            using (Pen p = new Pen(Fx.Mix(Theme.Faint, mark, Math.Max(h, 0.35f)), Math.Max(1.5f, 2f * s)))
                g.DrawLine(p, W - c - 0.5f, 0.5f, W - 0.5f, c + 0.5f);   // abgeschrägte kante leuchtet beim hover

            // steckplatz mit der nummer
            int sx = (int)(12 * s), sy = (int)(10 * s), sz = (int)(28 * s);
            using (Pen p = new Pen(Fx.Mix(Theme.Border, mark, 0.35 + 0.65 * h))) g.DrawRectangle(p, sx + 0.5f, sy + 0.5f, sz - 1, sz - 1);
            g.SmoothingMode = SmoothingMode.None;

            TextFormatFlags one = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            TextFormatFlags wrap = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;
            int tx = (int)(52 * s), arrowW = (int)(30 * s);
            float capSize = 10.5f;
            using (Font probe = Theme.DB(10.5f))
            {
                int room = W - tx - arrowW;
                int need = TextRenderer.MeasureText(g, Caption, probe, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                if (need > room) capSize = Math.Max(8f, 10.5f * room / (float)need - 0.1f);   // passend verkleinern statt "…"
            }
            using (Font fi = Theme.FB(9.5f))
            using (Font ft = Theme.DB(capSize))
            using (Font fs = Theme.D(9f))
            {
                TextRenderer.DrawText(g, Index, fi, new Rectangle(sx, sy, sz, sz), mark,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                TextRenderer.DrawText(g, Caption, ft, new Rectangle(tx, (int)(9 * s), W - tx - arrowW, (int)(20 * s)),
                    Fx.Mix(Theme.Text, Color.White, h), one);
                TextRenderer.DrawText(g, Desc, fs, new Rectangle(tx, (int)(29 * s), W - tx - arrowW, H - (int)(32 * s)),
                    Fx.Mix(Theme.Muted, Theme.Text, h * 0.7), wrap);
            }

            // pfeil (zwei striche), rückt beim hover nach rechts
            float ax = W - 18 * s + 4 * s * h, ay = H / 2f, ar = 4.5f * s;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Fx.Mix(Theme.Faint, mark, h), Math.Max(1.2f, 1.6f * s)))
                g.DrawLines(p, new PointF[] { new PointF(ax - ar * 0.7f, ay - ar), new PointF(ax + ar * 0.3f, ay), new PointF(ax - ar * 0.7f, ay + ar) });
            g.SmoothingMode = SmoothingMode.None;

            if (appear < 1f)
            {
                int ry = (int)(H * appear);
                using (SolidBrush cover = new SolidBrush(pb)) g.FillRectangle(cover, 0, ry, W, H - ry);
                Card.ScanLine(g, 0, ry, W, s);
            }
        }
    }

    // =====================================================================
    //  Farbauswahl-Feld
    // =====================================================================
    class Swatch : Control
    {
        public Color C;
        public string Caption;
        public bool Active;
        bool hover;

        public Swatch(Color c, string caption, bool active)
        {
            C = c; Caption = caption; Active = active;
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
            int c = (int)Math.Round(7 * s);
            g.Clear(Parent != null ? Parent.BackColor : Theme.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0, 0, W, H), c))
            using (SolidBrush b0 = new SolidBrush(Active ? Theme.Scale(C, 0.16) : (hover ? Theme.Lighten(Theme.Surface2, 0.05) : Theme.Surface2))) g.FillPath(b0, gp);
            using (GraphicsPath gp = Theme.Bevel(new RectangleF(0.5f, 0.5f, W - 1, H - 1), c))
            using (Pen p = new Pen(Active ? C : (hover ? Theme.Scale(C, 0.6) : Theme.Border), Active ? 1.6f * s : 1f)) g.DrawPath(p, gp);

            // farbmuster als leuchtende led
            int sq = (int)(12 * s), sx = (int)(16 * s), sy = (H - sq) / 2;
            using (SolidBrush glow = new SolidBrush(Theme.Alpha(Active ? 90 : 50, C))) g.FillEllipse(glow, sx - sq * 0.5f, sy - sq * 0.5f, sq * 2f, sq * 2f);
            using (SolidBrush b = new SolidBrush(C)) g.FillEllipse(b, sx, sy, sq, sq);
            g.SmoothingMode = SmoothingMode.None;

            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            using (Font f = Theme.DB(10f))
            {
                TextRenderer.DrawText(g, Caption, f, new Rectangle(sx + sq + (int)(16 * s), 0, W, H),
                    Active ? Color.White : Theme.Muted, fl);
                if (Active)
                    TextRenderer.DrawText(g, "\u2713", f, new Rectangle(0, 0, W - (int)(14 * s), H), C, fl | TextFormatFlags.Right);
            }
        }
    }

    // =====================================================================
    //  Segment-Balken für den Live-Monitor
    // =====================================================================
    class MeterBar : Control
    {
        public string Caption = "", Detail = "";
        double target, shown;
        readonly Func<bool> glide;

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
            g.Clear(BackColor);
            int capW = (int)(48 * s), detW = (int)(160 * s);
            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            using (Font fb = Theme.DB(9.5f))
            using (Font f = Theme.F(8.5f))
            {
                TextRenderer.DrawText(g, Caption, fb, new Rectangle(0, 0, capW, Height), Theme.Muted, fl);
                string pct = ((int)Math.Round(shown)).ToString().PadLeft(3) + " %";
                TextRenderer.DrawText(g, pct + "   " + Detail, f, new Rectangle(Width - detW, 0, detW, Height),
                    shown >= 85 ? Theme.AccentHi : Theme.Text, fl);
            }

            int x0 = capW, x1 = Width - detW - (int)(12 * s);
            int segW = Math.Max(3, (int)(5 * s)), gap = Math.Max(1, (int)(2 * s));
            int segs = Math.Max(1, (x1 - x0 + gap) / (segW + gap));
            int filled = (int)Math.Round(segs * Math.Max(0, Math.Min(100, shown)) / 100.0);
            int bh = (int)(Height * 0.6), by = (Height - bh) / 2;
            using (SolidBrush on = new SolidBrush(shown >= 85 ? Theme.AccentHi : Theme.Accent))
            using (SolidBrush tip = new SolidBrush(Theme.Lighten(shown >= 85 ? Theme.AccentHi : Theme.Accent, 0.45)))
            using (SolidBrush off = new SolidBrush(Color.FromArgb(32, 32, 38)))
            {
                for (int i = 0; i < segs; i++)
                    g.FillRectangle(i < filled ? (i == filled - 1 ? tip : on) : off, x0 + i * (segW + gap), by, segW, bh);
            }
        }
    }

    // =====================================================================
    //  Navigationseintrag in der Seitenleiste
    // =====================================================================
    // =====================================================================
    //  Kategorie-Reiter in der oberen Leiste
    // =====================================================================
    class TopTab : Control
    {
        public string Index, Caption;
        public int Kind;                 // piktogramm (Glyph)
        bool active;
        float hv, hvTarget, appear = 1f;
        readonly Func<bool> hoverJob;

        // gemeinsamer, gleitender Markierer für alle Reiter der Leiste
        public static TopTab[] All;
        static int indTo, gen;
        static float indT = 1f, indStartX, indStartW;

        public TopTab(string index, string caption)
        {
            Index = index; Caption = caption;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            hoverJob = delegate
            {
                if (IsDisposed) return false;
                bool m = Fx.Approach(ref hv, hvTarget, 140f);
                Invalidate();
                return m;
            };
        }

        public bool Active { get { return active; } set { active = value; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e)
        {
            hvTarget = 1f; if (Fx.Enabled) Fx.Run(hoverJob); else { hv = 1f; Invalidate(); }
            base.OnMouseEnter(e);
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            hvTarget = 0f; if (Fx.Enabled) Fx.Run(hoverJob); else { hv = 0f; Invalidate(); }
            base.OnMouseLeave(e);
        }

        // Reiter leuchten beim Start nacheinander auf
        public void PlayAppear(int delay)
        {
            Fx.Tween(300, delay, delegate (double t) { appear = (float)t; if (!IsDisposed) Invalidate(); }, null);
        }

        // aktuelle Markierer-Position in Leisten-Koordinaten (aus den echten Reiter-Grenzen)
        static void Indicator(out float x, out float w)
        {
            x = 0; w = 0;
            if (All == null || indTo < 0 || indTo >= All.Length) return;
            TopTab t = All[indTo];
            if (indT >= 1f) { x = t.Left; w = t.Width; return; }
            x = indStartX + (t.Left - indStartX) * indT;
            w = indStartW + (t.Width - indStartW) * indT;
        }

        // Markierer zum Reiter 'index' gleiten lassen
        public static void SlideTo(int index, bool animate)
        {
            if (All == null || index < 0 || index >= All.Length) return;
            float x, w;
            Indicator(out x, out w);
            indStartX = x; indStartW = w; indTo = index;
            int my = ++gen;
            TopTab[] set = All;
            if (!animate || !Fx.Enabled || w <= 0) { indT = 1f; RepaintAll(); return; }
            Fx.Tween(320, 0, delegate (double t)
            {
                if (my != gen || All != set) return;
                indT = (float)t;
                RepaintAll();
            }, null);
        }

        static void RepaintAll()
        {
            if (All == null) return;
            foreach (TopTab t in All) if (!t.IsDisposed) t.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            g.Clear(Fx.Mix(Theme.Side, Color.FromArgb(18, 21, 26), hv));
            using (Pen bl = new Pen(Theme.Border)) g.DrawLine(bl, 0, H - 1, W, H - 1);

            // aktiver reiter als lasche, die nahtlos in die seite übergeht (gleitet beim wechsel)
            float ix, iw;
            Indicator(out ix, out iw);
            float lx = ix - Left;
            if (iw > 0 && lx < W && lx + iw > 0)
            {
                int c = (int)Math.Round(10 * s);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = Theme.Bevel(new RectangleF(lx, 0, iw, H + 2), c))
                using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillPath(b, gp);
                int gh = (int)(16 * s);
                using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle((int)lx, 0, Math.Max(1, (int)iw), gh + 1),
                           Theme.Alpha(55, Theme.Accent), Theme.Alpha(0, Theme.Accent), 90f))
                    g.FillRectangle(lg, lx, 1, Math.Max(0, iw - c), gh);
                using (Pen ap = new Pen(Theme.Accent, Math.Max(1.5f, 2f * s)))
                {
                    g.DrawLine(ap, lx, 1, lx + iw - c, 1);
                    g.DrawLine(ap, lx + iw - c, 1, lx + iw - 1, c);
                }
                g.SmoothingMode = SmoothingMode.None;
            }

            Color fg = active ? Color.White : Fx.Mix(Theme.Muted, Theme.Text, hv);
            float isz = 18 * s, icx = (W - isz) / 2f, icy = 7 * s;
            Glyph.Draw(g, Kind, new RectangleF(icx, icy, isz, isz), active ? Theme.Accent : fg, Math.Max(1.2f, 1.5f * s));
            using (Font kf = Theme.F(7f))   // tastenkürzel: strg + ziffer
                TextRenderer.DrawText(g, Index, kf, new Point((int)(icx + isz + 4 * s), (int)(4 * s)), active ? Theme.Muted : Theme.Faint,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            using (Font fc = Theme.DB(9f))
                TextRenderer.DrawText(g, Caption, fc, new Rectangle((int)(2 * s), (int)(28 * s), W - (int)(4 * s), (int)(16 * s)), fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (appear < 1f)
                using (SolidBrush cover = new SolidBrush(Theme.Alpha((int)(255 * (1 - appear)), Theme.Side)))
                    g.FillRectangle(cover, 0, 0, W, H);
        }
    }

    // =====================================================================
    //  Piktogramm als eigenes Element (Seitenkopf)
    // =====================================================================
    class GlyphBox : Control
    {
        public int Kind;
        public Color Tint;
        public GlyphBox(int kind, Color tint)
        {
            Kind = kind; Tint = tint;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            float s = e.Graphics.DpiX / 96f;
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            float pad = 2 * s;
            Glyph.Draw(e.Graphics, Kind, new RectangleF(pad, pad, Width - 2 * pad, Height - 2 * pad), Tint, Math.Max(1.4f, 2f * s));
        }
    }

    // =====================================================================
    //  Einzeilige Infozeile aus farbigen Teilen (rechtsbündig)
    // =====================================================================
    class InfoStrip : Control
    {
        // Teile mit festem Abstand davor (logische Pixel) – unabhängig davon,
        // ob die Schrift Leerzeichen am Rand mitmisst.
        readonly List<string> texts = new List<string>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> gaps = new List<int>();

        public InfoStrip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public void Add(string text, Color c, int gapBefore) { texts.Add(text); colors.Add(c); gaps.Add(gapBefore); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            g.Clear(BackColor);
            TextFormatFlags fl = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                                 TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            using (Font f = Theme.F(8.5f))
            {
                int n = texts.Count;
                int[] w = new int[n], gp = new int[n];
                int total = 0;
                for (int i = 0; i < n; i++)
                {
                    w[i] = TextRenderer.MeasureText(g, texts[i], f, Size.Empty, fl).Width;
                    gp[i] = (int)Math.Round(gaps[i] * s);
                    total += w[i] + gp[i];
                }
                int x = Width - total;   // rechtsbündig
                for (int i = 0; i < n; i++)
                {
                    x += gp[i];
                    TextRenderer.DrawText(g, texts[i], f, new Rectangle(x, 0, w[i] + 2, Height), colors[i], fl);
                    x += w[i];
                }
            }
        }
    }

    // =====================================================================
    //  Titelleiste: Logo, Live-Signalkurve der CPU-Last, Uhr
    //  (das eine Merkmal des Designs – die Kurve zeigt echte Messwerte)
    // =====================================================================
    class HeaderPanel : Control
    {
        public string Creator = "";
        public string Notice = "";
        public bool CursorOn = true;
        readonly Random rnd = new Random();
        readonly float[] trace = new float[150];   // ringpuffer der signalkurve (0..1)
        int head, glitch, stepNo;
        float level = 0.12f, pulse;
        public double Load = -1;                    // aktuelle cpu-last in % (-1 = unbekannt)

        public HeaderPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Side;
            for (int i = 0; i < trace.Length; i++) trace[i] = 0.1f;
        }

        // neuer messwert der cpu-last (0..100 %)
        public void SetLoad(double pct) { Load = pct; level = (float)Math.Max(0.03, Math.Min(1, pct / 100.0)); }

        // impuls durch die kurve + kurzer logo-glitch: rückmeldung, wenn ein tool startet
        public void Pulse() { pulse = 1f; if (Fx.Enabled) glitch = 3; }

        public void Step()   // alle 80 ms
        {
            stepNo++;
            if (glitch > 0) glitch--;
            if (!Fx.Enabled && stepNo % 3 != 0) return;   // ohne animationen ruhiger
            float noise = (float)(rnd.NextDouble() - 0.5) * 0.09f;
            float wave = (float)Math.Sin(stepNo / 3.4) * 0.035f;
            float v = 0.07f + level * 0.82f + noise + wave;
            if (pulse > 0.02f) { v += pulse * (rnd.Next(2) == 0 ? 0.85f : 0.5f); pulse *= 0.6f; }
            trace[head] = Math.Max(0.02f, Math.Min(1f, v));
            head = (head + 1) % trace.Length;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            Color acc = Theme.Accent;
            g.Clear(Theme.Side);

            // ---- logo ----
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            float tx = 16 * s, ty = 8 * s;
            using (Font lf = Theme.FB(14f))
            using (SolidBrush ab = new SolidBrush(acc))
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                float gw = g.MeasureString(">", lf).Width * 0.72f;
                float w2 = g.MeasureString("TOOL", lf).Width * 0.84f;
                float w3 = g.MeasureString("BOX", lf).Width * 0.84f;
                if (glitch > 0)
                {
                    float jx = rnd.Next(-2, 3) * s, o = (2 + rnd.Next(2)) * s;
                    using (SolidBrush c1 = new SolidBrush(Color.FromArgb(150, 0, 240, 255)))
                    using (SolidBrush c2 = new SolidBrush(Color.FromArgb(150, 255, 0, 110)))
                    {
                        g.DrawString(">TOOLBOX", lf, c1, tx + jx - o, ty);
                        g.DrawString(">TOOLBOX", lf, c2, tx + jx + o, ty);
                    }
                    tx += jx;
                }
                g.DrawString(">", lf, ab, tx, ty);
                g.DrawString("TOOL", lf, white, tx + gw, ty);
                g.DrawString("BOX", lf, ab, tx + gw + w2, ty);
                if (CursorOn) g.DrawString("_", lf, ab, tx + gw + w2 + w3, ty);
                using (Font vf = Theme.F(8f))
                using (SolidBrush fb = new SolidBrush(Theme.Faint))
                    g.DrawString("v" + Telemetry.VERSION, vf, fb, tx + gw + w2 + w3 + g.MeasureString("_", lf).Width * 0.9f, ty + 9 * s);
            }

            // ---- live-signalkurve (oszilloskop) ----
            int x0 = (int)(210 * s), x1 = W - (int)(270 * s), y0 = (int)(7 * s), y1 = H - (int)(8 * s);
            if (x1 - x0 > 40)
            {
                using (Pen gr = new Pen(Color.FromArgb(21, 25, 31)))
                {
                    int step = Math.Max(6, (int)(18 * s));
                    for (int x = x0; x <= x1; x += step) g.DrawLine(gr, x, y0, x, y1);
                    g.DrawLine(gr, x0, (y0 + y1) / 2, x1, (y0 + y1) / 2);
                }
                int n = trace.Length;
                PointF[] pts = new PointF[n];
                for (int i = 0; i < n; i++)
                {
                    float v = trace[(head + i) % n];
                    pts[i] = new PointF(x0 + (x1 - x0) * i / (float)(n - 1), y1 - (y1 - y0) * v);
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen glow = new Pen(Theme.Alpha(55, acc), 4.5f * s)) g.DrawLines(glow, pts);
                using (Pen line = new Pen(acc, Math.Max(1.2f, 1.4f * s))) g.DrawLines(line, pts);
                PointF tip = pts[n - 1];
                using (SolidBrush hb = new SolidBrush(Theme.Alpha(90, Theme.AccentHi))) g.FillEllipse(hb, tip.X - 4 * s, tip.Y - 4 * s, 8 * s, 8 * s);
                using (SolidBrush hb = new SolidBrush(Theme.Lighten(Theme.AccentHi, 0.5f))) g.FillEllipse(hb, tip.X - 2 * s, tip.Y - 2 * s, 4 * s, 4 * s);
                g.SmoothingMode = SmoothingMode.None;
                // fade an den rändern
                int fw = (int)(36 * s);
                using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(x0 - 1, 0, fw + 1, H), Theme.Side, Theme.Alpha(0, Theme.Side), 0f))
                    g.FillRectangle(lb, x0, 0, fw, H);
                TextFormatFlags tl = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                using (Font sf = Theme.F(7.5f))
                {
                    TextRenderer.DrawText(g, "cpu", sf, new Point(x0 - (int)(26 * s), (H - (int)(12 * s)) / 2), Theme.Faint, tl);
                    if (Load >= 0)
                        TextRenderer.DrawText(g, ((int)Math.Round(Load)).ToString() + "%", sf, new Point(x1 + (int)(8 * s), (H - (int)(12 * s)) / 2), Theme.Muted, tl);
                }
            }

            // ---- hinweis + uhr ----
            TextFormatFlags rf = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            int cr = W - (int)(96 * s);
            using (Font cf = Theme.FB(12.5f))
                TextRenderer.DrawText(g, DateTime.Now.ToString("HH:mm:ss"), cf, new Rectangle(0, 0, cr, H), Theme.Text, rf);
            if (!string.IsNullOrEmpty(Notice))
                using (Font nf = Theme.DB(9f))
                    TextRenderer.DrawText(g, Notice, nf, new Rectangle(0, 0, cr - (int)(92 * s), H), Theme.Warn, rf);

            using (Pen bl = new Pen(Color.FromArgb(22, 25, 31))) g.DrawLine(bl, 0, H - 1, W, H - 1);
        }
    }

    // =====================================================================
    //  Statusleiste: Eingabezeile, Live-Werte (online, CPU, RAM), Admin-LED
    // =====================================================================
    class FooterPanel : Control
    {
        public string Creator = "";
        public string Status = "";
        public string User = "toolbox";
        public bool CursorOn = true;
        public int Online = -1;           // nutzer online (-1 = unbekannt)
        public double Cpu = -1, Ram = -1; // live-werte in %
        public int Admin = -1;            // -1 = ausblenden, 0 = nein, 1 = ja

        public FooterPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Side;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = g.DpiX / 96f;
            int W = Width, H = Height;
            g.Clear(Theme.Side);
            using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, 0, 0, W, 0);

            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            using (Font f = Theme.F(9f))
            using (Font fb = Theme.FB(9f))
            using (Font df = Theme.D(9f))
            using (Font db = Theme.DB(8.5f))
            {
                // rechts nach links aufbauen
                int x = W - (int)(14 * s);
                int wn = TextRenderer.MeasureText(g, Creator, fb, Size.Empty, fl).Width;
                x -= wn; TextRenderer.DrawText(g, Creator, fb, new Rectangle(x, 0, wn + 4, H), Theme.Accent, fl);
                string pre = I18n.L("creator");
                int wp = TextRenderer.MeasureText(g, pre, df, Size.Empty, fl).Width;
                x -= wp + (int)(4 * s); TextRenderer.DrawText(g, pre, df, new Rectangle(x, 0, wp + 4, H), Theme.Faint, fl);
                x -= (int)(18 * s);

                if (Admin >= 0) { x = Led(g, x, H, s, "admin", Admin == 1 ? Theme.Ok : Color.FromArgb(235, 70, 70), df); x -= (int)(18 * s); }
                if (Ram >= 0) { x = Meter(g, x, H, s, "RAM", Ram, db, f); x -= (int)(16 * s); }
                if (Cpu >= 0) { x = Meter(g, x, H, s, "CPU", Cpu, db, f); x -= (int)(16 * s); }
                x = Led(g, x, H, s, Online >= 0 ? Online + " online" : "offline", Online >= 0 ? Theme.Ok : Theme.Faint, df);

                // links: eingabezeile mit status
                int lx = (int)(14 * s);
                string prompt = User + "@toolbox:~$ ";
                int pw = TextRenderer.MeasureText(g, prompt, fb, Size.Empty, fl).Width;
                TextRenderer.DrawText(g, prompt, fb, new Rectangle(lx, 0, pw + 4, H), Theme.Accent, fl);
                lx += pw + (int)(6 * s);
                int room = x - lx - (int)(24 * s);
                if (room > 20)
                    TextRenderer.DrawText(g, Status + (CursorOn ? " \u2588" : ""), f, new Rectangle(lx, 0, room, H), Theme.Muted, fl | TextFormatFlags.EndEllipsis);
            }
        }

        // led + text, rechtsbündig an x; liefert die neue linke kante
        static int Led(Graphics g, int x, int H, float s, string text, Color c, Font f)
        {
            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            int tw = TextRenderer.MeasureText(g, text, f, Size.Empty, fl).Width;
            x -= tw; TextRenderer.DrawText(g, text, f, new Rectangle(x, 0, tw + 4, H), Theme.Muted, fl);
            int d = (int)Math.Round(6 * s); x -= d + (int)(7 * s);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush gl = new SolidBrush(Theme.Alpha(60, c))) g.FillEllipse(gl, x - d * 0.6f, (H - d) / 2f - d * 0.6f, d * 2.2f, d * 2.2f);
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x, (H - d) / 2f, d, d);
            g.SmoothingMode = SmoothingMode.None;
            return x;
        }

        // kleiner messbalken mit beschriftung und prozentwert
        static int Meter(Graphics g, int x, int H, float s, string cap, double v, Font capF, Font valF)
        {
            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            string val = ((int)Math.Round(v)).ToString().PadLeft(2) + "%";
            int vw = TextRenderer.MeasureText(g, "100%", valF, Size.Empty, fl).Width;
            x -= vw; TextRenderer.DrawText(g, val, valF, new Rectangle(x, 0, vw + 2, H), v >= 85 ? Theme.AccentHi : Theme.Muted, fl | TextFormatFlags.Right);
            int bw = (int)(44 * s), bh = Math.Max(3, (int)(5 * s));
            x -= bw + (int)(6 * s);
            int by = (H - bh) / 2;
            using (SolidBrush bg = new SolidBrush(Theme.Surface2)) g.FillRectangle(bg, x, by, bw, bh);
            using (SolidBrush fg = new SolidBrush(v >= 85 ? Theme.AccentHi : Theme.Accent)) g.FillRectangle(fg, x, by, (int)(bw * Math.Max(0, Math.Min(100, v)) / 100.0), bh);
            int cw = TextRenderer.MeasureText(g, cap, capF, Size.Empty, fl).Width;
            x -= cw + (int)(6 * s); TextRenderer.DrawText(g, cap, capF, new Rectangle(x, 0, cw + 4, H), Theme.Faint, fl);
            return x;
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
        public const string VERSION = "6.2";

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
    //  Admin-Bereich (v4.6) – versteckt, nur mit Dashboard-Passwort
    //  Das Passwort steht NICHT im Code: Es wird beim Freischalten auf dem
    //  Supabase-Server geprüft und danach mit Windows-DPAPI verschlüsselt
    //  gespeichert (nur für dieses Windows-Konto + ToolBox-Konto lesbar).
    // =====================================================================
    static class AdminApi
    {
        static string KeyFile { get { return Path.Combine(Store.Dir, "admin.key"); } }
        static string DashFile { get { return Path.Combine(Store.Dir, "admin.dash"); } }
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

        public static string DashboardPath
        {
            get { try { return File.Exists(DashFile) ? File.ReadAllText(DashFile, Encoding.UTF8).Trim() : ""; } catch { return ""; } }
            set { try { Directory.CreateDirectory(Store.Dir); File.WriteAllText(DashFile, value ?? "", Encoding.UTF8); } catch { } }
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
                                    if (assets != null) foreach (object a in assets) total += MiniJson.Num(MiniJson.Get(a, "download_count"));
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
                            if (assets != null) foreach (object a in assets) total += MiniJson.Num(MiniJson.Get(a, "download_count"));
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
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

        // dunkle scrollleisten (windows 10 ab 1809 / windows 11), sonst ohne wirkung
        static void DarkScroll(Control c)
        {
            c.HandleCreated += delegate { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } };
        }
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMSTAT m);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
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
        const int K_ACC = 0, K_OK = 1, K_MUTED = 2;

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
        HeaderPanel header;
        FooterPanel footer;
        TopTab[] navs;

        // Layout (logische Pixel bei 96 DPI, wird danach mit k skaliert)
        const int UIW = 900, UIH = 740;          // fenstergröße
        const int TITLEH = 40, TABH = 48;        // titelleiste, kanal-leiste
        const int STATH = 28;                    // statusleiste unten
        const int PAGEW = 770, PAGEH = 472;      // seitenfläche (inhalt 24..746)
        const int PAGEX = (UIW - PAGEW) / 2;     // seiten mittig
        const int PAGEY = TITLEH + TABH;
        Panel[] pages;
        int currentPage;
        RichTextBox term;
        ToolTip tip;
        Timer anim = new Timer();
        int animTick;
        Random rnd = new Random();
        List<KeyValuePair<string, int>> logLines = new List<KeyValuePair<string, int>>();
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
        Label kbBadge, kbCountdown;

        // Maus-Sperre (zum Reinigen) – Tastatur bleibt aktiv, Entsperren per Strg+Umschalt+M
        IntPtr msHook = IntPtr.Zero;
        LowLevelKeyboardProc msProc;
        bool msLocked, msHotReg;
        Timer msTimer = new Timer();
        int msRemain;
        NumericUpDown msSeconds;
        HackButton msButton;
        Label msBadge, msCountdown;
        Label mvBadge, mvStats1, mvStats2;
        int mvCount;
        string mvLast = "--";

        // Auto-Clicker (OP-Auto-Clicker-Stil)
        Timer clickTimer = new Timer();
        NumericUpDown ckH, ckM, ckS, ckMs;          // intervall: std / min / sek / ms
        NumericUpDown ckRepCount, ckPosX, ckPosY;   // wiederholungen, fester punkt
        ComboBox ckButtonSel, ckType;
        RadioButton ckRepUntil, ckRepN, ckPosCur, ckPosFix;
        HackButton ckButton, ckPickBtn;
        Label ckBadge, ckStats1, ckStats2;
        int ckCount, ckRunCount;

        // Live-Monitor
        MeterBar mCpu, mRam, mDisk;
        Label lUptime;
        long lastIdle, lastKernel, lastUser;

        public MainForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f;
            AutoScaleMode = AutoScaleMode.None;
            Text = "TOOLBOX  //  " + CREATOR;
            ClientSize = new Size(S(UIW), S(UIH));
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;      // eigene titelleiste
            MaximizeBox = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.F(10f);
            DoubleBuffered = true;

            tip = new ToolTip();
            tip.OwnerDraw = true;
            tip.InitialDelay = 350;
            tip.AutoPopDelay = 15000;
            tip.Popup += TipPopup;
            tip.Draw += TipDraw;

            accounts = Store.Load();
            int lang, theme;
            Store.LoadPrefs(out lastEmail, out lang, out theme);
            I18n.Lang = lang == 1 ? 1 : 0;
            Theme.Apply(theme);
            Fx.Enabled = Store.FxEnabled != 0;
            ApplyIcon();

            moverTimer.Tick += MoverTick;
            clickTimer.Tick += ClickTick;
            kbTimer.Tick += KbTick;
            msTimer.Tick += MsTick;
            lockWatch.Interval = 200;
            lockWatch.Tick += LockWatchTick;
            anim.Interval = 80;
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
            ApplyWindowColors();
            hotF8 = RegisterHotKey(Handle, HK_MOVER, 0, VK_F8);
            hotF7 = RegisterHotKey(Handle, HK_CLICKER, 0, VK_F7);
        }

        void ApplyWindowColors()
        {
            if (!IsHandleCreated) return;
            try
            {
                int on = 1;    DwmSetWindowAttribute(Handle, 20, ref on, 4);
                int black = 0; DwmSetWindowAttribute(Handle, 35, ref black, 4);
                Color a = Theme.Accent;
                int border = a.R | (a.G << 8) | (a.B << 16);
                DwmSetWindowAttribute(Handle, 34, ref border, 4);
            }
            catch { }
        }

        void ApplyIcon()
        {
            try
            {
                using (Bitmap bmp = new Bitmap(64, 64))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        g.Clear(Color.FromArgb(14, 14, 14));
                        using (Pen p = new Pen(Theme.Accent, 5)) g.DrawRectangle(p, 3, 3, 57, 57);
                        using (Font f = new Font("Segoe UI", 40, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (SolidBrush b = new SolidBrush(Theme.Accent))
                        {
                            StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                            g.DrawString("T", f, b, new RectangleF(0, 2, 64, 64), sf);
                        }
                    }
                    IntPtr h = bmp.GetHicon();
                    Icon = (Icon)Icon.FromHandle(h).Clone();
                    DestroyIcon(h);
                }
            }
            catch { }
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
        Label[] adSessDot = new Label[9], adSessTxt = new Label[9];
        Label[] adToolName = new Label[8], adToolCnt = new Label[8];
        Panel[] adToolBar = new Panel[8];
        const int AD_BAR_W = 206;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Shift | Keys.A) && user != null)
            {
                if (AdminVisible) { if (pages != null && pages.Length > ADMIN_PAGE) ShowPage(ADMIN_PAGE); }
                else UnlockAdmin();
                return true;
            }
            // strg + 1 … 9 / 0 wechselt die kategorie (die ziffern stehen an den reitern)
            if (user != null && navs != null && (keyData & Keys.Modifiers) == Keys.Control)
            {
                Keys kc = keyData & Keys.KeyCode;
                int n = -1;
                if (kc >= Keys.D1 && kc <= Keys.D9) n = kc - Keys.D1;
                else if (kc == Keys.D0) n = 9;
                if (n >= 0 && n < navs.Length) { ShowPage(n); return true; }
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

        void OpenDashboard()
        {
            string path = AdminApi.DashboardPath;
            if (path == "" || !File.Exists(path))
            {
                using (OpenFileDialog od = new OpenFileDialog())
                {
                    od.Title = L("ad_dash_pick");
                    od.Filter = "dashboard.html|*.html;*.htm";
                    od.FileName = "dashboard.html";
                    if (od.ShowDialog(this) != DialogResult.OK) return;
                    path = od.FileName;
                    AdminApi.DashboardPath = path;
                }
            }
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".html" && ext != ".htm") { AdminApi.DashboardPath = ""; return; }   // nur HTML-Dateien öffnen
            try { OpenUnelevated(path); Log(L("log_ad_dash"), K_MUTED); } catch { }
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
                        AdminApi.Lock(); Log(L("log_ad_wrong"), K_ACC); currentPage = 0; BuildUi(); return;
                    }
                    if (AdminApi.LastError == "notallowed" && !AdminApi.Unlocked)
                    {
                        Log(L("log_ad_revoked"), K_ACC);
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
                if (r == 1) { AdminApi.Lock(); Log(L("log_ad_wrong"), K_ACC); currentPage = 0; BuildUi(); }
                else Log(L("ad_e_net"), K_ACC);
                return;
            }
            DarkDialog d = new DarkDialog(L("acc_title"), 520, 470, k);
            LblBox(d.Root, L("acc_intro"), 16, 50, 488, 34, Theme.D(9.5f), Theme.Muted);
            Panel list = new Panel();
            list.SetBounds(16, 92, 488, 326);
            list.BackColor = Theme.Bg;
            list.AutoScroll = true;
            DarkScroll(list);
            d.Root.Controls.Add(list);
            List<object> rows = AdminApi.Access ?? new List<object>();
            if (rows.Count == 0) LblBox(list, L("acc_none"), 12, 12, 440, 20, Theme.D(9.5f), Theme.Muted);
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

                Panel row = new Panel();
                row.SetBounds(0, yy, 466, 34);
                row.BackColor = Theme.Surface;
                list.Controls.Add(row);
                Lbl(row, online ? "\u25CF" : "\u25CB", 10, 9, Theme.FB(9f), online ? Theme.Ok : Theme.Faint);
                Lbl(row, (inm == "" ? shortId : inm) + "   v" + ver, 30, 9, Theme.FB(9f), Theme.Text);
                Lbl(row, online ? L("acc_online") : L("acc_offline"), 240, 9, Theme.F(8.5f), online ? Theme.Ok : Theme.Muted);

                HackButton tg = new HackButton(allow[0] ? L("on") : L("off"), allow[0]);
                tg.Font = Theme.FB(9f);
                tg.SetBounds(466 - 84, 3, 76, 28);
                string theId = id;
                HackButton btn = tg;
                tg.Click += delegate
                {
                    btn.Enabled = false; Cursor = Cursors.WaitCursor;
                    int rr = AdminApi.SetAllowedSync(theId, !allow[0]);
                    Cursor = Cursors.Default; btn.Enabled = true;
                    if (rr == 0)
                    {
                        allow[0] = !allow[0];
                        btn.Text = allow[0] ? L("on") : L("off");
                        if (allow[0]) btn.SetPrimary(); else btn.SetSecondary();
                        Log(LF(allow[0] ? "log_ad_grant" : "log_ad_revoke", theId.Substring(0, 8)), K_OK);
                    }
                    else if (rr == 1) { AdminApi.Lock(); Log(L("log_ad_wrong"), K_ACC); Form f = btn.FindForm(); if (f != null) f.DialogResult = DialogResult.Cancel; currentPage = 0; BuildUi(); }
                    else Log(L("ad_e_net"), K_ACC);
                };
                row.Controls.Add(tg);
                yy += 38;
            }
            HackButton close = new HackButton(L("close"), true);
            close.SetBounds(16, 428, 488, 34);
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
            Panel p = NewPage(L("pg_ad_h"), L("pg_ad_hint"), 9);

            bool op = AdminApi.Key != "";   // Betreiber (mit Dashboard-Passwort)
            HackButton rf = new HackButton(L("ad_refresh"), true);
            rf.Font = Theme.FB(8.5f);
            rf.SetBounds(746 - 120, 18, 120, 30);
            rf.Click += delegate { RefreshAdmin(); };
            p.Controls.Add(rf);
            if (op)
            {
                HackButton lockB = new HackButton(L("ad_lock"), false);
                lockB.Font = Theme.FB(8.5f);
                lockB.SetBounds(746 - 120 - 8 - 96, 18, 96, 30);
                lockB.Click += delegate { LockAdmin(); };
                p.Controls.Add(lockB);
                HackButton dash = new HackButton(L("ad_dash"), false);
                dash.Font = Theme.FB(8.5f);
                dash.SetBounds(746 - 120 - 8 - 96 - 8 - 112, 18, 112, 30);
                dash.Click += delegate { OpenDashboard(); };
                p.Controls.Add(dash);
                tip.SetToolTip(dash, L("ad_dash_tip"));
                HackButton mg = new HackButton(L("ad_manage"), false);
                mg.Font = Theme.FB(8.5f);
                mg.SetBounds(746 - 120 - 8 - 96 - 8 - 112 - 8 - 150, 18, 150, 30);
                mg.Click += delegate { ManageAccess(); };
                p.Controls.Add(mg);
                tip.SetToolTip(mg, L("ad_manage_tip"));
            }
            adStatus = LblBox(p, "", 400, 56, 346, 18, Theme.F(8.5f), Theme.Muted);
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
                adBig[i] = Lbl(c, "–", 14, 44, Theme.FB(18f), i == 0 ? Theme.Ok : Theme.Text);
                adSub[i] = LblBox(c, "", 16, 74, kw - 24, 16, Theme.F(8f), Theme.Muted);
                adSub[i].AutoEllipsis = true;
            }

            // Sitzungen
            Card ss = new Card();
            ss.Title = L("ad_sess");
            ss.SetBounds(24, 192, 466, 274);
            p.Controls.Add(ss);
            Lbl(ss, L("ad_sess_head"), 30, 46, Theme.FB(8f), Theme.Faint);
            for (int i = 0; i < 9; i++)
            {
                adSessDot[i] = Lbl(ss, "", 14, 66 + i * 22, Theme.F(9f), Theme.Faint);
                adSessTxt[i] = LblBox(ss, "", 30, 66 + i * 22, 466 - 44, 20, Theme.F(8.5f), Theme.Text);
                adSessTxt[i].AutoEllipsis = true;
            }

            // Tool-Ranking
            Card tr = new Card();
            tr.Title = L("ad_tools");
            tr.SetBounds(24 + 466 + 10, 192, 246, 274);
            p.Controls.Add(tr);
            for (int i = 0; i < 8; i++)
            {
                int y = 50 + i * 27;
                adToolName[i] = LblBox(tr, "", 16, y, 170, 16, Theme.F(8.5f), Theme.Text);
                adToolName[i].AutoEllipsis = true;
                adToolCnt[i] = LblBox(tr, "", 186, y, 44, 16, Theme.FB(8.5f), Theme.Muted);
                adToolCnt[i].TextAlign = ContentAlignment.TopRight;
                Panel bg = new Panel(); bg.SetBounds(16, y + 18, AD_BAR_W + 8, 4); bg.BackColor = Theme.Surface2; tr.Controls.Add(bg);
                adToolBar[i] = new Panel(); adToolBar[i].SetBounds(0, 0, 0, 4); adToolBar[i].BackColor = Theme.Accent; bg.Controls.Add(adToolBar[i]);
            }

            RenderAdmin();
            if (AdminApi.LastUpdate < DateTime.Now.AddSeconds(-30)) RefreshAdmin();
            return p;
        }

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
            else if (AdminApi.LastUpdate > DateTime.MinValue) adStatus.Text = "● live  ::  update " + AdminApi.LastUpdate.ToString("HH:mm:ss");
            else adStatus.Text = L("ad_loading");
            adStatus.ForeColor = AdminApi.LastError != "" ? Theme.AccentHi : Theme.Ok;
            if (st == null) return;

            Func<string, long> N = delegate (string k) { return MiniJson.Num(MiniJson.Get(st, k)); };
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
                if (s == null)
                {
                    adSessDot[i].Text = "";
                    adSessTxt[i].Text = i == 0 ? (se == null ? L("ad_no_sess_fn") : L("ad_no_sess")) : "";
                    adSessTxt[i].ForeColor = Theme.Muted;
                    continue;
                }
                string status = MiniJson.Str(MiniJson.Get(s, "status"));
                DateTime start = Ts(MiniJson.Get(s, "started_at"));
                DateTime end = Ts(MiniJson.Get(s, "ended_at"));
                if (end == DateTime.MinValue) end = Ts(MiniJson.Get(s, "last_seen"));
                TimeSpan dur = end - start;
                string durTxt = dur.TotalMinutes < 1 ? "<1m" : (dur.TotalHours < 1 ? (int)dur.TotalMinutes + "m" : (int)dur.TotalHours + "h" + dur.Minutes.ToString("00"));
                string day = start.Date == DateTime.Today ? L("ad_today") : (start.Date == DateTime.Today.AddDays(-1) ? L("ad_yesterday") : start.ToString("dd.MM."));
                List<object> tools = MiniJson.Get(s, "tools") as List<object>;
                string tl = "";
                if (tools != null) foreach (object t in tools) tl += (tl == "" ? "" : ", ") + ToolTitle(MiniJson.Str(MiniJson.Get(t, "name")));
                adSessDot[i].Text = status == "online" ? "●" : (status == "lost" ? "○" : "●");
                adSessDot[i].ForeColor = status == "online" ? Theme.Ok : (status == "lost" ? Theme.Warn : Theme.Faint);
                string snm = MiniJson.Str(MiniJson.Get(s, "name"));
                string who = snm == "" ? MiniJson.Str(MiniJson.Get(s, "install")) : (snm.Length > 12 ? snm.Substring(0, 12) : snm);
                adSessTxt[i].Text = who.PadRight(13) + (day + " " + start.ToString("HH:mm")).PadRight(14) +
                    durTxt.PadLeft(5) + "  v" + MiniJson.Str(MiniJson.Get(s, "version")).PadRight(5) + (tl == "" ? "–" : tl);
                adSessTxt[i].ForeColor = status == "online" ? Theme.Text : Theme.Muted;
            }

            // Tool-Ranking (30 Tage)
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
                adToolBar[i].BackColor = i == 0 ? Theme.AccentHi : Theme.Accent;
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
                        if (header != null) { header.Notice = LF("up_notice", Updater.Latest); header.Invalidate(); }
                    }
                    else if (manual && Updater.State == 2) Log(LF("log_up_ok", Telemetry.VERSION), K_OK);
                    else if (manual && Updater.State == 4) Log(L("log_up_err"), K_MUTED);
                    RefreshUpdateCard();
                });
            });
            if (manual) RefreshUpdateCard();
        }

        void RefreshUpdateCard()
        {
            if (upStatus == null || upStatus.IsDisposed) return;
            int st = Updater.State;
            upStatus.Text = "v" + Telemetry.VERSION + "  ::  " + (st == 1 ? L("up_checking") : st == 2 ? L("up_ok") : st == 3 ? LF("up_new", Updater.Latest)
                          : st == 4 ? L("up_err") : st == 5 ? LF("up_dl", 0) : L("up_idle"));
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
                    BeginInvoke((MethodInvoker)delegate { if (upStatus != null && !upStatus.IsDisposed) upStatus.Text = "v" + Telemetry.VERSION + "  ::  " + LF("up_dl", pct); });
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
                            Log(LF("log_up_fail", "install"), K_ACC);
                            RefreshUpdateCard();
                        }
                    });
                },
                delegate (string err)
                {
                    BeginInvoke((MethodInvoker)delegate { Log(LF("log_up_fail", err.ToLowerInvariant()), K_ACC); RefreshUpdateCard(); });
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

        void AnimTick(object sender, EventArgs e)
        {
            animTick++;
            if (header != null) header.Step();
            if (animTick % 6 == 0 && header != null)
            {
                header.CursorOn = !header.CursorOn;
                footer.CursorOn = header.CursorOn;
                footer.Invalidate();
            }
            if (animTick % 12 == 0) UpdateMonitor();
            if (Fx.Enabled && liveBadges.Count > 0)
            {
                double ph = 0.5 + 0.5 * Math.Sin(Fx.Now / 900.0 * 2 * Math.PI);
                Color bc = Fx.Mix(Theme.AccentDim, Theme.AccentHi, ph);
                for (int i = liveBadges.Count - 1; i >= 0; i--)
                {
                    if (liveBadges[i].IsDisposed) liveBadges.RemoveAt(i);
                    else liveBadges[i].ForeColor = bc;
                }
            }
            if (animTick % 750 == 0) SendHeartbeat();   // 750 x 80 ms = 60 s
            if (animTick % 375 == 0 && AdminVisible && currentPage == ADMIN_PAGE) RefreshAdmin();   // 30 s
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

        // ---------------- Tooltip im Hacker-Stil ----------------
        void TipPopup(object sender, PopupEventArgs e)
        {
            using (Font f = Theme.F(9f))
            {
                Size sz = TextRenderer.MeasureText(tip.GetToolTip(e.AssociatedControl), f);
                e.ToolTipSize = new Size(sz.Width + S(24), sz.Height + S(16));
            }
        }

        void TipDraw(object sender, DrawToolTipEventArgs e)
        {
            e.Graphics.Clear(Theme.Surface2);
            using (Pen p = new Pen(Theme.Accent)) e.Graphics.DrawRectangle(p, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
            using (Font f = Theme.F(9f))
                TextRenderer.DrawText(e.Graphics, e.ToolTipText, f,
                    new Rectangle(S(12), S(8), e.Bounds.Width - S(16), e.Bounds.Height - S(12)), Theme.Text, TextFormatFlags.NoPadding);
        }

        // =================================================================
        //  Oberfläche (komplett neu aufbauen bei Sprache/Design/Login)
        // =================================================================
        void BuildUi()
        {
            Panel r = new Panel();
            r.SetBounds(0, 0, UIW, UIH);
            r.BackColor = Theme.Bg;
            tip.RemoveAll();
            mCpu = null;

            header = new HeaderPanel();
            header.Creator = CREATOR;
            header.Notice = Updater.State == 3 || Updater.State == 5 ? LF("up_notice", Updater.Latest) : "";
            header.SetBounds(0, 0, UIW, TITLEH);
            if (cpuNow >= 0) header.SetLoad(cpuNow);
            header.MouseDown += delegate (object sn, MouseEventArgs me) { if (me.Button == MouseButtons.Left) DragWindow(); };
            WinButton bmin = new WinButton(WinButton.Min);
            bmin.SetBounds(UIW - 88, 0, 44, TITLEH - 1);
            bmin.Click += delegate { WindowState = FormWindowState.Minimized; };
            WinButton bclose = new WinButton(WinButton.Close);
            bclose.SetBounds(UIW - 44, 0, 44, TITLEH - 1);
            bclose.Click += delegate { Close(); };
            header.Controls.Add(bmin); header.Controls.Add(bclose);
            r.Controls.Add(header);

            footer = new FooterPanel();
            footer.Creator = CREATOR;
            footer.SetBounds(0, UIH - STATH, UIW, STATH);
            footer.Cpu = cpuNow; footer.Ram = ramNow; footer.Online = Telemetry.Online;
            r.Controls.Add(footer);

            if (user == null) { footer.Admin = -1; BuildLogin(r); }
            else { footer.Admin = IsAdmin() ? 1 : 0; BuildMain(r); }

            // feiner fensterrahmen (das fenster hat keinen windows-rahmen mehr)
            Panel[] edge = { new Panel(), new Panel(), new Panel(), new Panel() };
            edge[0].SetBounds(0, 0, UIW, 1); edge[1].SetBounds(0, UIH - 1, UIW, 1);
            edge[2].SetBounds(0, 0, 1, UIH); edge[3].SetBounds(UIW - 1, 0, 1, UIH);
            foreach (Panel ep in edge) { ep.BackColor = Theme.Border; r.Controls.Add(ep); ep.BringToFront(); }

            r.Scale(new SizeF(k, k));

            SuspendLayout();
            Panel old = root;
            root = r;
            Controls.Add(r);
            if (old != null) { Controls.Remove(old); old.Dispose(); }
            ResumeLayout();
            if (user != null) UpdateMonitor();
        }

        // ---------------- Hilfen ----------------
        Label Lbl(Control parent, string text, int x, int y, Font f, Color c)
        {
            Label l = new Label();
            l.UseMnemonic = false;   // "&" als zeichen anzeigen (z. b. "maus & tastatur")
            l.Text = text; l.AutoSize = true; l.Font = f; l.ForeColor = c;
            l.BackColor = parent.BackColor;
            l.Location = new Point(x, y);
            parent.Controls.Add(l);
            return l;
        }

        Label LblBox(Control parent, string text, int x, int y, int w, int h, Font f, Color c)
        {
            Label l = new Label();
            l.UseMnemonic = false;
            l.Text = text; l.AutoSize = false; l.Font = f; l.ForeColor = c;
            l.BackColor = parent.BackColor;
            l.SetBounds(x, y, w, h);
            parent.Controls.Add(l);
            return l;
        }

        NumericUpDown Num(Control parent, int x, int y, int w, int min, int max, int val)
        {
            NumericUpDown n = new NumericUpDown();
            n.SetBounds(x, y, w, 26);
            n.Minimum = min; n.Maximum = max; n.Value = Math.Max(min, Math.Min(max, val));
            n.BackColor = Theme.Surface2; n.ForeColor = Theme.Text;
            n.BorderStyle = BorderStyle.FixedSingle;
            n.Font = Theme.F(10.5f);
            parent.Controls.Add(n);
            return n;
        }

        ComboBox Combo(Control parent, int x, int y, int w, int sel, params string[] items)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Flat;
            c.BackColor = Theme.Surface2; c.ForeColor = Theme.Text;
            c.Font = Theme.F(10f);
            c.SetBounds(x, y, w, 26);
            c.Items.AddRange(items);
            c.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, sel));
            parent.Controls.Add(c);
            return c;
        }

        RadioButton Radio(Control parent, string text, int x, int y, int w, bool on)
        {
            RadioButton r = new RadioButton();
            r.Text = text; r.SetBounds(x, y, w, 24);
            r.Font = Theme.D(10f);
            r.ForeColor = Theme.Text; r.BackColor = parent.BackColor;
            r.FlatStyle = FlatStyle.Flat;
            r.FlatAppearance.BorderColor = Theme.Border;
            r.Checked = on;
            parent.Controls.Add(r);
            return r;
        }

        TextBox Input(Control parent, int x, int y, int w, bool password)
        {
            TextBox t = new TextBox();
            t.SetBounds(x, y, w, 28);
            t.BackColor = Theme.Surface2;
            t.ForeColor = Theme.Text;
            t.BorderStyle = BorderStyle.FixedSingle;
            t.Font = Theme.F(11f);
            if (password) t.UseSystemPasswordChar = true;
            parent.Controls.Add(t);
            return t;
        }

        Label FieldLabel(Control parent, string text, int x, int y)
        {
            return Lbl(parent, text, x, y, Theme.DB(9f), Theme.Muted);
        }

        Label Badge(Control parent, int cardWidth)
        {
            LedChip b = new LedChip();
            b.SetBounds(cardWidth - 16 - 16 - 130, 12, 130, 22);
            b.BackColor = parent.BackColor;
            b.ForeColor = Theme.Faint;
            parent.Controls.Add(b);
            return b;
        }

        readonly List<Label> liveBadges = new List<Label>();   // aktive badges pulsieren

        void SetBadge(Label b, bool on)
        {
            b.Text = on ? "\u25CF " + L("active") : "\u25CB " + L("inactive");
            b.ForeColor = on ? Theme.Accent : Theme.Faint;
            if (on) { if (!liveBadges.Contains(b)) liveBadges.Add(b); }
            else liveBadges.Remove(b);
        }

        Panel NewPage(string heading, string hint, int icon)
        {
            Panel p = new Panel();
            p.SetBounds(PAGEX, PAGEY, PAGEW, PAGEH);
            p.BackColor = Theme.Bg;
            p.AutoScroll = true;
            DarkScroll(p);
            GlyphBox gb = new GlyphBox(icon, Theme.Accent);
            gb.SetBounds(24, 18, 30, 30);
            p.Controls.Add(gb);
            Lbl(p, heading, 64, 12, Theme.DL(20f), Theme.Text);
            Lbl(p, hint, 66, 50, Theme.D(10f), Theme.Muted);
            Panel rule = new Panel();
            rule.SetBounds(24, 76, PAGEW - 48, 1);
            rule.BackColor = Theme.Border;
            p.Controls.Add(rule);
            return p;
        }

        // fenster an der titelleiste verschieben (randloses fenster)
        void DragWindow()
        {
            try { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } catch { }
        }

        // taskleisten-minimieren + schatten für das randlose fenster
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x00020000;        // WS_MINIMIZEBOX
                cp.ClassStyle |= 0x00020000;   // CS_DROPSHADOW
                return cp;
            }
        }


        int AddTiles(Panel p, Tool[] tools, int cols, int y0, int h)
        {
            int gap = 10, totalW = 722;
            int w = (totalW - (cols - 1) * gap) / cols;

            // Kachelhöhe automatisch an die längste Beschreibung anpassen,
            // damit kein Satz mitten im Text abgeschnitten wird.
            int textW = w - 52 - 30;   // Breite des Beschreibungs-Bereichs (tx + Pfeil)
            TextFormatFlags mf = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            using (Font fs = Theme.D(9f))
            {
                foreach (Tool tool in tools)
                {
                    // MeasureText arbeitet in Geräte-Pixeln -> Breite mit k hoch-, Höhe mit k zurückrechnen
                    Size sz = TextRenderer.MeasureText(tool.Desc, fs, new Size((int)(textW * k), 100000), mf);
                    int need = (int)Math.Ceiling(sz.Height / k) + 40;   // 29 oben (Index/Titel) + Text + Rand/Puffer
                    if (need > h) h = need;
                }
            }

            int rows = (tools.Length + cols - 1) / cols;
            for (int i = 0; i < tools.Length; i++)
            {
                Tool tool = tools[i];
                ActionTile t = new ActionTile((i + 1).ToString("00"), tool.Title, tool.Desc);
                t.Warn = tool.Warn;
                t.SetBounds(24 + (i % cols) * (w + gap), y0 + (i / cols) * (h + gap), w, h);
                t.Click += delegate { Telemetry.Track(tool.Key); tool.Run(); };
                tip.SetToolTip(t, tool.Cmd + "\n" + L("tip_click"));
                p.Controls.Add(t);
            }
            return y0 + rows * (h + gap);
        }

        void Log(string msg, int kind)
        {
            logLines.Add(new KeyValuePair<string, int>(DateTime.Now.ToString("HH:mm:ss") + "  " + msg, kind));
            if (logLines.Count > 200) logLines.RemoveAt(0);
            AppendLog(logLines[logLines.Count - 1]);
            if (footer != null) { footer.Status = msg.ToLowerInvariant(); footer.Invalidate(); }
        }

        Color KindColor(int kind)
        {
            return kind == K_OK ? Theme.Ok : (kind == K_MUTED ? Theme.Muted : Theme.Accent);
        }

        void AppendLog(KeyValuePair<string, int> line) { AppendLog(line, true); }

        // ---------------- Terminal: neue Zeilen werden "getippt" ----------------
        readonly Queue<KeyValuePair<string, int>> typeQ = new Queue<KeyValuePair<string, int>>();
        string typeMsg;
        int typePos;
        Color typeColor;
        Func<bool> typeJob;

        void AppendLog(KeyValuePair<string, int> line, bool animate)
        {
            if (term == null || term.IsDisposed) return;
            if (!animate || !Fx.Enabled)
            {
                FlushTyping();
                WriteLogStart(line);
                WriteLogText(line.Key.Substring(10), KindColor(line.Value));
                ScrollLog();
                return;
            }
            typeQ.Enqueue(line);
            if (typeJob == null) typeJob = TypeStep;
            Fx.Run(typeJob);
        }

        void WriteLogStart(KeyValuePair<string, int> line)
        {
            term.SelectionStart = term.TextLength;
            term.SelectionLength = 0;
            term.SelectionColor = Theme.Faint;
            term.AppendText((term.TextLength > 0 ? "\n" : "") + line.Key.Substring(0, 10));
        }

        void WriteLogText(string txt, Color c)
        {
            term.SelectionStart = term.TextLength;
            term.SelectionLength = 0;
            term.SelectionColor = c;
            term.AppendText(txt);
        }

        void ScrollLog()
        {
            term.SelectionStart = term.TextLength;
            term.ScrollToCaret();
        }

        // angefangene und wartende zeilen sofort komplett ausgeben
        void FlushTyping()
        {
            if (term == null || term.IsDisposed) { typeQ.Clear(); typeMsg = null; return; }
            if (typeMsg != null) { WriteLogText(typeMsg.Substring(typePos), typeColor); typeMsg = null; }
            while (typeQ.Count > 0)
            {
                KeyValuePair<string, int> l = typeQ.Dequeue();
                WriteLogStart(l);
                WriteLogText(l.Key.Substring(10), KindColor(l.Value));
            }
            ScrollLog();
        }

        bool TypeStep()
        {
            if (term == null || term.IsDisposed) { typeQ.Clear(); typeMsg = null; return false; }
            if (typeMsg == null)
            {
                if (typeQ.Count == 0) return false;
                KeyValuePair<string, int> l = typeQ.Dequeue();
                WriteLogStart(l);
                typeMsg = l.Key.Substring(10); typePos = 0; typeColor = KindColor(l.Value);
            }
            // bei vielen wartenden zeilen schneller tippen, damit nichts hinterherhinkt
            int n = typeQ.Count > 10 ? typeMsg.Length : (typeQ.Count > 3 ? 6 : 3);
            n = Math.Min(n, typeMsg.Length - typePos);
            WriteLogText(typeMsg.Substring(typePos, n), typeColor);
            typePos += n;
            ScrollLog();
            if (typePos >= typeMsg.Length) typeMsg = null;
            return typeMsg != null || typeQ.Count > 0;
        }

        // =================================================================
        //  Login / Registrierung / Passwort vergessen
        // =================================================================
        int authMode;          // 0 = Anmelden, 1 = Registrieren, 2 = Passwort vergessen
        string authInfo = "";  // grüne Info-Zeile (z. B. nach dem Zurücksetzen)

        void BuildLogin(Panel r)
        {
            AcceptButton = null;
            footer.User = "guest";
            footer.Status = L("not_signed_in");

            int cw = 440;
            int ch = authMode == 0 ? 400 : (authMode == 1 ? 516 : 480);
            Card c = new Card();
            c.Title = authMode == 0 ? L("login_title") : (authMode == 1 ? L("reg_title") : L("forgot_title"));
            c.SetBounds((UIW - cw) / 2, TITLEH + (UIH - STATH - TITLEH - ch) / 2, cw, ch);
            r.Controls.Add(c);

            // Sprachumschalter
            HackButton de = new HackButton("DE", I18n.Lang == 0);
            de.Font = Theme.FB(8.5f);
            de.SetBounds(cw - 16 - 92, 9, 44, 24);
            de.Click += delegate { SetLanguage(0); };
            c.Controls.Add(de);
            HackButton en = new HackButton("EN", I18n.Lang == 1);
            en.Font = Theme.FB(8.5f);
            en.SetBounds(cw - 16 - 44, 9, 44, 24);
            en.Click += delegate { SetLanguage(1); };
            c.Controls.Add(en);

            Lbl(c, authMode == 0 ? L("login_sub") : (authMode == 1 ? L("reg_sub") : L("forgot_sub")), 16, 54, Theme.D(10f), Theme.Muted);

            int fw = cw - 32;
            FieldLabel(c, L("f_email"), 16, 92);
            TextBox tbEmail = Input(c, 16, 112, fw, false);
            tbEmail.Text = lastEmail;

            TextBox tbCode = null, tbPw, tbPw2 = null, tbName = null;
            int y;
            if (authMode == 2)
            {
                FieldLabel(c, L("f_code"), 16, 152);
                tbCode = Input(c, 16, 172, fw, false);
                tbCode.CharacterCasing = CharacterCasing.Upper;
                FieldLabel(c, L("f_newpw"), 16, 212);
                tbPw = Input(c, 16, 232, fw, true);
                FieldLabel(c, L("f_pw2"), 16, 272);
                tbPw2 = Input(c, 16, 292, fw, true);
                y = 332;
            }
            else if (authMode == 1)
            {
                FieldLabel(c, L("f_name"), 16, 152);
                tbName = Input(c, 16, 172, fw, false);
                FieldLabel(c, L("f_pw"), 16, 212);
                tbPw = Input(c, 16, 232, fw, true);
                FieldLabel(c, L("f_pw2"), 16, 272);
                tbPw2 = Input(c, 16, 292, fw, true);
                y = 332;
            }
            else
            {
                FieldLabel(c, L("f_pw"), 16, 152);
                tbPw = Input(c, 16, 172, fw, true);
                y = 212;
            }

            HackCheck remember = null;
            if (authMode != 2)
            {
                remember = new HackCheck(L("remember"));
                remember.SetBounds(16, y + 4, 200, 24);   // endet vor "passwort vergessen?" (rechts, 200 breit)
                c.Controls.Add(remember);
                if (authMode == 0)
                {
                    HackButton fg = new HackButton(L("forgot_link"), false);
                    fg.SetLink();
                    fg.TextAlign = ContentAlignment.MiddleRight;
                    fg.SetBounds(cw - 16 - 200, y + 3, 200, 26);
                    fg.Click += delegate { authMode = 2; authInfo = ""; lastEmail = tbEmail.Text.Trim(); BuildUi(); };
                    c.Controls.Add(fg);
                }
                y += 34;
            }

            Label err = LblBox(c, authInfo, 16, y, fw, 20, Theme.D(9.5f), authInfo.Length > 0 ? Theme.Ok : Theme.AccentHi);
            authInfo = "";

            HackButton go = new HackButton(authMode == 0 ? L("btn_login") : (authMode == 1 ? L("btn_reg") : L("btn_reset")), true);
            go.Font = Theme.FB(11f);
            go.SetBounds(16, y + 26, fw, 44);
            c.Controls.Add(go);
            AcceptButton = go;

            HackButton sw = new HackButton(authMode == 0 ? L("to_reg") : (authMode == 1 ? L("to_login") : L("back_login")), false);
            sw.SetLink();
            sw.SetBounds(16, y + 78, fw, 26);
            sw.Click += delegate { authMode = authMode == 0 ? 1 : 0; authInfo = ""; lastEmail = tbEmail.Text.Trim(); BuildUi(); };
            c.Controls.Add(sw);

            Label note = LblBox(c, L("local_note"), 16, y + 116, fw, 20, Theme.D(8.5f), Theme.Faint);
            note.TextAlign = ContentAlignment.MiddleCenter;

            go.Click += delegate
            {
                err.ForeColor = Theme.AccentHi;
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
            ApplyWindowColors();
            ApplyIcon();
            currentPage = 0;
            logLines.Clear();
            Log(LF("log_init", Telemetry.VERSION), K_OK);
            Log(IsAdmin() ? L("log_admin_ok") : L("log_admin_no"), IsAdmin() ? K_OK : K_ACC);
            Log(hotF8 ? LF("log_hk_ok", "F8", L("mv_title").ToLowerInvariant()) : LF("log_hk_fail", "F8"), hotF8 ? K_MUTED : K_ACC);
            Log(hotF7 ? LF("log_hk_ok", "F7", L("ck_title").ToLowerInvariant()) : LF("log_hk_fail", "F7"), hotF7 ? K_MUTED : K_ACC);
            Log(LF(isNew ? "log_register" : "log_login", a.Email), K_OK);
            if (remember == null) Log(L("log_auto"), K_OK);
            if (string.IsNullOrEmpty(a.RecHash)) Log(L("log_no_code"), K_ACC);
            EnsureSession();
            fxEntrance = true;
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
            LblBox(d.Root, L("rc_text"), 16, 52, 428, 54, Theme.D(9.5f), Theme.Muted);
            Panel box = new Panel();
            box.BackColor = Theme.Surface2;
            box.SetBounds(16, 112, 428, 64);
            d.Root.Controls.Add(box);
            Label lc = LblBox(box, code, 0, 0, 428, 64, Theme.FB(18f), Theme.Accent);
            lc.TextAlign = ContentAlignment.MiddleCenter;

            HackButton cp = new HackButton(L("rc_copy"), false);
            cp.SetBounds(16, 192, 206, 40);
            cp.Click += delegate { try { Clipboard.SetText(code); cp.Text = L("rc_copied"); } catch { } };
            d.Root.Controls.Add(cp);
            HackButton ok = new HackButton(L("rc_ok"), true);
            ok.SetBounds(238, 192, 206, 40);
            ok.Click += delegate { d.DialogResult = DialogResult.OK; };
            d.Root.Controls.Add(ok);
            LblBox(d.Root, L("rc_hint"), 16, 244, 428, 40, Theme.D(8.5f), Theme.Faint);

            d.AcceptButton = ok;
            d.Finish();
            d.ShowDialog(this);
            d.Dispose();
        }

        // Fragt Passwortfelder ab; validate gibt null (ok) oder eine Fehlermeldung zurück
        string[] Prompt(string title, string intro, string[] labels, string okText, Func<string[], string> validate, bool mask = true)
        {
            int n = labels.Length;
            int h = 96 + n * 60 + 84;
            DarkDialog d = new DarkDialog(title, 420, h, k);
            LblBox(d.Root, intro, 16, 52, 388, 36, Theme.D(9.5f), Theme.Muted);
            TextBox[] tbs = new TextBox[n];
            int y = 96;
            for (int i = 0; i < n; i++)
            {
                FieldLabel(d.Root, labels[i], 16, y);
                tbs[i] = Input(d.Root, 16, y + 20, 388, mask);
                y += 60;
            }
            Label err = LblBox(d.Root, "", 16, y, 388, 20, Theme.D(9.5f), Theme.AccentHi);

            HackButton cancel = new HackButton(L("cancel"), false);
            cancel.SetBounds(16, y + 28, 186, 40);
            cancel.Click += delegate { d.DialogResult = DialogResult.Cancel; };
            d.Root.Controls.Add(cancel);
            HackButton ok = new HackButton(okText, true);
            ok.SetBounds(218, y + 28, 186, 40);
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
            ApplyWindowColors();
            ApplyIcon();
            Log(LF("log_theme", L("th" + theme).ToLowerInvariant()), K_ACC);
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
            footer.User = string.IsNullOrEmpty(user.Name) ? user.Email.Split('@')[0] : user.Name;
            footer.Status = logLines.Count > 0 ? logLines[logLines.Count - 1].Key.Substring(10).ToLowerInvariant() : L("ready");

            List<Panel> pl = new List<Panel> { BuildToolsPage(), BuildSecurityPage(), BuildNetworkPage(), BuildSystemPage(), BuildOptimizePage(), BuildKeyboardPage(), BuildFilesPage(), BuildPrivacyPage(), BuildSettingsPage() };
            adStatus = null;
            if (AdminVisible) pl.Add(BuildAdminPage());
            pages = pl.ToArray();
            if (currentPage >= pages.Length) currentPage = 0;
            foreach (Panel p in pages) r.Controls.Add(p);
            BuildTabs(r);
            BuildTerminal(r);
            ShowPage(currentPage, false);
            if (fxEntrance)
            {
                // nach dem login: reiter leuchten nacheinander auf, seite baut sich auf
                for (int i = 0; i < navs.Length; i++) navs[i].PlayAppear(i * 45);
                PlayEntrance(pages[currentPage], 260);
                fxEntrance = false;
            }
        }

        // Kategorie-Leiste oben: Reiter über die volle Breite verteilt
        void BuildTabs(Panel r)
        {
            Panel bar = new Panel();
            bar.SetBounds(0, TITLEH, UIW, TABH);
            bar.BackColor = Theme.Side;

            List<string> nm = new List<string> { L("nav_tools"), L("nav_sec"), L("nav_net"), L("nav_sys"), L("nav_opt"), L("nav_kbd"), L("nav_files"), L("nav_priv"), L("nav_set") };
            if (AdminVisible) nm.Add(L("nav_admin"));
            string[] names = nm.ToArray();
            int n = names.Length;

            // Textbreite jedes Reiters messen (Geräte-Pixel -> logische Pixel)
            // und den Rest der Leiste gleichmäßig als Innenabstand verteilen.
            int[] tw = new int[n];
            int sum = 0;
            using (Font fc = Theme.DB(9f))
                for (int i = 0; i < n; i++)
                {
                    tw[i] = Math.Max(48, (int)Math.Ceiling(TextRenderer.MeasureText(names[i], fc, Size.Empty,
                                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width / k) + 12);
                    sum += tw[i];
                }
            const int margin = 8;
            int extra = Math.Max(0, (UIW - 2 * margin) - sum);

            navs = new TopTab[n];
            int x = margin;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                int w = tw[i] + extra / n + (i < extra % n ? 1 : 0);
                if (i == n - 1) w = Math.Max(tw[i], UIW - margin - x);   // letzter reiter schließt bündig ab
                TopTab t = new TopTab(((i + 1) % 10).ToString(), names[i]);   // ziffer = strg-kürzel
                t.Kind = i;
                t.SetBounds(x, 0, w, TABH);
                if (idx == ADMIN_PAGE)
                {
                    t.Click += delegate { ShowPage(ADMIN_PAGE); };
                    tip.SetToolTip(t, L("ad_nav_tip"));
                }
                else t.Click += delegate { ShowPage(idx); };
                bar.Controls.Add(t);
                navs[i] = t;
                x += w;
            }

            TopTab.All = navs;

            Panel line = new Panel();
            line.SetBounds(0, TABH - 1, UIW, 1);
            line.BackColor = Theme.Border;
            bar.Controls.Add(line);

            r.Controls.Add(bar);
        }

        void ShowPage(int index) { ShowPage(index, true); }

        void ShowPage(int index, bool animate)
        {
            bool changed = index != currentPage;
            currentPage = index;
            for (int i = 0; i < navs.Length; i++) navs[i].Active = i == index;
            TopTab.SlideTo(index, animate && changed);
            for (int i = 0; i < pages.Length; i++) pages[i].Visible = i == index;
            if (animate && changed && index < pages.Length) PlayEntrance(pages[index], 0);
        }

        // ---------------- Seiten-Animation: ein Raster-Scan von oben nach unten ----------------
        bool fxEntrance;          // true direkt nach dem Login -> "Boot"-Ablauf

        void PlayEntrance(Panel page, int baseDelay)
        {
            if (!Fx.Enabled || page == null) return;
            // die verzögerung hängt nur von der höhe ab: alles in einer zeile startet gleichzeitig,
            // so wirkt es wie eine einzige abtastlinie, die über die seite läuft
            int span = Math.Max(1, page.DisplayRectangle.Height);
            foreach (Control c in page.Controls)
            {
                int delay = baseDelay + (int)(Math.Max(0, c.Top) * 360.0 / span);
                ActionTile at = c as ActionTile;
                if (at != null) { at.PlayAppear(delay); continue; }
                Card cd = c as Card;
                if (cd != null) cd.PlayAppear(delay);
            }
        }

        void BuildTerminal(Panel r)
        {
            Card c = new Card();
            c.Title = L("term_title");
            int ty = PAGEY + PAGEH + 6;
            c.SetBounds(PAGEX + 24, ty, PAGEW - 48, UIH - STATH - 6 - ty);

            // rechts in der titelzeile: rechnername und hotkeys (user, admin und live-werte stehen unten)
            InfoStrip info = new InfoStrip();
            info.BackColor = c.BackColor;
            info.SetBounds(150, 12, c.Width - 150 - 30, 20);
            info.Add("host", Theme.Faint, 0);
            info.Add(Environment.MachineName, Theme.Muted, 6);
            info.Add("::", Theme.Faint, 12);
            info.Add("F7", Theme.Muted, 12);
            info.Add(L("ck_title").ToLowerInvariant(), Theme.Faint, 5);
            info.Add("F8", Theme.Muted, 14);
            info.Add(L("mv_title").ToLowerInvariant(), Theme.Faint, 5);
            c.Controls.Add(info);

            term = new RichTextBox();
            term.SetBounds(16, 46, c.Width - 32, c.Height - 46 - 6);
            term.BackColor = Theme.Surface;
            term.ForeColor = Theme.Text;
            term.BorderStyle = BorderStyle.None;
            term.ReadOnly = true;
            term.Font = Theme.F(9f);
            term.ScrollBars = RichTextBoxScrollBars.None;   // mit dem Mausrad scrollbar, ohne helle Leiste
            term.TabStop = false;
            c.Controls.Add(term);
            typeQ.Clear(); typeMsg = null;
            foreach (KeyValuePair<string, int> line in logLines) AppendLog(line, fxEntrance);   // nach login: start-meldungen tippen

            r.Controls.Add(c);
        }

        // =================================================================
        //  01  Externe Tools
        // =================================================================
        Panel BuildToolsPage()
        {
            Panel p = NewPage(L("pg_tools_h"), L("pg_tools_hint"), 0);
            int cw = 353, ch = 350, top = 90;

            Card mv = new Card();
            mv.Title = L("mv_title");
            mv.SetBounds(24, top + 322 + 16, cw, ch);   // unter dem auto-clicker
            p.Controls.Add(mv);

            mvBadge = Badge(mv, cw);
            LblBox(mv, L("mv_desc"), 16, 50, cw - 32, 52, Theme.D(9.5f), Theme.Muted);

            int mvSel = mvMode != null ? mvMode.SelectedIndex : 0;
            int mvVal = mvInterval != null ? (int)mvInterval.Value : 15;
            FieldLabel(mv, L("mv_interval"), 16, 106);
            mvInterval = Num(mv, 16, 126, cw - 32, 1, 3600, mvVal);

            FieldLabel(mv, L("mv_mode"), 16, 164);
            mvMode = Combo(mv, 16, 184, cw - 32, mvSel, L("mv_mode0"), L("mv_mode1"));

            mvButton = new HackButton("", true);
            mvButton.SetBounds(16, 230, cw - 32, 44);
            mvButton.Click += delegate { ToggleMover(); };
            mv.Controls.Add(mvButton);

            mvStats1 = Lbl(mv, "", 16, 292, Theme.F(9f), Theme.Muted);
            mvStats2 = Lbl(mv, "", 16, 314, Theme.F(9f), Theme.Muted);
            UpdateMoverUi();

            // vorhandene auswahl merken (bei sprach-/themenwechsel)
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

            int fw = 722;                 // volle breite, oben
            Card ck = new Card();
            ck.Title = L("ck_title");
            ck.SetBounds(24, top, fw, 322);
            p.Controls.Add(ck);

            ckBadge = Badge(ck, fw);
            LblBox(ck, L("ck_desc"), 16, 46, fw - 150, 34, Theme.D(9.5f), Theme.Muted);

            int colL = 16, colR = 380, colW = 326;

            // ---- links oben: KLICK-INTERVALL (std/min/sek/ms) ----
            FieldLabel(ck, L("ck_interval"), colL, 84);
            int fwi = (colW - 3 * 8) / 4;     // vier felder
            ckH  = Num(ck, colL + 0 * (fwi + 8), 104, fwi, 0, 23, vH);
            ckM  = Num(ck, colL + 1 * (fwi + 8), 104, fwi, 0, 59, vM);
            ckS  = Num(ck, colL + 2 * (fwi + 8), 104, fwi, 0, 59, vS);
            ckMs = Num(ck, colL + 3 * (fwi + 8), 104, fwi, 0, 999, vMs);
            Lbl(ck, L("ck_u_h"),  colL + 0 * (fwi + 8) + 4, 132, Theme.D(8.5f), Theme.Faint);
            Lbl(ck, L("ck_u_m"),  colL + 1 * (fwi + 8) + 4, 132, Theme.D(8.5f), Theme.Faint);
            Lbl(ck, L("ck_u_s"),  colL + 2 * (fwi + 8) + 4, 132, Theme.D(8.5f), Theme.Faint);
            Lbl(ck, L("ck_u_ms"), colL + 3 * (fwi + 8) + 4, 132, Theme.D(8.5f), Theme.Faint);

            // ---- links unten: MAUSTASTE + KLICK-TYP ----
            int half = (colW - 12) / 2;
            FieldLabel(ck, L("ck_button"), colL, 160);
            ckButtonSel = Combo(ck, colL, 180, half, ckB, L("ck_left"), L("ck_middle"), L("ck_right"));
            FieldLabel(ck, L("ck_type"), colL + half + 12, 160);
            ckType = Combo(ck, colL + half + 12, 180, half, ckT, L("ck_single"), L("ck_double"));

            // ---- rechts oben: WIEDERHOLUNG (eigenes panel = eigene radio-gruppe) ----
            FieldLabel(ck, L("ck_rep"), colR, 84);
            Panel repPanel = new Panel();
            repPanel.SetBounds(colR, 102, colW, 54);
            repPanel.BackColor = Theme.Surface;
            ck.Controls.Add(repPanel);
            ckRepN = Radio(repPanel, "", 0, 2, 22, repN);
            ckRepCount = Num(repPanel, 26, 3, 80, 1, 1000000, vRep);
            Lbl(repPanel, L("ck_rep_n"), 112, 5, Theme.D(10f), Theme.Text);
            ckRepUntil = Radio(repPanel, L("ck_rep_until"), 0, 30, colW - 10, !repN);

            // ---- rechts unten: ZIEL-POSITION (eigenes panel = eigene radio-gruppe) ----
            FieldLabel(ck, L("ck_pos"), colR, 160);
            Panel posPanel = new Panel();
            posPanel.SetBounds(colR, 178, colW, 86);
            posPanel.BackColor = Theme.Surface;
            ck.Controls.Add(posPanel);
            ckPosCur = Radio(posPanel, L("ck_pos_cur"), 0, 2, colW - 10, !posFix);
            ckPosFix = Radio(posPanel, L("ck_pos_fix"), 0, 28, 130, posFix);
            ckPickBtn = new HackButton(L("ck_pick"), false);
            ckPickBtn.Font = Theme.F(8.5f);
            ckPickBtn.SetBounds(134, 27, 110, 26);
            ckPickBtn.Click += delegate { PickClickPoint(); };
            posPanel.Controls.Add(ckPickBtn);
            ckPosX = Num(posPanel, 0, 56, 90, 0, 32000, vPx);
            Lbl(posPanel, "X", 92, 59, Theme.F(8.5f), Theme.Faint);
            ckPosY = Num(posPanel, 108, 56, 90, 0, 32000, vPy);
            Lbl(posPanel, "Y", 200, 59, Theme.F(8.5f), Theme.Faint);

            ckType.SelectedIndexChanged += delegate { UpdateClickerUi(); };
            ckH.ValueChanged += delegate { UpdateClickerUi(); };
            ckM.ValueChanged += delegate { UpdateClickerUi(); };
            ckS.ValueChanged += delegate { UpdateClickerUi(); };
            ckMs.ValueChanged += delegate { UpdateClickerUi(); };

            // ---- start/stopp + statistik ----
            ckButton = new HackButton("", true);
            ckButton.SetBounds(colL, 272, colW, 38);
            ckButton.Click += delegate { ToggleClicker(); };
            ck.Controls.Add(ckButton);

            ckStats1 = Lbl(ck, "", colR, 272, Theme.F(9f), Theme.Muted);
            ckStats2 = Lbl(ck, "", colR, 292, Theme.F(9f), Theme.Muted);
            UpdateClickerUi();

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
            hint.Font = Theme.FB(12f);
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
            if (kbHook == IntPtr.Zero) { Log(L("log_kbd_fail"), K_ACC); return; }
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
            kbButton.Text = kbLocked ? L("kbd_unlock") : "\u25B6  " + L("kbd_lock");
            if (kbLocked) kbButton.SetRunning(); else kbButton.SetPrimary();
            if (kbBadge != null && !kbBadge.IsDisposed)
            {
                kbBadge.Text = kbLocked ? L("kbd_locked") : L("kbd_ready");
                kbBadge.ForeColor = kbLocked ? Theme.Accent : Theme.Ok;
            }
            if (kbCountdown != null && !kbCountdown.IsDisposed)
                kbCountdown.Text = kbLocked ? LF("kbd_remain", kbRemain) : "";
            if (kbSeconds != null && !kbSeconds.IsDisposed) kbSeconds.Enabled = !kbLocked;
        }

        Panel BuildKeyboardPage()
        {
            Panel p = NewPage(L("pg_kbd_h"), L("pg_kbd_hint"), 5);
            int cw = 353;

            Card c = new Card();
            c.Title = L("kbd_title");
            c.SetBounds(24, 90, cw, 310);
            p.Controls.Add(c);
            kbBadge = Badge(c, cw);
            LblBox(c, L("kbd_desc"), 16, 50, cw - 32, 54, Theme.D(9.5f), Theme.Muted);
            FieldLabel(c, L("kbd_seconds"), 16, 112);
            int secVal = kbSeconds != null ? (int)kbSeconds.Value : 60;
            kbSeconds = Num(c, 16, 132, cw - 32, 5, 600, secVal);
            kbButton = new HackButton("", true);
            kbButton.SetBounds(16, 186, cw - 32, 44);
            kbButton.Click += delegate { ToggleKeyboard(); };
            c.Controls.Add(kbButton);
            kbCountdown = Lbl(c, "", 16, 244, Theme.FB(11f), Theme.Accent);
            LblBox(c, L("kbd_safe"), 16, 274, cw - 32, 30, Theme.D(8.5f), Theme.Faint);
            UpdateKeyboardUi();

            Card mc = new Card();
            mc.Title = L("ms_title");
            mc.SetBounds(24 + cw + 16, 90, cw, 310);
            p.Controls.Add(mc);
            msBadge = Badge(mc, cw);
            LblBox(mc, L("ms_desc"), 16, 50, cw - 32, 54, Theme.D(9.5f), Theme.Muted);
            FieldLabel(mc, L("kbd_seconds"), 16, 112);
            int msVal = msSeconds != null ? (int)msSeconds.Value : 60;
            msSeconds = Num(mc, 16, 132, cw - 32, 5, 600, msVal);
            msButton = new HackButton("", true);
            msButton.SetBounds(16, 186, cw - 32, 44);
            msButton.Click += delegate { ToggleMouse(); };
            mc.Controls.Add(msButton);
            msCountdown = Lbl(mc, "", 16, 244, Theme.FB(11f), Theme.Accent);
            LblBox(mc, L("ms_safe"), 16, 274, cw - 32, 30, Theme.D(8.5f), Theme.Faint);
            UpdateMouseUi();

            Card info = new Card();
            info.Title = L("kbd_info_t");
            info.SetBounds(24, 414, 722, 196);
            p.Controls.Add(info);
            LblBox(info, L("kbd_info"), 16, 46, 690, 140, Theme.D(9.5f), Theme.Muted);   // platz für alle zeilen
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
            if (msHook == IntPtr.Zero) { Log(L("log_ms_fail"), K_ACC); return; }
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
            msButton.Text = msLocked ? L("ms_unlock") : "\u25B6  " + L("ms_lock");
            if (msLocked) msButton.SetRunning(); else msButton.SetPrimary();
            if (msBadge != null && !msBadge.IsDisposed) { msBadge.Text = msLocked ? L("kbd_locked") : L("kbd_ready"); msBadge.ForeColor = msLocked ? Theme.Accent : Theme.Ok; }
            if (msCountdown != null && !msCountdown.IsDisposed) msCountdown.Text = msLocked ? LF("ms_remain", msRemain) : "";
            if (msSeconds != null && !msSeconds.IsDisposed) msSeconds.Enabled = !msLocked;
        }

        // ---- Bildschirm sperren ----
        void LockScreen()
        {
            try { if (!LockWorkStation()) throw new System.ComponentModel.Win32Exception(); Log(L("log_lockscreen"), K_ACC); }
            catch (Exception ex) { Log(LF("log_error", L("t_lockscreen"), ex.Message), K_ACC); }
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
            mvButton.Text = on ? L("stop") + "   [F8]" : "\u25B6  " + L("start") + "   [F8]";
            if (on) mvButton.SetRunning(); else mvButton.SetPrimary();
            SetBadge(mvBadge, on);
            mvInterval.Enabled = !on;
            mvStats1.Text = L("mv_moves") + mvCount;
            mvStats2.Text = L("mv_lastpos") + mvLast;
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
            mvLast = "X=" + x + "  Y=" + y + "  @ " + DateTime.Now.ToString("HH:mm:ss");
            if (mvStats1 != null && !mvStats1.IsDisposed)
            {
                mvStats1.Text = L("mv_moves") + mvCount;
                mvStats2.Text = L("mv_lastpos") + mvLast;
            }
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
            ckButton.Text = on ? L("stop") + "   [F7]" : "\u25B6  " + L("start") + "   [F7]";
            if (on) ckButton.SetRunning(); else ckButton.SetPrimary();
            SetBadge(ckBadge, on);
            Control[] fields = { ckH, ckM, ckS, ckMs, ckButtonSel, ckType, ckRepN, ckRepUntil, ckRepCount, ckPosCur, ckPosFix, ckPosX, ckPosY, ckPickBtn };
            foreach (Control f in fields) if (f != null) f.Enabled = !on;
            ckStats1.Text = L("ck_clicks") + ckCount;
            double cps = 1000.0 / ClickIntervalMs() * (ckType.SelectedIndex == 1 ? 2 : 1);
            ckStats2.Text = L("ck_rate") + cps.ToString(cps < 10 ? "0.0" : "0") + L("ck_per_s");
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
            if (ckStats1 != null && !ckStats1.IsDisposed) ckStats1.Text = L("ck_clicks") + ckCount;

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
            Panel p = NewPage(L("pg_sec_h"), L("pg_sec_hint"), 1);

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
            int y = AddTiles(p, tools, 2, 86, 64);

            HackButton all = new HackButton(L("all_btn"), true);
            all.Font = Theme.FB(10.5f);
            all.SetBounds(24, y + 2, 722, 44);
            all.Click += delegate
            {
                if (!ConfirmTempDelete()) return;
                Telemetry.Track("full_check");
                string nl = "Write-Host ''\n";
                RunInWindow(L("all_title"), PsWinget() + nl + PsScan(1) + nl + PsDism() + nl + PsSfc() + nl + PsTemp());
            };
            p.Controls.Add(all);
            Label d = LblBox(p, L("all_desc"), 24, y + 52, 722, 18, Theme.D(9f), Theme.Faint);
            d.TextAlign = ContentAlignment.MiddleCenter;
            return p;
        }

        // =================================================================
        //  03  Netzwerk
        // =================================================================
        Panel BuildNetworkPage()
        {
            Panel p = NewPage(L("pg_net_h"), L("pg_net_hint"), 2);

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
            AddTiles(p, tools, 2, 86, 64);
            return p;
        }

        // =================================================================
        //  04  System
        // =================================================================
        Panel BuildSystemPage()
        {
            Panel p = NewPage(L("pg_sys_h"), L("pg_sys_hint"), 3);

            Card mon = new Card();
            mon.Title = L("monitor");
            mon.SetBounds(24, 86, 722, 116);
            p.Controls.Add(mon);

            mCpu = new MeterBar();  mCpu.Caption = "CPU";   mCpu.SetBounds(16, 50, 430, 18);  mon.Controls.Add(mCpu);
            mRam = new MeterBar();  mRam.Caption = "RAM";   mRam.SetBounds(16, 70, 430, 18);  mon.Controls.Add(mRam);
            mDisk = new MeterBar(); mDisk.Caption = "C:\\"; mDisk.SetBounds(16, 90, 430, 18); mon.Controls.Add(mDisk);

            Panel vsep = new Panel(); vsep.BackColor = Theme.Border; vsep.SetBounds(462, 52, 1, 54); mon.Controls.Add(vsep);
            LblBox(mon, "os  : " + OsName(), 476, 50, 232, 18, Theme.F(8.5f), Theme.Muted).AutoEllipsis = true;
            LblBox(mon, "cpu : " + CpuName(), 476, 70, 232, 18, Theme.F(8.5f), Theme.Muted).AutoEllipsis = true;
            lUptime = LblBox(mon, "up  : --", 476, 90, 232, 18, Theme.F(8.5f), Theme.Muted);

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
            AddTiles(p, tools, 3, 212, 64);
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

            if (header != null && cpuNow >= 0) header.SetLoad(cpuNow);
            if (footer != null) { footer.Cpu = cpuNow; footer.Ram = ramNow; footer.Online = Telemetry.Online; footer.Invalidate(); }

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
                lUptime.Text = string.Format("up  : {0}d {1:00}:{2:00}:{3:00}", up.Days, up.Hours, up.Minutes, up.Seconds);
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
            Panel p = NewPage(L("pg_opt_h"), L("pg_opt_hint"), 4);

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
            int y = AddTiles(p, tools, 2, 86, 64);

            Card info = new Card();
            info.Title = L("opt_info_t");
            info.Corners = false;
            info.SetBounds(24, y + 2, 722, 82);
            p.Controls.Add(info);
            LblBox(info, L("opt_info"), 16, 44, 690, 34, Theme.D(9.5f), Theme.Muted);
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
            Panel p = NewPage(L("pg_set_h"), L("pg_set_hint"), 8);
            int cw = 353;

            // Konto
            Card acc = new Card();
            acc.Title = L("acc");
            acc.SetBounds(24, 86, cw, 240);
            p.Controls.Add(acc);
            int half = (cw - 32 - 12) / 2;
            bool rem = Store.IsRemembered(user), hasCode = !string.IsNullOrEmpty(user.RecHash);
            bool hasName = !string.IsNullOrEmpty(user.Name);
            // werte immer rechts NEBEN die beschriftung setzen – sonst verdeckt "name     :" den anfang des werts
            Label kName = Lbl(acc, L("acc_name"), 16, 52, Theme.F(9.5f), Theme.Muted);
            int vx = Math.Max(92, kName.Right);
            LblBox(acc, hasName ? user.Name : L("name_none"), vx, 52, cw - 94 - vx, 20, Theme.FB(9.5f), hasName ? Theme.Text : Theme.Warn).AutoEllipsis = true;
            HackButton chn = new HackButton(L("name_edit"), !hasName);
            chn.Font = Theme.FB(8f);
            chn.SetBounds(cw - 16 - 56, 50, 56, 22);
            chn.Click += delegate { ChangeName(); };
            acc.Controls.Add(chn);
            LblBox(acc, L("acc_email") + user.Email, 16, 76, cw - 32, 20, Theme.F(9.5f), Theme.Text).AutoEllipsis = true;
            Lbl(acc, L("acc_created") + new DateTime(user.Created).ToString("dd.MM.yyyy  HH:mm"), 16, 98, Theme.F(9.5f), Theme.Muted);
            Label kRem = Lbl(acc, L("acc_remember"), 16, 120, Theme.F(9.5f), Theme.Muted);
            Label vRem = Lbl(acc, rem ? L("on") : L("off"), Math.Max(92, kRem.Right), 120, Theme.FB(9.5f), rem ? Theme.Ok : Theme.Muted);
            Label kCode = Lbl(acc, L("acc_code"), Math.Max(180, vRem.Right + 16), 120, Theme.F(9.5f), Theme.Muted);
            Lbl(acc, hasCode ? L("code_yes") : L("code_no"), kCode.Right, 120, Theme.FB(9.5f), hasCode ? Theme.Ok : Theme.Warn);

            HackButton cpw = new HackButton(L("chpw"), false);
            cpw.Font = Theme.FB(9f);
            cpw.SetBounds(16, 148, half, 34);
            cpw.Click += delegate { ChangePassword(); };
            acc.Controls.Add(cpw);
            HackButton nc = new HackButton(hasCode ? L("newcode_btn") : L("newcode_btn0"), !hasCode);
            nc.Font = Theme.FB(9f);
            nc.SetBounds(16 + half + 12, 148, half, 34);
            nc.Click += delegate { NewRecoveryCode(); };
            acc.Controls.Add(nc);
            HackButton lo = new HackButton(L("logout"), false);
            lo.SetBounds(16, 192, cw - 32, 34);
            lo.Click += delegate { SignOut(); };
            acc.Controls.Add(lo);

            // Sprache
            Card lang = new Card();
            lang.Title = L("lang");
            lang.SetBounds(24, 336, cw, 130);
            p.Controls.Add(lang);
            LblBox(lang, L("lang_desc"), 16, 48, cw - 32, 34, Theme.D(9.5f), Theme.Muted);
            HackButton de = new HackButton("DEUTSCH", I18n.Lang == 0);
            de.SetBounds(16, 84, half, 34);
            de.Click += delegate { if (I18n.Lang != 0) SetLanguage(0); };
            lang.Controls.Add(de);
            HackButton en = new HackButton("ENGLISH", I18n.Lang == 1);
            en.SetBounds(16 + half + 12, 84, half, 34);
            en.Click += delegate { if (I18n.Lang != 1) SetLanguage(1); };
            lang.Controls.Add(en);

            // Start-Animation (CMD-Intro)
            Card ia = new Card();
            ia.Title = L("intro_title");
            ia.SetBounds(24, 476, cw, 112);
            p.Controls.Add(ia);
            bool ion = Store.IntroEnabled != 0;
            LblBox(ia, L("intro_desc"), 16, 50, cw - 32 - 96, 52, Theme.D(9.5f), Theme.Muted);   // 3 zeilen platz
            HackButton itg = new HackButton(ion ? "● " + L("st_on") : "○ " + L("st_off"), ion);
            itg.SetBounds(cw - 16 - 84, 50, 84, 30);
            itg.Click += delegate { SetIntro(Store.IntroEnabled == 0); };
            ia.Controls.Add(itg);

            // Oberflächen-Animationen
            Card fxc = new Card();
            fxc.Title = L("fx_title");
            fxc.SetBounds(24 + cw + 16, 476, cw, 112);
            p.Controls.Add(fxc);
            bool fon = Store.FxEnabled != 0;
            LblBox(fxc, L("fx_desc"), 16, 50, cw - 32 - 96, 52, Theme.D(9.5f), Theme.Muted);   // 3 zeilen platz
            HackButton ftg = new HackButton(fon ? "● " + L("st_on") : "○ " + L("st_off"), fon);
            ftg.SetBounds(cw - 16 - 84, 50, 84, 30);
            ftg.Click += delegate { SetFx(Store.FxEnabled == 0); };
            fxc.Controls.Add(ftg);

            // Design
            Card des = new Card();
            des.Title = L("design");
            des.SetBounds(24 + cw + 16, 86, cw, 180);
            p.Controls.Add(des);
            tip.SetToolTip(des, L("design_desc"));
            int sw = (cw - 32 - 12) / 2;
            for (int i = 0; i < Theme.Accents.Length; i++)
            {
                int idx = i;
                Swatch s = new Swatch(Theme.Accents[i], L("th" + i), i == Theme.Current);
                s.SetBounds(16 + (i % 2) * (sw + 12), 52 + (i / 2) * 42, sw, 36);
                s.Click += delegate { if (idx != Theme.Current) SetTheme(idx); };
                des.Controls.Add(s);
            }

            // Statistik
            Card st = new Card();
            st.Title = L("st_title");
            st.SetBounds(24 + cw + 16, 276, cw, 96);
            p.Controls.Add(st);
            bool on = Telemetry.Enabled;
            string desc = !Telemetry.Configured ? L("st_nocfg") : (on ? L("st_on_desc") : L("st_off_desc"));
            LblBox(st, desc, 16, 50, Telemetry.Configured ? cw - 32 - 96 : cw - 32, 34, Theme.D(9.5f), Theme.Muted);
            if (Telemetry.Configured)
            {
                HackButton tg = new HackButton(on ? "● " + L("st_on") : "○ " + L("st_off"), on);
                tg.SetBounds(cw - 16 - 84, 50, 84, 30);
                tg.Click += delegate { SetStats(!Telemetry.Enabled); };
                st.Controls.Add(tg);
            }

            // Updates
            Card up = new Card();
            up.Title = L("up_title");
            up.SetBounds(24 + cw + 16, 382, cw, 84);
            p.Controls.Add(up);
            upStatus = LblBox(up, "", 16, 51, cw - 32 - 120, 22, Theme.D(9.5f), Theme.Muted);
            upStatus.AutoEllipsis = true;
            upButton = new HackButton(L("up_btn_check"), false);
            upButton.Font = Theme.FB(8.5f);
            upButton.SetBounds(cw - 16 - 108, 46, 108, 28);
            upButton.Click += delegate { UpdateButtonClick(); };
            up.Controls.Add(upButton);
            tip.SetToolTip(upButton, "$ GET api.github.com/repos/" + Updater.REPO + "/releases/latest");
            RefreshUpdateCard();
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
            Panel p = NewPage(L("pg_files_h"), L("pg_files_hint"), 6);
            Tool[] tools = {
                new Tool("hash", "$ Get-FileHash (MD5/SHA1/SHA256)", false, delegate { FileHash(); }),
                new Tool("dupes", "$ Get-ChildItem -Recurse -File\n$ SHA1 (files of equal size)", false, delegate { FindDupes(); }),
                new Tool("shred", "$ [IO.File]::Open() -> random bytes\n$ Remove-Item", true, delegate { ShredFile(); }),
            };
            AddTiles(p, tools, 2, 86, 64);
            return p;
        }
        Panel BuildPrivacyPage()
        {
            Panel p = NewPage(L("pg_priv_h"), L("pg_priv_hint"), 7);
            Tool[] tools = {
                new Tool("telemetry", "$ AllowTelemetry = 0\n$ Set-Service DiagTrack -StartupType Disabled", true, delegate { if (Confirm(L("t_telemetry"), L("c_telemetry"))) RunInWindow(L("t_telemetry"), PsTelemetry()); }),
                new Tool("traces", "$ del %TEMP%\\*, Prefetch\\*, Recent\\*\n$ echo off | clip", true, delegate { if (Confirm(L("t_traces"), L("c_traces"))) RunInWindow(L("t_traces"), PsTraces()); }),
                new Tool("adid", "$ AdvertisingInfo\\Enabled = 0", false, delegate { RunInWindow(L("t_adid"), PsAdId()); }),
                new Tool("lockscreen", "$ LockWorkStation", false, delegate { LockScreen(); }),
            };
            AddTiles(p, tools, 2, 86, 64);
            return p;
        }

        string Head(string text) { return "Write-Host '>>> " + Q(text) + "' -ForegroundColor " + Theme.PsColors[Theme.Current] + "\n"; }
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
                   Head(L(type == 1 ? "t_quick" : "t_full") + (type == 2 ? " - " + L("ps_long") : "")) +
                   MPCMD + " -Scan -ScanType " + type + "\n";
        }

        string PsSfc() { return Head(L("t_sfc")) + "sfc /scannow\n"; }
        string PsDism() { return Head(L("t_dism") + " - " + L("ps_long")) + "DISM /Online /Cleanup-Image /RestoreHealth\n"; }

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
            if (r != DialogResult.Yes) Log(LF("log_cancel", title.ToLowerInvariant()), K_MUTED);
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
            if (header != null) header.Pulse();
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
                Log(LF("log_opened", title.ToLowerInvariant()), K_ACC);
            }
            catch (Exception ex)
            {
                Log(LF("log_error", title, ex.Message), K_ACC);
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
            if (header != null) header.Pulse();
            string col = Theme.PsColors[Theme.Current];
            string full =
                "$Host.UI.RawUI.WindowTitle = 'TOOLBOX // " + Q(title) + "'\n" +
                "$Host.UI.RawUI.BackgroundColor = 'Black'; $Host.UI.RawUI.ForegroundColor = 'Gray'; Clear-Host\n" +
                "Write-Host '  > TOOLBOX  ::  by " + Q(CREATOR) + "' -ForegroundColor " + col + "\n" +
                "Write-Host '  ------------------------------------------------------' -ForegroundColor DarkGray\n" +
                "Write-Host ''\n" +
                script +
                "Write-Host ''\nWrite-Host '  " + Q(L("ps_done")) + "' -ForegroundColor Green\n";
            string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(full));
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(PowerShellExe,
                    "-NoExit -NoProfile -ExecutionPolicy Bypass -EncodedCommand " + enc);
                psi.UseShellExecute = true;
                Process.Start(psi);
                Log(LF("log_started", title.ToLowerInvariant()), K_ACC);
            }
            catch (Exception ex)
            {
                Log(LF("log_error", title, ex.Message), K_ACC);
            }
        }
    }
}
