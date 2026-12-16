<p align="center"><img src=".github/banner.svg" alt="ToolBox – Ein Werkzeugkasten für Windows – alles in einem Programm" width="100%"></p>

<p align="center"><a href="../../releases/latest/download/ToolBox.exe"><img src="https://img.shields.io/badge/Download-ToolBox.exe-6D4AFF?style=flat-square&labelColor=12121A&color=6D4AFF&logo=windows&logoColor=white" alt="Download: ToolBox.exe"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%2F%2011-6D4AFF?style=flat-square&labelColor=12121A&color=6D4AFF&logo=windows&logoColor=white" alt="Windows: 10 / 11">
  <img src="https://img.shields.io/github/v/release/notnixxus/toolbox?style=flat-square&labelColor=12121A&color=6D4AFF&label=Version" alt="Version"></p>

# ToolBox

Ein Werkzeugkasten für Windows: Auto-Clicker, Mausbeweger, Virenscan,
Systemreparatur, Netzwerk-Tools und mehr – alles in einem Programm.

## Download

1. **[ToolBox.exe herunterladen](../../releases/latest/download/ToolBox.exe)** (oder unter [Releases](../../releases))
2. Doppelklick, keine Installation nötig
3. Windows fragt nach **Administratorrechten**, denn die brauchen `sfc`, `DISM` und das Löschen von `C:\Windows\Temp`

> **Windows SmartScreen-Warnung?** Die EXE ist nicht digital signiert. Klicke auf
> **„Weitere Informationen“ → „Trotzdem ausführen“**. Der komplette Quellcode liegt in diesem Repo in [`src/`](src).

**Voraussetzungen:** Windows 10 oder 11. Das benötigte .NET Framework 4.8 ist dort bereits vorinstalliert.

---

## Funktionen

**Aussehen (neu in v6.5):** NX 2 – Midnight Violet, das gemeinsame Design aller Apps – dunkle Oberfläche mit leuchtendem Farbverlauf (Standard: Violett → Cyan), große
schräge Überschriften und Kacheln mit farbigen Symbolen. Links stehen die Bereiche in einer
Seitenleiste, darüber dein Konto, darunter CPU, RAM und die Version. Den Farbverlauf wählst du
unter *Einstellungen → Darstellung* aus sechs Farben. Mit **Strg+1 … Strg+9** springst du direkt
zu einem Bereich. Unten zeigt der **Verlauf**, was zuletzt passiert ist.

### Externe Tools
| Tool | Beschreibung |
|---|---|
| **Mausbeweger** | Bewegt den Mauszeiger in festen Abständen (Standard: 15 s), z. B. damit der PC nicht in den Ruhemodus geht. Zufällige Position oder kleine Bewegung. **Hotkey F8** |
| **Auto-Clicker** | Vollwertiger Auto-Clicker im Stil von OP Auto Clicker: Intervall in **Stunden/Minuten/Sekunden/Millisekunden**, linke/mittlere/rechte Taste, Einfach- oder Doppelklick, **Wiederholung** (feste Anzahl oder bis gestoppt) und **Zielposition** (aktueller Mauszeiger oder fester Punkt per „Punkt wählen"). **Hotkey F7** zum Starten/Stoppen |

### Sicherheit
| Tool | Was es macht |
|---|---|
| Programme aktualisieren | `winget upgrade --all`: aktualisiert alle installierten Programme |
| Virenscan schnell / vollständig | Microsoft Defender, aktualisiert vorher die Virendefinitionen |
| Defender-Status | Ist der Schutz aktiv? Welche Bedrohungen wurden gefunden? |
| Systemdateien prüfen | `sfc /scannow`: repariert beschädigte Windows-Dateien |
| Windows-Abbild reparieren | `DISM /RestoreHealth` |
| Firewall-Status | Firewall für alle Netzwerktypen an? |
| Temporäre Dateien löschen | leert `%temp%` und `C:\Windows\Temp`, mit Rückfrage |
| Offene Ports | welche Programme auf Verbindungen aus dem Netzwerk warten |
| Letzte Fehler | die letzten Fehlermeldungen von Windows und Programmen |
| Hosts-Datei | zeigt die Datei, die einzelne Webadressen umleiten kann |
| **Komplett-Check** | Update → Scan → DISM → sfc → Temp, nacheinander in einem Fenster |

### Netzwerk
**Geräte im Netzwerk** *(neu in v6.1)*: zeigt alle Geräte, die gerade mit deinem WLAN/LAN verbunden sind – mit IP-Adresse, Name, MAC-Adresse und Hinweis (Router, dieser PC, Handy/Tablet mit privater MAC). Durchsucht nur dein eigenes Netz und ändert nichts.

Außerdem: IP-Konfiguration, öffentliche IP-Adresse, Ping-Test, Traceroute, aktive Verbindungen
(welches Programm mit wem), WLAN-Profile und WLAN-Passwörter, DNS-Cache leeren, Cloudflare-DNS
einstellen, Speedtest und Netzwerk zurücksetzen.

### System
**Auslastung** von CPU, RAM und Laufwerk C: live, dazu Windows-Version, Prozessor und wie lange der
PC schon läuft. Außerdem: Systeminformationen, installierte Programme, Autostart-Programme,
Akkubericht, Datenträgerbereinigung, Papierkorb leeren, große Dateien, Windows-Produktschlüssel,
Umgebungsvariablen, Task-Manager, Geräte-Manager und Dienste.

### Optimierung
| Tool | Was es macht |
|---|---|
| **Chris Titus WinUtil** | startet [WinUtil](https://github.com/ChrisTitusTech/winutil) (`irm https://christitus.com/win \| iex`): Programme installieren, Bloatware & Telemetrie entfernen, Tweaks, Updates. Mit Sicherheitsabfrage. |
| Wiederherstellungspunkt | sichert den Systemzustand, **vor Optimierungen empfohlen** |
| Systemwiederherstellung | zu einem Wiederherstellungspunkt zurückkehren |
| Ultimative Leistung | aktiviert den versteckten Energieplan für maximale Leistung |
| Energieoptionen, Visuelle Effekte | Windows-Einstellungen für Energie und Animationen |
| Laufwerk optimieren | TRIM (SSD) bzw. Defragmentierung (HDD) |
| Update-Cache leeren | hilft bei hängenden Windows-Updates |
| Autostart verwalten | Autostart-Programme ein- oder ausschalten |
| Arbeitsspeicher freigeben | gibt RAM frei, den Programme gerade nicht brauchen |

> WinUtil ist ein Tool eines Drittanbieters (Chris Titus Tech). Es wird bei jedem Start aus dem Internet geladen und kann Windows tiefgreifend verändern.

### Maus & Tastatur
| Tool | Funktion |
|---|---|
| **Tastatursperre** | sperrt alle Tasteneingaben zum Reinigen der Tastatur (Maus bleibt aktiv). Entsperren per Mausklick, automatischer Zeit oder `Strg+Alt+Entf`. |
| **Maussperre** | sperrt die Maus zum Reinigen (Tastatur bleibt aktiv). Entsperren per `Strg+Umschalt+M`, Zeit oder `Strg+Alt+Entf`. |

### Dateien
| Tool | Funktion |
|---|---|
| **Prüfsumme berechnen** | MD5/SHA1/SHA256 einer Datei berechnen (Downloads prüfen) |
| **Doppelte Dateien finden** | identische Dateien in einem Ordner finden und zeigen, wie viel Platz frei würde (löscht nichts selbst) |
| **Datei sicher löschen** | Datei mit Zufallsdaten überschreiben und endgültig löschen (auf SSDs, USB-Sticks und in OneDrive nicht 100 % sicher) |

### Privatsphäre
| Tool | Funktion |
|---|---|
| **Telemetrie ausschalten** | Windows-Datensammlung reduzieren (DiagTrack aus) |
| **Nutzungsspuren löschen** | Temp, Prefetch, zuletzt verwendet, Zwischenablage leeren |
| **Werbe-ID ausschalten** | Werbe-ID des Kontos deaktivieren |
| **Bildschirm sperren** | PC sofort sperren |

### Einstellungen
- **Lokales Konto** mit E-Mail und Passwort, *Anmeldung merken*, Passwort ändern und zurücksetzen per Wiederherstellungscode
- **Sprache:** Deutsch / English
- **Darstellung:** sechs Farbverläufe für Knöpfe, Markierungen und das Leuchten im Hintergrund: Rot, Grün, Blau, **NX Violett** (Standard: Violett → Cyan, das gemeinsame Design aller Apps), Orange, Türkis
- **Anonyme Statistik** an- und ausschalten
- **Start-Animation:** Beim Öffnen erscheint kurz ein Konsolenfenster mit dem ToolBox-Schriftzug in deiner Akzentfarbe, weiter geht es mit einer beliebigen Taste. Abschaltbar unter *Einstellungen → Effekte* oder per Startparameter `/nointro`.
- **Updates:** Die ToolBox prüft beim Start, ob auf GitHub eine neue Version liegt, und zeigt das unten in der Seitenleiste an. Unter *Einstellungen → Updates* lädt **Jetzt installieren** die neue `ToolBox.exe`, ersetzt die alte und startet neu.

Jede Aktion beschreibt kurz, **was sie bewirkt**. Fährst du mit der Maus darüber, siehst du den genauen Befehl. Befehle laufen sichtbar in einem eigenen PowerShell-Fenster. Alles, was etwas löscht oder zurücksetzt, fragt vorher nach.

---

## Konto und Datenschutz

- Das **Konto ist rein lokal**. Es liegt in `%APPDATA%\ToolBox\accounts.dat` auf deinem PC, das Passwort nur als sicherer Hash (PBKDF2-SHA256 mit Salt).
- **Anmeldung merken:** Beim nächsten Start wirst du automatisch angemeldet. Das Anmelde-Token ist mit Windows-DPAPI verschlüsselt und funktioniert nur mit deinem Windows-Benutzer. „Abmelden“ löscht es wieder.
- **Passwort vergessen?** Bei der Registrierung bekommst du einen **Wiederherstellungscode** (z. B. `K7QM-3XPA-9RTW-HD2C`). Damit setzt du auf dem Login-Bildschirm unter *„Passwort vergessen?“* ein neues Passwort. Unter *Einstellungen → Konto* kannst du dein Passwort ändern oder einen neuen Code erstellen.
- **Anonyme Nutzungsstatistik:** Beim ersten Start fragt die ToolBox, ob sie senden darf. Gesendet werden nur eine zufällige Installations-ID, Programm- und Windows-Version, Sprache und Akzentfarbe sowie welche Tools benutzt werden. **Keine E-Mail, kein Passwort, keine Dateien.** Jederzeit abschaltbar unter Einstellungen.
- **Update-Prüfung:** Beim Start fragt die ToolBox bei GitHub nach der neuesten Version. Dabei wird nichts über dich gesendet.
  Details: **[DATENSCHUTZ.md](DATENSCHUTZ.md)**
- **Admin-Bereich:** Der Bereich **Admin** zeigt Live-Zahlen, Sitzungen und die beliebtesten Tools direkt im Programm. Er ist **standardmäßig für niemanden sichtbar**. Als Betreiber öffnest du ihn mit **Strg+Umschalt+A** und dem **Admin-Passwort** und schaltest dort unter **„Zugriff verwalten“** gezielt einzelne Nutzer frei – auch solche, die gerade online sind. Nur diese sehen den Bereich dann (ohne Passwort). Das Passwort steht **nicht** im Code; es wird auf dem Server geprüft und per Windows-DPAPI nur für diesen PC verschlüsselt gespeichert.

---

## Sicherheit

Ehrliche Einordnung in **[SICHERHEIT.md](SICHERHEIT.md)**. Kurz:

- **Geschützt:** dein Server, deine Daten und dein Admin-Passwort (Row Level Security, feste `search_path`, 20-stelliges Zufallspasswort, Brute-Force-Bremse, Eingabe- und Spam-Limits).
- **Nicht möglich (bei jeder Client-App so):** die EXE auf fremden PCs vor „Modden" schützen oder den öffentlichen Supabase-Key verstecken. Ein Modder betrifft nur seinen eigenen PC, nicht deinen Server.
- **Server härten:** einmal **[`online/supabase-security-v4.6.sql`](online/supabase-security-v4.6.sql)** und **[`online/supabase-admin-access-v4.7.sql`](online/supabase-admin-access-v4.7.sql)** und **[`online/supabase-username-v4.8.sql`](online/supabase-username-v4.8.sql)** und **[`online/supabase-security-v6.2.sql`](online/supabase-security-v6.2.sql)** (schaltet das alte „Datei teilen“ ab) im Supabase SQL-Editor ausführen.

---

## Hinweis

Benutze den Auto-Clicker und den Mausbeweger verantwortungsvoll. In vielen Online-Spielen und auf manchen Plattformen sind solche Tools laut Nutzungsbedingungen verboten. Die Nutzung der ToolBox erfolgt auf eigene Verantwortung.

---

## Selbst bauen

Es wird nur der C#-Compiler gebraucht, der in Windows schon enthalten ist. Visual Studio ist nicht nötig.

```bash
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

Danach liegt `ToolBox.exe` im Hauptordner.

| Pfad | Inhalt |
|---|---|
| [`src/ToolBox.cs`](src/ToolBox.cs) | kompletter Quellcode (WinForms, C#) |
| [`src/build.ps1`](src/build.ps1) | Build-Skript |
| [`src/app.ico`](src/app.ico) | Programm-Symbol |
| [`src/fonts/`](src/fonts) | Schrift für Überschriften und Knöpfe: Barlow Condensed Bold, © The Barlow Project Authors, [SIL Open Font License 1.1](src/fonts/OFL.txt) – wird beim Bauen in die exe eingebettet |
| [`src/app.manifest`](src/app.manifest) | Admin-Rechte & DPI-Einstellungen |
| [`online/`](online) | Supabase-Setup für die Statistik und den Admin-Bereich |

---

<div align="center">

ToolBox von **notnixxus**

</div>

---

<sub>Design: <b>NX 2 – Midnight Violet</b>, das gemeinsame Design aller Apps von <a href="https://github.com/notnixxus">notnixxus</a>.</sub>
