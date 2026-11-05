-- =====================================================================
--  ToolBox v4.7  ::  Admin-Freischaltung pro Nutzer (Schalter)
--  Im Supabase "SQL Editor" einfügen und "Run" klicken.
--  Baut auf supabase-setup.sql + v4.3 + v4.6 auf.
--
--  Idee:
--   * Jede Installation hat einen Schalter "admin_allowed" (Standard AUS).
--   * Nur wen DU freischaltest, sieht den Admin-Reiter im Programm und
--     darf die (anonymen) Zahlen sehen – ganz ohne Passwort auf seiner Seite.
--   * DU verwaltest die Schalter mit dem Dashboard-Passwort (im Programm
--     unter "Zugriff verwalten" oder über neue Funktionen hier).
--   * Neue Nutzer stehen automatisch auf AUS.
-- =====================================================================

-- ---------- Schalter-Spalte ----------
alter table public.installs add column if not exists admin_allowed boolean not null default false;

-- =====================================================================
--  Interne Bausteine (nur serverintern aufrufbar, kein Grant an anon)
--  Eine Quelle für die Zahlen -> get_stats / get_sessions / get_admin
--  liefern garantiert dasselbe.
-- =====================================================================
create or replace function public.stats_json()
returns json
language sql security definer set search_path = public stable
as $$
  select json_build_object(
    'server_time',  now(),
    'online',       (select count(*) from installs where last_seen > now() - interval '2 minutes'),
    'installs',     (select count(*) from installs),
    'new_today',    (select count(*) from installs where (first_seen at time zone 'Europe/Berlin')::date = (now() at time zone 'Europe/Berlin')::date),
    'active_today', (select count(*) from activity where day = (now() at time zone 'Europe/Berlin')::date),
    'active_7d',    (select count(distinct install_id) from activity where day > (now() at time zone 'Europe/Berlin')::date - 7),
    'active_30d',   (select count(distinct install_id) from activity where day > (now() at time zone 'Europe/Berlin')::date - 30),
    'launches',     (select coalesce(sum(launches), 0) from installs),
    'tool_uses_30d',(select count(*) from tool_events where created_at > now() - interval '30 days'),
    'daily', (
      select coalesce(json_agg(json_build_object('day', g.d::date, 'users', coalesce(a.c, 0)) order by g.d), '[]'::json)
      from generate_series((now() at time zone 'Europe/Berlin')::date - 13, (now() at time zone 'Europe/Berlin')::date, interval '1 day') as g(d)
      left join (select day, count(*) as c from activity where day > (now() at time zone 'Europe/Berlin')::date - 14 group by day) a on a.day = g.d::date),
    'tools', (
      select coalesce(json_agg(json_build_object('name', t.tool, 'count', t.c) order by t.c desc), '[]'::json)
      from (select tool, count(*) as c from tool_events where created_at > now() - interval '30 days'
            group by tool order by c desc limit 12) t),
    'versions', (
      select coalesce(json_agg(json_build_object('name', t.v, 'count', t.c) order by t.c desc), '[]'::json)
      from (select coalesce(version, '?') as v, count(*) as c from installs group by 1) t),
    'langs', (
      select coalesce(json_agg(json_build_object('name', t.l, 'count', t.c) order by t.c desc), '[]'::json)
      from (select coalesce(lang, 0) as l, count(*) as c from installs group by 1) t),
    'themes', (
      select coalesce(json_agg(json_build_object('name', t.th, 'count', t.c) order by t.c desc), '[]'::json)
      from (select coalesce(theme, 0) as th, count(*) as c from installs group by 1) t),
    'recent', (
      select coalesce(json_agg(json_build_object('id', left(t.id::text, 8), 'version', t.version,
                                                 'os', t.os, 'last_seen', t.last_seen) order by t.last_seen desc), '[]'::json)
      from (select * from installs order by last_seen desc limit 10) t)
  );
$$;

create or replace function public.sessions_json(p_days int)
returns json
language sql security definer set search_path = public stable
as $$
  select json_build_object(
    'now',         now(),
    'online',      (select count(*) from sessions where ended_at is null and last_seen > now() - interval '2 minutes'),
    'today',       (select count(*) from sessions where (started_at at time zone 'Europe/Berlin')::date = (now() at time zone 'Europe/Berlin')::date),
    'in_range',    (select count(*) from sessions where started_at > now() - make_interval(days => greatest(1, least(coalesce(p_days,7),90)))),
    'avg_minutes', (select coalesce(round(avg(extract(epoch from (coalesce(ended_at, last_seen) - started_at)) / 60)::numeric, 1), 0)
                    from sessions where started_at > now() - make_interval(days => greatest(1, least(coalesce(p_days,7),90)))),
    'sessions', (
      select coalesce(json_agg(row_to_json(t) order by t.started_at desc), '[]'::json)
      from (
        select left(s.id::text, 8) as id,
               left(s.install_id::text, 8) as install,
               s.started_at, s.last_seen, s.ended_at,
               s.version, s.os, s.lang, s.theme, s.auto_login, s.is_admin,
               case when s.ended_at is not null then 'ended'
                    when s.last_seen > now() - interval '2 minutes' then 'online'
                    else 'lost' end as status,
               (select count(*) from tool_events e where e.session_id = s.id) as tool_count,
               (select coalesce(json_agg(json_build_object('name', x.tool, 'count', x.c) order by x.c desc), '[]'::json)
                  from (select tool, count(*) as c from tool_events e
                        where e.session_id = s.id group by tool order by c desc limit 6) x) as tools
        from sessions s
        where s.started_at > now() - make_interval(days => greatest(1, least(coalesce(p_days,7),90)))
        order by s.started_at desc limit 300
      ) t)
  );
$$;

-- ---------- get_stats / get_sessions nutzen jetzt die Bausteine ----------
create or replace function public.get_stats(p_key text)
returns json language plpgsql security definer set search_path = public
as $$ begin perform check_dash_key(p_key); return stats_json(); end $$;

create or replace function public.get_sessions(p_key text, p_days int)
returns json language plpgsql security definer set search_path = public
as $$ begin perform check_dash_key(p_key); return sessions_json(p_days); end $$;

-- =====================================================================
--  Neue Funktionen für die Freischaltung
-- =====================================================================

-- ---------- Client fragt: darf ICH den Admin-Reiter sehen? ----------
-- Nur die eigene Installations-ID nötig, kein Passwort. Gibt nur true/false.
create or replace function public.admin_status(p_install uuid)
returns boolean
language sql security definer set search_path = public stable
as $$
  select coalesce((select admin_allowed from installs where id = p_install), false);
$$;

-- ---------- Freigeschalteter Client holt die Zahlen (ohne Passwort) ----------
-- Erlaubt nur, wenn diese Installation freigeschaltet ist. Daten sind anonym.
create or replace function public.get_admin(p_install uuid)
returns json
language plpgsql security definer set search_path = public
as $$
begin
  if not coalesce((select admin_allowed from installs where id = p_install), false) then
    raise exception 'admin not allowed' using errcode = '28000';
  end if;
  return json_build_object('stats', stats_json(), 'sessions', sessions_json(7));
end $$;

-- ---------- DU: Liste zum Verwalten (Passwort nötig) ----------
create or replace function public.get_access(p_key text)
returns json
language plpgsql security definer set search_path = public
as $$
begin
  perform check_dash_key(p_key);
  return (
    select coalesce(json_agg(json_build_object(
       'id', i.id, 'short', left(i.id::text, 8), 'version', i.version, 'os', i.os,
       'last_seen', i.last_seen, 'allowed', i.admin_allowed,
       'online', i.last_seen > now() - interval '2 minutes') order by (i.last_seen > now() - interval '2 minutes') desc, i.last_seen desc), '[]'::json)
    from (select * from installs order by last_seen desc limit 80) i);
end $$;

-- ---------- DU: Schalter setzen (Passwort nötig) ----------
create or replace function public.set_admin_allowed(p_key text, p_install uuid, p_allowed boolean)
returns boolean
language plpgsql security definer set search_path = public
as $$
begin
  perform check_dash_key(p_key);
  update installs set admin_allowed = coalesce(p_allowed, false) where id = p_install;
  return coalesce(p_allowed, false);
end $$;

-- =====================================================================
--  Rechte
-- =====================================================================
-- Interne Bausteine bleiben privat:
revoke all on function public.stats_json()        from public, anon, authenticated;
revoke all on function public.sessions_json(int)  from public, anon, authenticated;
-- Öffentlich aufrufbar (Schutz steckt in der Funktion selbst):
revoke all on function public.admin_status(uuid)              from public;
revoke all on function public.get_admin(uuid)                 from public;
revoke all on function public.get_access(text)                from public;
revoke all on function public.set_admin_allowed(text, uuid, boolean) from public;
grant execute on function public.admin_status(uuid)              to anon, authenticated;
grant execute on function public.get_admin(uuid)                 to anon, authenticated;
grant execute on function public.get_access(text)                to anon, authenticated;
grant execute on function public.set_admin_allowed(text, uuid, boolean) to anon, authenticated;
