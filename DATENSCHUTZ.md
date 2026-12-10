# Datenschutzhinweis – ToolBox

**Stand:** November 2026 (v4.8) · **Verantwortlich:** notnixxus (Ersteller der ToolBox)

## 1. Was bleibt auf deinem PC?

- **Benutzerkonto** (E-Mail-Adresse, Passwort-Hash, Sprache, Akzentfarbe): nur lokal in `%APPDATA%\ToolBox\`.
  Diese Daten werden **niemals** übertragen.
- Die Tools selbst (Virenscan, sfc, Netzwerk-Tools usw.) laufen ausschließlich lokal.
  Ausnahme: **„Öffentliche IP“** fragt den Dienst `api.ipify.org` ab, um deine öffentliche IP anzuzeigen.
- **Update-Prüfung (ab v4.5):** Beim Start und unter *Einstellungen → Updates* fragt die ToolBox bei
  `api.github.com` die neueste Version ab. Wenn du ein Update installierst, wird die `ToolBox.exe` von `github.com` geladen.
  Dabei werden keine Daten über dich oder dein Konto gesendet. GitHub sieht technisch bedingt deine IP-Adresse.

## 2. Anonyme Nutzungsstatistik (nur mit deiner Zustimmung)

Beim ersten Start fragt die ToolBox, ob sie eine anonyme Statistik senden darf.
Nur wenn du **„Ja“** wählst, werden folgende Daten übertragen:

| Daten | Zweck |
|---|---|
| zufällige Installations-ID (keine Verbindung zu deiner Person oder deinem Konto) | verschiedene Installationen zählen |
| **frei gewählter Benutzername** (ab v4.8, bei der Registrierung festgelegt; kein echter Name nötig) | Installationen im Admin-Raster unterscheiden |
| Programmversion, Windows-Version | sehen, welche Versionen genutzt werden |
| gewählte Sprache und Akzentfarbe | Statistik zu Einstellungen |
| welche Tools angeklickt werden (nur der Name des Tools) | beliebte Funktionen erkennen |
| Zeitpunkt des letzten Lebenszeichens (etwa jede Minute, solange die ToolBox läuft) | „gerade online“ anzeigen |
| Sitzungen: Zeitpunkt von Login und Logout, zufällige Sitzungs-ID, ob per „Anmeldung merken“ angemeldet, ob mit Administratorrechten gestartet, welche Tools in der Sitzung benutzt wurden | Übersicht der Nutzung (wann und wie lange die ToolBox benutzt wird) |

**Nicht** übertragen werden: E-Mail-Adresse, Passwort, PC-Name, Dateien und Ergebnisse der Tools. Der **Benutzername** wird ab v4.8 übertragen – er ist frei gewählt und muss kein echter Name sein; du kannst ihn unter *Einstellungen → Konto* jederzeit ändern.
Die Sitzungen sind nur über die zufällige Installations-ID zuzuordnen, nicht über dein Konto oder deine Person.

**Empfänger:** Die Daten werden bei [Supabase](https://supabase.com) gespeichert (Datenbank-Anbieter, Server in der EU).
Beim Senden sieht der Server technisch bedingt deine IP-Adresse. Die ToolBox speichert sie nicht in der Statistik.

**Widerruf:** jederzeit unter **Einstellungen → Statistik → AUS**. Danach wird nichts mehr gesendet.
Die zufällige ID liegt in `%APPDATA%\ToolBox\install.id`. Löschst du die Datei, bekommst du eine neue ID.

## 3. Kontakt

Fragen zum Datenschutz oder Wunsch auf Löschung der Statistikdaten deiner Installations-ID:
bitte über ein [Issue in diesem Repository](../../issues) melden. Dabei die ID aus `install.id` angeben.
