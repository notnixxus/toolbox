<div align="center">

# `> TOOLBOX_`

**System-Werkzeugkasten für Windows im Hacker-Look**
Auto-Clicker · Mausbeweger · Virenscan · Systemreparatur · Netzwerk-Tools · Live-Monitor

[![Download](https://img.shields.io/badge/DOWNLOAD-ToolBox.exe-e6162d?style=for-the-badge&logo=windows&logoColor=white)](../../releases/latest/download/ToolBox.exe)
&nbsp;
![Windows 10/11](https://img.shields.io/badge/Windows-10%20%2F%2011-1a1a1f?style=for-the-badge&logo=windows)
![Version](https://img.shields.io/github/v/release/notnixxus/toolbox?style=for-the-badge&color=1a1a1f&label=Version)

*by **notnixxus***

</div>

---

## ⬇️ Download

1. **[ToolBox.exe herunterladen](../../releases/latest/download/ToolBox.exe)** (oder unter [Releases](../../releases))
2. Doppelklick, keine Installation nötig
3. Windows fragt nach **Administratorrechten**, denn die brauchen `sfc`, `DISM` und das Löschen von `C:\Windows\Temp`

> **Windows SmartScreen-Warnung?** Die EXE ist nicht digital signiert. Klicke auf
> **„Weitere Informationen“ → „Trotzdem ausführen“**. Der komplette Quellcode liegt in diesem Repo in [`src/`](src).

**Voraussetzungen:** Windows 10 oder 11. Das benötigte .NET Framework 4.8 ist dort bereits vorinstalliert.

---

## 🧰 Funktionen

> **Design „Prüfstand" (neu in v6.0):** Die ToolBox sieht aus wie ein Messgerät auf der Werkbank – kühles Graphit, DIN-Schrift (Bahnschrift) für alles, was du liest, Consolas für Maschinen-Ausgaben, und jede Fläche mit einer abgeschrägten Ecke.
>
> - **Titelleiste** mit eigener Fenstersteuerung und einer **Live-Signalkurve deiner CPU-Last**. Startest du ein Tool, läuft ein Impuls durch die Kurve.
> - **Kategorien als Reiter oben**, jeweils mit Symbol. Die Ziffer am Reiter ist das Tastenkürzel: **Strg+1 … Strg+9 / Strg+0**.
> - **Statusleiste** unten mit Live-Werten (online, CPU, RAM) und Admin-LED, darüber das **Terminal** mit dem Protokoll.
> - Seitenwechsel als **Raster-Scan**, Status per **LED**, neue Terminal-Zeilen werden getippt. Abschaltbar unter *Einstellungen → Animationen*.

### `[01]` Externe Tools
| Tool | Beschreibung |
|---|---|
| **Mausbeweger** | Bewegt den Mauszeiger in festen Abständen (Standard: 15 s), z. B. damit der PC nicht in den Ruhemodus geht. Zufällige Position oder kleine Bewegung. **Hotkey F8** |
| **Auto-Clicker** | Vollwertiger Auto-Clicker im Stil von OP Auto Clicker: Intervall in **Stunden/Minuten/Sekunden/Millisekunden**, linke/mittlere/rechte Taste, Einfach- oder Doppelklick, **Wiederholung** (feste Anzahl oder bis gestoppt) und **Zielposition** (aktueller Mauszeiger oder fester Punkt per „Punkt wählen"). **Hotkey F7** zum Starten/Stoppen |

### `[02]` Sicherheit
| Tool | Was es macht |
|---|---|
| Programme aktualisieren | `winget upgrade --all`: aktualisiert alle installierten Programme |
| Virenscan schnell / vollständig | Microsoft Defender, aktualisiert vorher die Virendefinitionen |
| Defender-Status | Ist der Schutz aktiv? Welche Bedrohungen wurden gefunden? |
| Systemdateien prüfen | `sfc /scannow`: repariert beschädigte Windows-Dateien |
| Windows-Abbild reparieren | `DISM /RestoreHealth` |
| Firewall-Status | Firewall für alle Netzwerktypen an? |
| Temporäre Dateien löschen | leert `%temp%` und `C:\Windows\Temp`, mit Rückfrage |
| **Komplett-Check** | Update → Scan → DISM → sfc → Temp, nacheinander in einem Fenster |

### `[03]` Netzwerk
**Geräte im Netzwerk** *(neu in v6.1)*: zeigt alle Geräte, die gerade mit deinem WLAN/LAN verbunden sind – mit IP-Adresse, Name, MAC-Adresse und Hinweis (Router, dieser PC, Handy/Tablet mit privater MAC). Durchsucht nur dein eigenes Netz und ändert nichts.

IP-Konfiguration · Öffentliche IP · Ping-Test · Traceroute · Aktive Verbindungen (welches Programm mit wem) · WLAN-Profile · DNS-Cache leeren · Netzwerk zurücksetzen

### `[04]` System
**Live-Monitor** für CPU, RAM, Laufwerk C: und Uptime · Systeminfo · Installierte Programme · Autostart · Akkubericht · Datenträgerbereinigung · Papierkorb leeren · Task-Manager · Geräte-Manager · Dienste

### `[05]` Optimierung
| Tool | Was es macht |
|---|---|
| **Chris Titus WinUtil** | startet [WinUtil](https://github.com/ChrisTitusTech/winutil) (`irm https://christitus.com/win \| iex`): Programme installieren, Bloatware & Telemetrie entfernen, Tweaks, Updates. Mit Sicherheitsabfrage. |
| Wiederherstellungspunkt | sichert den Systemzustand, **vor Optimierungen empfohlen** |
| Systemwiederherstellung | zu einem Wiederherstellungspunkt zurückkehren |
| Ultimative Leistung | aktiviert den versteckten Energieplan für maximale Leistung |
| Energieoptionen · Visuelle Effekte | Windows-Einstellungen für Energie und Animationen |
| Laufwerk optimieren | TRIM (SSD) bzw. Defragmentierung (HDD) |
| Update-Cache leeren | hilft bei hängenden Windows-Updates |

> WinUtil ist ein Tool eines Drittanbieters (Chris Titus Tech). Es wird bei jedem Start aus dem Internet geladen und kann Windows tiefgreifend verändern.

### `[07]` Dateien *(neu)*
| Tool | Funktion |
|---|---|
| **Datei-Hash** | MD5/SHA1/SHA256 einer Datei berechnen (Downloads prüfen) |
| **Doppelte Dateien** | identische Dateien in einem Ordner finden und zeigen, wie viel Platz frei würde (löscht nichts selbst) |
| **Sicher löschen** | Datei mit Zufallsdaten überschreiben und endgültig löschen (auf SSDs, USB-Sticks und in OneDrive nicht 100 % sicher) |

### `[08]` Privatsphäre *(neu)*
| Tool | Funktion |
|---|---|
| **Telemetrie aus** | Windows-Datensammlung reduzieren (DiagTrack aus) |
| **Spuren löschen** | Temp, Prefetch, zuletzt verwendet, Zwischenablage leeren |
| **Werbe-ID aus** | Werbe-ID des Kontos deaktivieren |
| **Bildschirm sperren** | PC sofort sperren |

### `[06]` Maus & Tastatur Sperre
| **Tastatur-Sperre** | sperrt alle Tasteneingaben zum Reinigen der Tastatur (Maus bleibt aktiv). Entsperren per Mausklick, automatischer Zeit oder `Strg+Alt+Entf`. |
| **Maus-Sperre** | sperrt die Maus zum Reinigen (Tastatur bleibt aktiv). Entsperren per `Strg+Umschalt+M`, Zeit oder `Strg+Alt+Entf`. |

> Auch neu in bestehenden Kategorien: WLAN-Passwörter, DNS auf Cloudflare, Speedtest (Netzwerk) · offene Ports, letzte Fehler, hosts-Datei (Sicherheit) · große Dateien, Windows-Schlüssel, Umgebungsvariablen (System) · Autostart verwalten, RAM freigeben (Optimierung).

### `[09]` Einstellungen
- **Lokales Konto** mit E-Mail und Passwort, *Anmeldung merken*, Passwort ändern und zurücksetzen per Wiederherstellungscode
- **Sprache:** Deutsch / English
- **6 Designfarben:** Blutrot, Matrix, Cyber-Blau, Neon-Lila, Amber, Eis
- **Anonyme Statistik** an- und ausschalten
- **Start-Animation** *(neu in v5.2)*: Beim Öffnen erscheint zuerst ein CMD-Fenster mit animiertem ASCII-Schriftzug „TOOLBOX", Boot-Zeilen und Ladebalken in deiner Designfarbe – danach „beliebige Taste zum Fortfahren". Eine Taste während der Animation überspringt sie. Abschaltbar unter *Einstellungen → Start-Animation* oder per Startparameter `/nointro`.
- **Updates** *(neu in v4.5)*: Die ToolBox prüft beim Start, ob auf GitHub eine neue Version liegt, und zeigt oben **▲ UPDATE VERFÜGBAR**. Unter *Einstellungen → Updates* lädt **INSTALLIEREN** die neue `ToolBox.exe`, ersetzt die alte und startet neu. Ein Klick reicht.

Jede Aktion zeigt in der Kachel, **was sie bewirkt**. Fährst du mit der Maus darüber, siehst du den genauen Befehl. Befehle laufen sichtbar in einem eigenen Terminal-Fenster. Alles, was etwas löscht oder zurücksetzt, fragt vorher nach.

---

## 🔐 Konto & Datenschutz

- Das **Konto ist rein lokal**. Es liegt in `%APPDATA%\ToolBox\accounts.dat` auf deinem PC, das Passwort nur als sicherer Hash (PBKDF2-SHA256 mit Salt).
- **☑ Anmeldung merken:** Beim nächsten Start wirst du automatisch angemeldet. Das Anmelde-Token ist mit Windows-DPAPI verschlüsselt und funktioniert nur mit deinem Windows-Benutzer. „Abmelden“ löscht es wieder.
- **Passwort vergessen?** Bei der Registrierung bekommst du einen **Wiederherstellungscode** (z. B. `K7QM-3XPA-9RTW-HD2C`). Damit setzt du auf dem Login-Bildschirm unter *„Passwort vergessen?“* ein neues Passwort. Unter *Einstellungen → Konto* kannst du dein Passwort ändern oder einen neuen Code erstellen.
- **Anonyme Nutzungsstatistik:** Beim ersten Start fragt die ToolBox, ob sie senden darf. Gesendet werden nur eine zufällige Installations-ID, Programm- und Windows-Version, Sprache und Design sowie welche Tools benutzt werden. **Keine E-Mail, kein Passwort, keine Dateien.** Jederzeit abschaltbar unter Einstellungen.
- **Update-Prüfung:** Beim Start fragt die ToolBox bei GitHub nach der neuesten Version. Dabei wird nichts über dich gesendet.
  Details: **[DATENSCHUTZ.md](DATENSCHUTZ.md)**
- **Admin-Reiter** *(ab v4.7)*: Der Reiter **[07] ADMIN** zeigt Live-Zahlen, Sitzungen und Top-Tools direkt im Programm. Er ist **standardmäßig für niemanden sichtbar**. Als Betreiber öffnest du ihn mit **Strg+Umschalt+A** und dem **Dashboard-Passwort** und schaltest dort unter **„Zugriff verwalten"** gezielt einzelne Nutzer frei – auch solche, die gerade online sind. Nur diese sehen den Reiter dann (ohne Passwort). Das Passwort steht **nicht** im Code; es wird auf dem Server geprüft und per Windows-DPAPI nur für diesen PC verschlüsselt gespeichert.

---

## 🛡️ Sicherheit

Ehrliche Einordnung in **[SICHERHEIT.md](SICHERHEIT.md)**. Kurz:

- **Geschützt:** dein Server, deine Daten und dein Admin-Passwort (Row Level Security, feste `search_path`, 20-stelliges Zufallspasswort, Brute-Force-Bremse, Eingabe- und Spam-Limits).
- **Nicht möglich (bei jeder Client-App so):** die EXE auf fremden PCs vor „Modden" schützen oder den öffentlichen Supabase-Key verstecken. Ein Modder betrifft nur seinen eigenen PC, nicht deinen Server.
- **Server härten:** einmal **[`online/supabase-security-v4.6.sql`](online/supabase-security-v4.6.sql)** und **[`online/supabase-admin-access-v4.7.sql`](online/supabase-admin-access-v4.7.sql)** und **[`online/supabase-username-v4.8.sql`](online/supabase-username-v4.8.sql)** und **[`online/supabase-security-v6.2.sql`](online/supabase-security-v6.2.sql)** (Datei teilen nur mit Passwort) im Supabase SQL-Editor ausführen.

---

## ⚠️ Hinweis

Benutze den Auto-Clicker und den Mausbeweger verantwortungsvoll. In vielen Online-Spielen und auf manchen Plattformen sind solche Tools laut Nutzungsbedingungen verboten. Die Nutzung der ToolBox erfolgt auf eigene Verantwortung.

---

## 🛠️ Selbst bauen

Es wird nur der C#-Compiler gebraucht, der in Windows schon enthalten ist. Visual Studio ist nicht nötig.

```bash
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

Danach liegt `ToolBox.exe` im Hauptordner.

| Pfad | Inhalt |
|---|---|
| [`src/ToolBox.cs`](src/ToolBox.cs) | kompletter Quellcode (WinForms, C#) |
| [`src/build.ps1`](src/build.ps1) | Build-Skript inkl. Icon-Erzeugung |
| [`src/app.manifest`](src/app.manifest) | Admin-Rechte & DPI-Einstellungen |
| [`online/`](online) | Supabase-Setup und Live-Dashboard (Statistik + Admin-Übersicht der Sitzungen) |

---

<div align="center">

**ersteller :: notnixxus**

</div>
