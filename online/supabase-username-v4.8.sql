-- =====================================================================
--  ToolBox v4.8  ::  Benutzername im Admin-Raster
--  Im Supabase "SQL Editor" einfügen und "Run" klicken.
--  Baut auf setup + v4.3 + v4.6 + v4.7 auf.
--
--  Neu: Bei der Registrierung wählt man einen Benutzernamen. Er wird
--  (nur wenn Statistik erlaubt ist) mitgesendet und erscheint im
--  Admin-Reiter und im Dashboard statt der kryptischen ID.
--  Alte App-Versionen laufen weiter (eigene 9-Parameter-Überladung).
-- =====================================================================

alter table public.installs add column if not exists name text;
alter table public.sessions add column if not exists name text;

-- ---------- session_start mit Benutzername (neue Überladung) ----------
create or replace function public.session_start(
  p_id uuid, p_session uuid, p_version text, p_os text, p_lang int, p_theme int,
  p_auto boolean, p_admin boolean, p_name text)
returns void
language plpgsql security definer set search_path = public
as $$
declare v_name text := clean_text(p_name, 24);
begin
  if (select count(*) from sessions where install_id = p_id and started_at > now() - interval '1 minute') >= 10 then
    return;
  end if;

  insert into installs (id, version, os, lang, theme, name)
  values (p_id, clean_text(p_version, 20), clean_text(p_os, 60),
          least(greatest(coalesce(p_lang, 0), 0), 1), least(greatest(coalesce(p_theme, 0), 0), 9), v_name)
  on conflict (id) do update set name = coalesce(v_name, installs.name);

  insert into sessions (id, install_id, version, os, lang, theme, auto_login, is_admin, name)
  values (p_session, p_id, clean_text(p_version, 20), clean_text(p_os, 60),
          least(greatest(coalesce(p_lang, 0), 0), 1), least(greatest(coalesce(p_theme, 0), 0), 9),
          coalesce(p_auto, false), coalesce(p_admin, false), v_name)
  on conflict (id) do update set last_seen = now(), name = coalesce(v_name, sessions.name);
end $$;

-- ---------- Baustein neu: Statistik mit Name in "recent" ----------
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
      select coalesce(json_agg(json_build_object('id', left(t.id::text, 8), 'name', t.name, 'version', t.version,
                                                 'os', t.os, 'last_seen', t.last_seen) order by t.last_seen desc), '[]'::json)
      from (select * from installs order by last_seen desc limit 10) t)
  );
$$;

-- ---------- Baustein neu: Sitzungen mit Name ----------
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
               s.name,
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

-- ---------- Verwaltungs-Liste mit Name ----------
create or replace function public.get_access(p_key text)
returns json
language plpgsql security definer set search_path = public
as $$
begin
  perform check_dash_key(p_key);
  return (
    select coalesce(json_agg(json_build_object(
       'id', i.id, 'short', left(i.id::text, 8), 'name', i.name, 'version', i.version, 'os', i.os,
       'last_seen', i.last_seen, 'allowed', i.admin_allowed,
       'online', i.last_seen > now() - interval '2 minutes') order by (i.last_seen > now() - interval '2 minutes') desc, i.last_seen desc), '[]'::json)
    from (select * from installs order by last_seen desc limit 80) i);
end $$;

-- ---------- Namen sofort setzen (nach "Benutzername ändern") ----------
create or replace function public.set_user_name(p_install uuid, p_session uuid, p_name text)
returns void
language plpgsql security definer set search_path = public
as $$
declare v_name text := clean_text(p_name, 24);
begin
  update installs set name = coalesce(v_name, name) where id = p_install;
  update sessions set name = coalesce(v_name, name) where id = p_session;
end $$;

-- ---------- Rechte ----------
revoke all on function public.set_user_name(uuid, uuid, text) from public;
grant execute on function public.set_user_name(uuid, uuid, text) to anon, authenticated;
revoke all on function public.session_start(uuid, uuid, text, text, int, int, boolean, boolean, text) from public;
grant execute on function public.session_start(uuid, uuid, text, text, int, int, boolean, boolean, text) to anon, authenticated;
