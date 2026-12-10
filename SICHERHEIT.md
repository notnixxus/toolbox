# Sicherheit – ToolBox

Ehrliche Einordnung, was bei dieser App geschützt werden kann und was nicht.
Kurzfassung: **Dein Server, deine Daten und dein Admin-Passwort sind geschützt.
Die EXE auf fremden PCs kann niemand vor Veränderung („Modden") bewahren – das
geht bei keiner Client-App und ist auch nicht nötig, weil ein Modder nur seinen
eigenen PC betrifft.**

## Was NICHT möglich ist (technische Grenze, keine Faulheit)

- **EXE un-moddbar machen.** Die `ToolBox.exe` läuft auf fremden Rechnern. Jeder
  kann sie mit Standard-Werkzeugen (dnSpy, ILSpy) öffnen, lesen und verändern.
  Obfuskation erschwert das nur, verhindert es nicht. Der Quellcode ist ohnehin
  öffentlich auf GitHub. **Ein Modder schadet nur seiner eigenen Installation.**
- **Den öffentlichen Supabase-Key geheim halten.** Er muss in der App stehen,
  damit sie Statistik senden kann. Es ist bewusst ein *publishable* Key. Die
  Sicherheit kommt aus den Server-Regeln (unten), nicht aus dem Verstecken.
- **Verhindern, dass überhaupt jemand mit dem Key Daten schickt.** Möglich ist
  nur, **Menge und Wirkung** zu begrenzen (siehe Server-Härtung).

## Was geschützt IST

### Admin-Bereich (im Programm)
- Der Bereich **Admin** ist **standardmäßig für niemanden sichtbar**. Der Betreiber öffnet ihn mit **Strg+Umschalt+A** + **Admin-Passwort** und schaltet unter „Zugriff verwalten" pro Nutzer frei, wer ihn sehen darf (neue Nutzer: AUS).
- Freigeschaltete Nutzer sehen nur **anonyme** Zahlen (keine E-Mails, keine Namen). Die Freigabe hängt an der zufälligen Installations-ID; das **Verwalten** der Freigaben (an/aus) verlangt immer das Admin-Passwort.
- Das Passwort steht **nicht** im Code. Es wird auf dem Supabase-Server geprüft.
- Nach dem Freischalten wird es mit **Windows-DPAPI** verschlüsselt gespeichert
  (`%APPDATA%\ToolBox\admin.key`). Lesbar **nur** mit demselben Windows-Konto auf
  **demselben** PC. Kopiert jemand die Datei, ist sie auf einem anderen PC wertlos.
- Falsches/abgelaufenes Passwort → der Admin-Bereich sperrt sich automatisch wieder.

### Programm selbst (ab v6.2)
- **Updates nur vom richtigen Ort:** Die ToolBox sucht Updates unter `github.com/notnixxus/toolbox`
  (neuer GitHub-Name) und akzeptiert nur Download-Links aus genau diesem Repo. Die neue EXE wird in
  einen Ordner geladen, in den nur Administratoren schreiben dürfen, und ohne `.cmd`-Datei
  installiert. Damit kann kein anderes Programm sie unterwegs austauschen.
- **Keine untergeschobenen Programme:** PowerShell, Geräte-Manager, Dienste & Co. werden immer mit
  vollem Pfad aus `System32` gestartet, Windows-DLLs nur aus `System32` geladen. Eine gleichnamige
  Datei im Download-Ordner neben der ToolBox wird also nie mit Adminrechten ausgeführt.
- **Browser ohne Adminrechte:** Webseiten und der Akkubericht öffnen über den Explorer des
  angemeldeten Nutzers, nicht mit den Adminrechten der ToolBox.
- **Datei- und Ordnernamen** werden für PowerShell sicher maskiert, auch typografische
  Anführungszeichen (’). Ein präparierter Dateiname kann so keine Befehle einschleusen.

### Nur noch PC – kein Handy-/Browser-Dashboard (ab v6.2)
- Das frühere Web-Dashboard (Netlify) und „Datei teilen“ per QR-Code sind **entfernt**. Die ToolBox
  läuft nur noch auf dem PC; die Zahlen zeigt der Admin-Bereich im Programm.
- `supabase-security-v6.2.sql` schließt den alten Speicher „share“. Über ihn konnte bisher jeder mit
  dem öffentlichen Schlüssel Dateien hochladen und alle geteilten Dateien auflisten.

### Statistik-Daten (Supabase)
- **Row Level Security** auf allen Tabellen, **kein** direkter Lese-/Schreibzugriff
  mit dem öffentlichen Key. Erlaubt sind nur die geprüften Funktionen.
- Funktionen laufen als `security definer` mit **festem `search_path`**
  (verhindert das Unterschieben eigener Funktionen).
- **Admin-Passwort** ist 20 Zeichen zufällig. Das ist der eigentliche Schutz
  der Admin-Zahlen. Zusätzlich bremst der Server falsche Versuche um 0,4 s aus
  (`supabase-security-v4.6.sql`), was automatisiertes Durchprobieren unattraktiv macht.

### Server-SQL einmal im SQL-Editor ausführen
`supabase-security-v4.6.sql` (Härtung) **und** `supabase-admin-access-v4.7.sql` (Freischaltung pro Nutzer).

Härtung (`supabase-security-v4.6.sql`):
- **Eingaben werden begrenzt:** Sprache/Akzentfarbe auf gültige Werte, Version/OS in
  Länge und Zeichensatz (keine Steuerzeichen) – gegen Müll- und Trick-Daten.
- **Spam-Schutz:** höchstens 30 Tool-Einträge und 10 neue Sitzungen je
  Installation und Minute; „launches" lassen sich nicht hochzählen.
- **Brute-Force-Bremse** auf das Admin-Passwort (0,4 s pro Fehlversuch).

## Was du noch tun solltest
- **Alten GitHub-Namen schützen:** ToolBox-Versionen bis 6.1 suchen Updates noch unter
  `github.com/notanom4ly/toolbox`. Solange GitHub von dort weiterleitet, bekommen sie das Update
  auf 6.2 (das danach den neuen Namen nutzt). Würde ein Fremder den alten Namen registrieren, könnte
  er diesen alten Versionen ein falsches Update unterschieben. Deshalb: v6.2 zügig veröffentlichen
  und in ein paar Wochen, wenn alle aktualisiert haben, eine kostenlose GitHub-Organisation mit dem
  Namen `notanom4ly` anlegen. Dann kann ihn niemand mehr übernehmen.
- **Pro-IP-Ratenbegrenzung** gehört auf die Server-/Netzwerkebene. In Supabase:
  *Project Settings → API* bzw. eine Edge Function / WAF davor. SQL allein kann
  das nicht, weil die IP in der Datenbank-Funktion nicht zuverlässig vorliegt.
- **Admin-Passwort geheim halten** und bei Verdacht in der Tabelle
  `dashboard_config` neu setzen (alle Admin-Freischaltungen werden damit ungültig).
- **Alte Web-Reste entfernen:** in Supabase unter *Storage* den Eimer `share` löschen und – falls
  vorhanden – die alte Dashboard-Seite bei Netlify löschen (*Site configuration → Delete site*).
- Bei Datenmüll: das auskommentierte Aufräum-Statement am Ende der Security-SQL.

## Was bewusst offen bleibt (und harmlos ist)
- Jemand kann mit dem öffentlichen Key **anonyme** Fake-Statistik senden. Folge:
  evtl. zu hohe Zahlen – **kein** Zugriff auf echte Daten, **kein** fremder PC
  betroffen. Die Mengen-Limits oben halten das klein.
