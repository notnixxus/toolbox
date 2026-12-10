-- =====================================================================
--  ToolBox v6.2  ::  Sicherheits-Update für "Datei teilen"
--  Im Supabase "SQL Editor" einfügen und "Run" klicken (einmalig).
--
--  Problem bisher: Der öffentliche Schlüssel steht in der App und im
--  Dashboard. Damit konnte JEDER Dateien in den Eimer "share" hochladen
--  (dein Speicher als anonymer Datei-Host) und ALLE geteilten Dateien
--  auflisten und herunterladen.
--
--  Jetzt:
--   * Hochladen nur noch mit Dashboard-Passwort: Das Dashboard holt sich
--     vorher ein Ticket, das 10 Minuten gilt, und lädt in den Ordner
--     share/<ticket>/ hoch.
--   * Auflisten ist nicht mehr möglich. Wer einen Link / QR-Code bekommen
--     hat, kann die Datei weiterhin herunterladen (öffentlicher Eimer).
--
--  Danach die neue index.html (Dashboard v6.2) bei Netlify hochladen.
-- =====================================================================

-- Tickets (nur der Server sieht diese Tabelle)
create table if not exists public.share_tickets (
  id         uuid primary key default gen_random_uuid(),
  created_at timestamptz not null default now()
);
alter table public.share_tickets enable row level security;
revoke all on public.share_tickets from anon, authenticated;

-- Ticket holen – nur mit richtigem Dashboard-Passwort
create or replace function public.share_ticket(p_key text)
returns uuid
language plpgsql security definer set search_path = public
as $$
declare v_id uuid;
begin
  perform check_dash_key(p_key);
  delete from share_tickets where created_at < now() - interval '1 day';
  insert into share_tickets default values returning id into v_id;
  return v_id;
end $$;

-- Für die Speicher-Regel: Ist der Ordnername ein frisches Ticket?
create or replace function public.share_ticket_ok(p_folder text)
returns boolean
language sql security definer set search_path = public stable
as $$
  select exists (select 1 from share_tickets
                 where id::text = p_folder and created_at > now() - interval '10 minutes');
$$;

revoke all on function public.share_ticket(text)    from public, anon, authenticated;
revoke all on function public.share_ticket_ok(text) from public, anon, authenticated;
grant execute on function public.share_ticket(text)    to anon, authenticated;
grant execute on function public.share_ticket_ok(text) to anon, authenticated;

-- Alte, zu offene Regeln entfernen
drop policy if exists "share_anon_insert" on storage.objects;
drop policy if exists "share_public_read" on storage.objects;

-- Hochladen nur nach  share/<gültiges ticket>/<datei>
drop policy if exists "share_ticket_insert" on storage.objects;
create policy "share_ticket_insert" on storage.objects
  for insert to anon, authenticated
  with check (bucket_id = 'share' and public.share_ticket_ok((storage.foldername(name))[1]));

-- Lesen über die Schnittstelle nur innerhalb eines frischen Tickets (braucht der Upload selbst).
-- Der normale Download-Link funktioniert unabhängig davon, weil der Eimer öffentlich ist.
drop policy if exists "share_ticket_read" on storage.objects;
create policy "share_ticket_read" on storage.objects
  for select to anon, authenticated
  using (bucket_id = 'share' and public.share_ticket_ok((storage.foldername(name))[1]));

-- Alte geteilte Dateien löschen (optional): Supabase -> Storage -> share -> Dateien markieren -> Delete
