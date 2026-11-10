-- =====================================================================
--  ToolBox v4.9  ::  Datei-Teilen per QR-Code (Supabase Storage)
--  Im Supabase "SQL Editor" einfügen und "Run" klicken.
--
--  Legt einen öffentlichen Speicher-Eimer "share" an. Das Dashboard lädt
--  dort Dateien hoch und zeigt den Download-Link als QR-Code. Wer scannt,
--  lädt die Datei – ohne E-Mail.
--
--  WICHTIG / ehrlich: Dateien im Eimer "share" sind ÖFFENTLICH (wer den
--  Link/QR hat, kann sie laden) und das Hochladen ist mit dem öffentlichen
--  Schlüssel möglich. Pro Datei gilt ein Limit von 10 MB. Zum Abschalten
--  einfach die beiden Policies unten löschen oder den Eimer entfernen.
-- =====================================================================

insert into storage.buckets (id, name, public, file_size_limit)
values ('share', 'share', true, 10485760)   -- 10 MB je Datei
on conflict (id) do update set public = excluded.public, file_size_limit = excluded.file_size_limit;

-- Hochladen erlauben (anonym, nur in den Eimer "share")
drop policy if exists "share_anon_insert" on storage.objects;
create policy "share_anon_insert" on storage.objects
  for insert to anon, authenticated
  with check (bucket_id = 'share');

-- Öffentliches Lesen (für den Download-Link)
drop policy if exists "share_public_read" on storage.objects;
create policy "share_public_read" on storage.objects
  for select to anon, authenticated
  using (bucket_id = 'share');

-- -------- Optional: alte geteilte Dateien aufräumen (manuell) --------
-- delete from storage.objects where bucket_id = 'share' and created_at < now() - interval '30 days';
