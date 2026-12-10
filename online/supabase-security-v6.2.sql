-- =====================================================================
--  ToolBox v6.2  ::  "Datei teilen" abschalten (Handy-/Browser-Dashboard entfernt)
--  Im Supabase "SQL Editor" einfügen und "Run" klicken (einmalig).
--
--  Das Handy-/Browser-Dashboard gibt es nicht mehr – die ToolBox läuft nur
--  noch auf dem PC. Damit wird auch der Speicher-Eimer "share" nicht mehr
--  gebraucht. Bisher konnte dort JEDER mit dem öffentlichen Schlüssel
--  Dateien hochladen (dein Speicher als anonymer Datei-Host) und alle
--  geteilten Dateien auflisten und herunterladen.
--
--  Dieses Skript:
--   * entfernt alle Zugriffsregeln für den Eimer "share"
--     (niemand kann mehr hochladen, auflisten oder herunterladen),
--   * stellt den Eimer auf "privat",
--   * räumt die Ticket-Funktionen auf, falls sie schon angelegt wurden.
--
--  Statistik und Admin-Reiter der ToolBox sind davon NICHT betroffen.
--
--  Danach optional: Supabase -> Storage -> Eimer "share" -> "..." ->
--  "Delete bucket" (löscht die alten Dateien endgültig).
-- =====================================================================

-- Zugriffsregeln entfernen (alte offene und die Ticket-Regeln)
drop policy if exists "share_anon_insert"   on storage.objects;
drop policy if exists "share_public_read"   on storage.objects;
drop policy if exists "share_ticket_insert" on storage.objects;
drop policy if exists "share_ticket_read"   on storage.objects;

-- Eimer privat stellen: auch bekannte Links/QR-Codes funktionieren danach nicht mehr
update storage.buckets set public = false where id = 'share';

-- Ticket-Funktionen und -Tabelle entfernen (falls vorhanden)
drop function if exists public.share_ticket(text);
drop function if exists public.share_ticket_ok(text);
drop table if exists public.share_tickets;
