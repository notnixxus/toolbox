## 📱 Handy-/Web-Dashboard (passend zur PC-App v4.9)

Dies ist die **Web-Version** zum Ansehen der Statistik und zum Freischalten von Nutzern — **kein Programm**, sondern eine Webseite für Handy und PC.

### Enthalten
- Live-Statistik, Admin-Sitzungen, Freischaltung pro Nutzer
- Reiter **TOOLS**: öffentliche IP, Geräte-Info, Passwort-Generator, QR-Code
- **Datei → QR**: Datei vom Handy wählen → Upload → QR-Code. Wer scannt, lädt die Datei (ohne E-Mail). Dafür einmal `online/supabase-share-v4.9.sql` in Supabase ausführen.
- Handytauglich (Sitzungen als Karten), als Startbildschirm-App installierbar

### So nutzt du es
1. **index.html** unten unter *Assets* herunterladen.
2. Bei einem Webhoster (z. B. **Netlify Drop**, https://app.netlify.com/drop) hochladen → du bekommst eine Adresse.
3. Adresse öffnen, Supabase-Daten + Dashboard-Passwort eingeben, fertig. Auf dem Handy: „Zum Startbildschirm hinzufügen".

> Hinweis: Supabase Storage liefert HTML als Text aus — nimm einen echten Webhoster wie Netlify.

Die **PC-App (ToolBox.exe)** gibt es separat im Release **v4.9**.
