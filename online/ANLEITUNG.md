# ToolBox-Statistik einrichten – Anleitung

Damit siehst du im **Admin-Reiter der ToolBox**, **wie viele Leute die ToolBox heruntergeladen haben**,
**wie viele gerade online sind**, aktive Nutzer, die letzten Sitzungen und die beliebtesten Tools.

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
   Das ist dein **Admin-Passwort** für den Admin-Reiter in der ToolBox – nicht weitergeben.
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
Eingaben, bremst Spam und erschwert das Erraten des Admin-Passworts. Ältere
ToolBox-Versionen laufen weiter. Details: **SICHERHEIT.md**.

## 4c. Admin-Freischaltung pro Nutzer (ab v4.7)

Führe **`supabase-admin-access-v4.7.sql`** im SQL-Editor aus. Danach kannst du im
Programm (Reiter **ADMIN** → **Zugriff verwalten**) pro Nutzer festlegen, wer den
Admin-Reiter sehen darf. Neue Nutzer stehen auf AUS.

## 4d. Benutzername im Admin-Raster (ab v4.8)

Führe **`supabase-username-v4.8.sql`** aus. Danach wählt man bei der Registrierung
einen Benutzernamen, der im Admin-Reiter statt der ID erscheint.

## 4e. Altes „Datei teilen“ abschalten (ab v6.2, wichtig)

Das frühere Handy-/Browser-Dashboard gibt es nicht mehr – die ToolBox läuft nur noch auf dem PC.
Führe **`supabase-security-v6.2.sql`** im SQL-Editor aus. Es schließt den Speicher „share“, in den
bisher jeder mit dem öffentlichen Schlüssel Dateien hochladen konnte. Danach kannst du in Supabase
unter **Storage** den Eimer `share` löschen und – falls vorhanden – deine alte Seite bei Netlify
löschen (**Site configuration → Delete site**).

## 5. Zahlen ansehen

In der ToolBox **Strg+Umschalt+A** drücken und dein Admin-Passwort eingeben. Der Reiter **ADMIN**
zeigt dann die Zahlen; mit **Aktualisieren** holst du die neuesten.

---

### Was zählt als was?

| Anzeige | Bedeutung |
|---|---|
| Gerade online | ToolBox-Fenster, die sich in den letzten 2 Minuten gemeldet haben (jede laufende ToolBox meldet sich jede Minute) |
| Downloads | wie oft die `ToolBox.exe` aus deinen GitHub-Releases heruntergeladen wurde |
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
