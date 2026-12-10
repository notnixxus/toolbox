-- =====================================================================
--  ToolBox v4.9  ::  Datei-Teilen per QR-Code (Supabase Storage)
--  Im Supabase "SQL Editor" einfügen und "Run" klicken.
--
--  Legt einen öffentlichen Speicher-Eimer "share" an. Das Dashboard lädt
--  dort Dateien hoch und zeigt den Download-Link als QR-Code. Wer scannt,
--  lädt die Datei – ohne E-Mail.
--
--  Dateien im Eimer "share" sind öffentlich (wer den Link/QR hat, kann sie
--  laden). Pro Datei gilt ein Limit von 10 MB. Hochladen ist seit v6.2 nur
--  mit Dashboard-Passwort möglich – siehe supabase-security-v6.2.sql.
-- =====================================================================

insert into storage.buckets (id, name, public, file_size_limit)
values ('share', 'share', true, 10485760)   -- 10 MB je Datei
on conflict (id) do update set public = excluded.public, file_size_limit = excluded.file_size_limit;

-- Die Regeln (wer hochladen darf) stehen seit v6.2 in  supabase-security-v6.2.sql.
-- Die frühere Regel "jeder darf hochladen und auflisten" war unsicher und wird hier
-- NICHT mehr angelegt. Nach dieser Datei also immer auch v6.2 ausführen.
drop policy if exists "share_anon_insert" on storage.objects;
drop policy if exists "share_public_read" on storage.objects;
