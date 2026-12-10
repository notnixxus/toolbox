-- =====================================================================
--  ToolBox  ::  Online-Statistik (Supabase)
--  Einmal im Supabase-Dashboard unter  "SQL Editor" -> "New query"
--  komplett einfügen und auf "Run" klicken.
--
--  WICHTIG: Unten bei  dashboard_key  ein eigenes geheimes Passwort
--  eintragen (dein Admin-Passwort). Nur damit kann der Admin-Reiter
--  der ToolBox die Zahlen lesen.
-- =====================================================================

-- ---------- Tabellen ----------
create table if not exists public.installs (
  id          uuid primary key,                       -- zufällige, anonyme Installations-ID
  first_seen  timestamptz not null default now(),
  last_seen   timestamptz not null default now(),
  version     text,
  os          text,
  lang        smallint,
  theme       smallint,
  launches    integer not null default 0
);
create index if not exists installs_last_seen_idx on public.installs (last_seen);

create table if not exists public.activity (               -- ein Eintrag pro Installation und Tag
  install_id  uuid not null references public.installs (id) on delete cascade,
  day         date not null default ((now() at time zone 'Europe/Berlin')::date),
  primary key (install_id, day)
);
create index if not exists activity_day_idx on public.activity (day);

create table if not exists public.tool_events (            -- welches Tool wurde benutzt
  id          bigint generated always as identity primary key,
  install_id  uuid not null references public.installs (id) on delete cascade,
  tool        text not null,
  created_at  timestamptz not null default now()
);
create index if not exists tool_events_created_idx on public.tool_events (created_at);

create table if not exists public.dashboard_config (
  key   text primary key,
  value text not null
);

-- ---------- Zugriff sperren ----------
-- RLS ohne Policies = mit dem öffentlichen Schlüssel kann niemand die Tabellen
-- direkt lesen oder ändern. Erlaubt sind nur die Funktionen weiter unten.
alter table public.installs         enable row level security;
alter table public.activity         enable row level security;
alter table public.tool_events      enable row level security;
alter table public.dashboard_config enable row level security;
revoke all on public.installs, public.activity, public.tool_events, public.dashboard_config from anon, authenticated;

-- ---------- Admin-Passwort (HIER ÄNDERN!) ----------
insert into public.dashboard_config (key, value)
values ('dashboard_key', 'HIER-EIGENES-GEHEIMES-PASSWORT')
on conflict (key) do update set value = excluded.value;

-- ---------- Funktion: Lebenszeichen der App (jede Minute) ----------
-- Gibt die Anzahl der gerade aktiven Nutzer zurück (letzte 2 Minuten).
create or replace function public.heartbeat(
  p_id uuid, p_version text, p_os text, p_lang int, p_theme int, p_start boolean)
returns integer
language plpgsql security definer set search_path = public
as $$
declare v_online integer;
begin
  insert into installs (id, version, os, lang, theme, launches)
  values (p_id, left(p_version, 20), left(p_os, 60), p_lang, p_theme, case when p_start then 1 else 0 end)
  on conflict (id) do update
    set last_seen = now(),
        version   = excluded.version,
        os        = excluded.os,
        lang      = excluded.lang,
        theme     = excluded.theme,
        launches  = installs.launches + case when p_start then 1 else 0 end;

  insert into activity (install_id) values (p_id) on conflict do nothing;

  select count(*) into v_online from installs where last_seen > now() - interval '2 minutes';
  return v_online;
end $$;

-- ---------- Funktion: Tool wurde benutzt ----------
create or replace function public.track_tool(p_id uuid, p_tool text)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  if exists (select 1 from installs where id = p_id) then
    insert into tool_events (install_id, tool) values (p_id, left(p_tool, 40));
  end if;
end $$;

-- ---------- Funktion: Statistik fürs Dashboard (nur mit Passwort) ----------
create or replace function public.get_stats(p_key text)
returns json
language plpgsql security definer set search_path = public
as $$
declare
  v_today date := (now() at time zone 'Europe/Berlin')::date;
begin
  if not exists (select 1 from dashboard_config where key = 'dashboard_key' and value = p_key) then
    raise exception 'invalid dashboard key' using errcode = '28000';
  end if;

  return json_build_object(
    'server_time',  now(),
    'online',       (select count(*) from installs where last_seen > now() - interval '2 minutes'),
    'installs',     (select count(*) from installs),
    'new_today',    (select count(*) from installs where (first_seen at time zone 'Europe/Berlin')::date = v_today),
    'active_today', (select count(*) from activity where day = v_today),
    'active_7d',    (select count(distinct install_id) from activity where day > v_today - 7),
    'active_30d',   (select count(distinct install_id) from activity where day > v_today - 30),
    'launches',     (select coalesce(sum(launches), 0) from installs),
    'tool_uses_30d',(select count(*) from tool_events where created_at > now() - interval '30 days'),
    'daily', (
      select coalesce(json_agg(json_build_object('day', g.d::date, 'users', coalesce(a.c, 0)) order by g.d), '[]'::json)
      from generate_series(v_today - 13, v_today, interval '1 day') as g(d)
      left join (select day, count(*) as c from activity where day > v_today - 14 group by day) a on a.day = g.d::date),
    'tools', (
      select coalesce(json_agg(json_build_object('name', t.tool, 'count', t.c) order by t.c desc), '[]'::json)
      from (select tool, count(*) as c from tool_events
            where created_at > now() - interval '30 days'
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
end $$;

-- ---------- Rechte: nur die drei Funktionen sind öffentlich aufrufbar ----------
revoke all on function public.heartbeat(uuid, text, text, int, int, boolean) from public;
revoke all on function public.track_tool(uuid, text) from public;
revoke all on function public.get_stats(text) from public;
grant execute on function public.heartbeat(uuid, text, text, int, int, boolean) to anon, authenticated;
grant execute on function public.track_tool(uuid, text) to anon, authenticated;
grant execute on function public.get_stats(text) to anon, authenticated;


-- =====================================================================
--  ToolBox v4.3  ::  Update für die Admin-Übersicht (Sitzungen)
--  Nur nötig, wenn supabase-setup.sql schon früher ausgeführt wurde.
--  Im Supabase "SQL Editor" einfügen und "Run" klicken.
--  Alles bleibt anonym: keine E-Mail, kein Benutzername.
-- =====================================================================

create table if not exists public.sessions (
  id          uuid primary key,                -- zufällige Sitzungs-ID (pro Login)
  install_id  uuid not null references public.installs (id) on delete cascade,
  started_at  timestamptz not null default now(),
  last_seen   timestamptz not null default now(),
  ended_at    timestamptz,                     -- gesetzt bei Abmelden / Schließen
  version     text,
  os          text,
  lang        smallint,
  theme       smallint,
  auto_login  boolean not null default false,  -- per "Anmeldung merken" angemeldet
  is_admin    boolean not null default false   -- ToolBox lief mit Administratorrechten
);
create index if not exists sessions_started_idx on public.sessions (started_at);
alter table public.sessions enable row level security;
revoke all on public.sessions from anon, authenticated;

alter table public.tool_events add column if not exists session_id uuid;
create index if not exists tool_events_session_idx on public.tool_events (session_id);

-- ---------- Sitzung beginnt (Login) ----------
create or replace function public.session_start(
  p_id uuid, p_session uuid, p_version text, p_os text, p_lang int, p_theme int, p_auto boolean, p_admin boolean)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  insert into installs (id, version, os, lang, theme)
  values (p_id, left(p_version, 20), left(p_os, 60), p_lang, p_theme)
  on conflict (id) do nothing;

  insert into sessions (id, install_id, version, os, lang, theme, auto_login, is_admin)
  values (p_session, p_id, left(p_version, 20), left(p_os, 60), p_lang, p_theme,
          coalesce(p_auto, false), coalesce(p_admin, false))
  on conflict (id) do update set last_seen = now();
end $$;

-- ---------- Lebenszeichen der Sitzung (jede Minute) ----------
create or replace function public.session_ping(p_session uuid, p_lang int, p_theme int)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  update sessions set last_seen = now(), lang = p_lang, theme = p_theme
  where id = p_session and ended_at is null;
end $$;

-- ---------- Sitzung endet (Abmelden / Programm schließen) ----------
create or replace function public.session_end(p_session uuid)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  update sessions set ended_at = now(), last_seen = now()
  where id = p_session and ended_at is null;
end $$;

-- ---------- Tool-Nutzung mit Sitzung ----------
create or replace function public.track_tool_s(p_id uuid, p_tool text, p_session uuid)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  if exists (select 1 from installs where id = p_id) then
    insert into tool_events (install_id, tool, session_id) values (p_id, left(p_tool, 40), p_session);
  end if;
end $$;

-- ---------- Admin-Übersicht (nur mit Dashboard-Passwort) ----------
create or replace function public.get_sessions(p_key text, p_days int)
returns json
language plpgsql security definer set search_path = public
as $$
declare
  v_days  int  := greatest(1, least(coalesce(p_days, 7), 90));
  v_today date := (now() at time zone 'Europe/Berlin')::date;
begin
  if not exists (select 1 from dashboard_config where key = 'dashboard_key' and value = p_key) then
    raise exception 'invalid dashboard key' using errcode = '28000';
  end if;

  return json_build_object(
    'now',         now(),
    'online',      (select count(*) from sessions where ended_at is null and last_seen > now() - interval '2 minutes'),
    'today',       (select count(*) from sessions where (started_at at time zone 'Europe/Berlin')::date = v_today),
    'in_range',    (select count(*) from sessions where started_at > now() - make_interval(days => v_days)),
    'avg_minutes', (select coalesce(round(avg(extract(epoch from (coalesce(ended_at, last_seen) - started_at)) / 60)::numeric, 1), 0)
                    from sessions where started_at > now() - make_interval(days => v_days)),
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
        where s.started_at > now() - make_interval(days => v_days)
        order by s.started_at desc
        limit 300
      ) t)
  );
end $$;

-- ---------- Rechte ----------
revoke all on function public.session_start(uuid, uuid, text, text, int, int, boolean, boolean) from public;
revoke all on function public.session_ping(uuid, int, int) from public;
revoke all on function public.session_end(uuid) from public;
revoke all on function public.track_tool_s(uuid, text, uuid) from public;
revoke all on function public.get_sessions(text, int) from public;
grant execute on function public.session_start(uuid, uuid, text, text, int, int, boolean, boolean) to anon, authenticated;
grant execute on function public.session_ping(uuid, int, int) to anon, authenticated;
grant execute on function public.session_end(uuid) to anon, authenticated;
grant execute on function public.track_tool_s(uuid, text, uuid) to anon, authenticated;
grant execute on function public.get_sessions(text, int) to anon, authenticated;
