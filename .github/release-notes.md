## ⬇️ ToolBox.exe herunterladen — siehe **Assets** unten.

### Neu in v6.2 — Sicherheit & Feinschliff

**Sicherheit**
- Updates kommen nur noch vom GitHub-Namen **notnixxus/toolbox** und werden in einen geschützten Ordner geladen, bevor sie installiert werden
- Windows-Programme (Task-Manager, PowerShell, Geräte-Manager …) werden immer direkt aus dem Windows-Ordner gestartet – eine gleichnamige Datei im Download-Ordner kann nichts mehr ausrichten
- Webseiten und Windows-Einstellungen öffnen sich ohne Admin-Rechte
- Dateinamen mit besonderen Anführungszeichen können keine Befehle mehr einschleusen
- **Handy-/Browser-Dashboard entfernt** – die ToolBox läuft nur noch auf dem PC, die Zahlen zeigt der Admin-Reiter. Einmal `online/supabase-security-v6.2.sql` in Supabase ausführen: Das schließt den alten Speicher für „Datei teilen“, in den bisher jeder hochladen konnte

**Repariert**
- **Doppelte Dateien**: funktioniert jetzt auch bei Ordnern mit `[ ]` im Namen, zeigt den Fortschritt, überspringt leere Dateien und OneDrive-Dateien, die nur in der Cloud liegen, und zeigt am Ende, wie viel Platz frei werden kann
- **Maus- & Tastatursperre**: `Strg+Alt+Entf` hebt die Sperre jetzt wirklich auf
- **Mausbeweger**: hält den PC jetzt zuverlässig wach (kein Ruhemodus, kein „abwesend")
- robuster: **WLAN-Passwörter**, **DNS: Cloudflare**, **Programme aktualisieren** (Hinweis, wenn winget fehlt), **Sicher löschen**, **Akkubericht**, **Datei-Hash**
- **Update-Installation**: keine Probleme mehr mit Umlauten im Benutzernamen
- **Einstellungen → Konto**: der Anfang von Werten wie „Boss" oder „fehlt!" wurde verdeckt
- Englische Oberfläche: alle Meldungen in den Fenstern jetzt auch auf Englisch

**Texte**
- Beschreibungen mehrerer Kacheln genauer und verständlicher – z. B. *Sicher löschen* (Hinweis zu SSDs/OneDrive), *Windows-Schlüssel* (liest den Schlüssel aus dem BIOS), *Visuelle Effekte* (öffnet die Windows-Einstellung)

### Seit v6.1
- Neue Kachel **„Geräte im Netzwerk"**: zeigt alle Geräte in deinem WLAN/LAN mit IP-Adresse, Name und MAC-Adresse

### Seit v6.0
- Komplett neues Design „Prüfstand" (Graphit, DIN-Schrift, Live-CPU-Kurve, Strg+1…0 für die Kategorien)

> **SmartScreen?** „Weitere Informationen" → „Trotzdem ausführen". Nicht signiert, Quellcode in `src/`.
