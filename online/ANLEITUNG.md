# ToolBox online schalten – Anleitung

Damit siehst du **wie viele Leute die ToolBox heruntergeladen haben**, **wie viele gerade online sind**,
aktive Nutzer pro Tag, beliebteste Tools, Versionen usw.

Es werden **nur anonyme Daten** gesendet: eine zufällige Installations-ID, Programm- und Windows-Version,
Sprache, Design und welche Tools benutzt werden. **Keine E-Mail, kein Passwort, keine Dateien.**
Beim ersten Start fragt die ToolBox jeden Nutzer, ob er das erlaubt (abschaltbar unter Einstellungen).

---

## 1. Supabase-Projekt anlegen (kostenlos)

1. Auf **https://supabase.com** ein Konto erstellen und **New project** klicken.
2. Namen eingeben (z. B. `toolbox`), ein Datenbank-Passwort festlegen, Region **Frankfurt (eu-central-1)** wählen.
3. Warten, bis das Projekt bereit ist (ca. 1–2 Minuten).

## 2. Datenbank einrichten

1. Datei **`supabase-setup.sql`** (in diesem Ordner) mit einem Editor öffnen.
2. Die Zeile mit `HIER-EIGENES-GEHEIMES-PASSWORT` suchen und dort ein **eigenes geheimes Passwort** eintragen.
   Das ist das Passwort für dein Dashboard – nicht weitergeben.
3. In Supabase links auf **SQL Editor** → **New query**, den kompletten Inhalt einfügen und **Run** klicken.
   Es sollte „Success. No rows returned“ erscheinen.

## 3. Zugangsdaten in die ToolBox eintragen

In Supabase: **Project Settings → API** (bzw. **API Keys**). Dort brauchst du:

- **Project URL** – z. B. `https://abcdefghijkl.supabase.co`
- **anon / publishable key** – der *öffentliche* Schlüssel (beginnt mit `eyJ...` oder `sb_publishable_...`)

> ⚠️ Niemals den **service_role** / **secret** Key verwenden – der hat volle Rechte!

Dann in `src/ToolBox.cs` ganz oben in der Klasse `Telemetry` eintragen:

```csharp
public const string SUPABASE_URL = "https://abcdefghijkl.supabase.co";
public const string SUPABASE_KEY = "eyJhbGciOi...";
```

…und die EXE neu bauen:

```bash
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

(Oder schick Claude einfach URL + anon key, dann wird das für dich erledigt.)

## 4. Downloads zählen (GitHub Releases)

1. Auf **https://github.com** ein Repository anlegen, z. B. `toolbox`.
2. Rechts auf **Releases → Create a new release**, Version z. B. `v4.1`, und die **ToolBox.exe** als Datei anhängen.
3. Den Link zum Release teilen – GitHub zählt jeden Download automatisch.

## 4b. Sicherheits-Update (empfohlen)

Führe zusätzlich **`supabase-security-v4.6.sql`** im SQL-Editor aus. Das begrenzt
Eingaben, bremst Spam und erschwert das Erraten des Dashboard-Passworts. Ältere
ToolBox-Versionen laufen weiter. Details: **SICHERHEIT.md**.

## 4c. Admin-Freischaltung pro Nutzer (ab v4.7)

Führe **`supabase-admin-access-v4.7.sql`** im SQL-Editor aus. Danach kannst du im
Programm (Reiter **ADMIN** → **Zugriff verwalten**) pro Nutzer festlegen, wer den
Admin-Reiter sehen darf. Neue Nutzer stehen auf AUS.

## 4d. Benutzername im Admin-Raster (ab v4.8)

Führe **`supabase-username-v4.8.sql`** aus. Danach wählt man bei der Registrierung
einen Benutzernamen, der im Admin-Reiter und im Dashboard statt der ID erscheint.

## 5. Dashboard öffnen

1. **`dashboard.html`** im Browser öffnen (Doppelklick).
2. Project URL, anon key, dein Dashboard-Passwort und (optional) das GitHub-Repo eintragen, z. B. `deinname/toolbox`.
3. **Verbinden** – die Zahlen aktualisieren sich alle 15 Sekunden.

Mit **Demo ansehen** kannst du dir das Dashboard schon vorher mit Beispieldaten anschauen.

## 6. Handy-Version online stellen – automatisch (empfohlen)

Damit du **nie wieder manuell eine Datei hochladen** musst, verbindest du Netlify **einmalig**
mit deiner GitHub-Repo. Danach wird die Handy-Version bei **jeder Änderung automatisch** aktualisiert.

**Einmalige Einrichtung (ca. 2 Minuten):**

1. Auf **https://app.netlify.com** anmelden (GitHub-Login geht am schnellsten).
2. **Add new site → Import an existing project → GitHub** wählen.
3. Netlify fragt nach Zugriff → bei privater Repo **nur `toolbox`** freigeben.
4. Die Repo **`toolbox`** auswählen. Build-Einstellungen **nicht ändern** – die Datei
   **`netlify.toml`** im Projekt macht schon alles richtig (Branch `main`).
5. Auf **Deploy** klicken. Fertig – du bekommst eine Adresse wie `https://dein-name.netlify.app`.

**Ab jetzt gilt:** Sobald sich die Handy-Version ändert und der Stand auf GitHub landet,
baut Netlify die Seite **von selbst** neu. Kein Umbenennen, kein Drag & Drop mehr.

> Tipp: Unter **Site configuration → Change site name** kannst du dir eine schönere
> Adresse geben, z. B. `toolbox-handy.netlify.app`.

**Alternative (ganz ohne Netlify-Konto-Verknüpfung):** Die fertige Datei liegt bei jedem
Dashboard-Release automatisch bereit – GitHub → **Releases** → `dashboard-…` →
**index.html** herunterladen und bei deinem Hoster ablegen.

---

### Was zählt als was?

| Anzeige | Bedeutung |
|---|---|
| Gerade online | ToolBox-Fenster, die sich in den letzten 2 Minuten gemeldet haben (jede laufende ToolBox meldet sich jede Minute) |
| Downloads | Summe aller Downloads deiner GitHub-Releases |
| Installationen | verschiedene PCs, auf denen die ToolBox mit erlaubter Statistik gestartet wurde |
| Aktiv heute / 7 Tage | verschiedene PCs, die an dem Tag / in den 7 Tagen benutzt wurden |
| Programmstarts | wie oft die ToolBox insgesamt gestartet wurde |
| Beliebteste Tools | welche Kacheln / Tools in den letzten 30 Tagen angeklickt wurden |

### Hinweise

- Nutzer, die der Statistik **nicht zustimmen**, werden nicht gezählt – „Installationen“ ist deshalb meist kleiner als „Downloads“.
- Der öffentliche Schlüssel steckt in der EXE und kann ausgelesen werden. Damit kann man aber **nur** die drei
  Funktionen aufrufen (Lebenszeichen, Tool-Nutzung, Statistik mit Passwort) – die Tabellen selbst sind gesperrt.
  Theoretisch könnte jemand gefälschte „Lebenszeichen“ schicken und die Zahlen aufblähen.
- Wenn du die ToolBox öffentlich verteilst, solltest du eine kurze **Datenschutzerklärung** beilegen
  (welche anonymen Daten gesendet werden und an wen: Supabase, Server in Frankfurt).
