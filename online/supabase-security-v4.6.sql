-- =====================================================================
--  ToolBox v4.6  ::  Sicherheits-Update (Server-Härtung)
--  Im Supabase "SQL Editor" einfügen und "Run" klicken.
--  Ändert KEINE Signaturen -> ältere ToolBox-Versionen (v4.3-4.5)
--  funktionieren weiter. Nur die Funktionen innen werden sicherer.
--
--  Was das bringt:
--   * Eingaben werden geprüft/begrenzt (kein Müll, keine Steuerzeichen)
--   * Schutz gegen Spam (zu viele Tool-/Sitzungs-Einträge pro Minute)
--   * Brute-Force auf das Dashboard-Passwort wird ausgebremst (0,4 s Verzögerung)
--  Was es NICHT kann: verhindern, dass jemand mit dem öffentlichen Key
--  überhaupt Daten sendet (der Key muss in der App stehen). Es begrenzt
--  nur Menge und Wirkung. Harte Begrenzung pro IP macht Supabase selbst
--  (Project Settings -> API / Rate Limits) bzw. eine Edge Function.
-- =====================================================================

-- ---------- Hilfs-Index gegen Spam-Prüfung ----------
create index if not exists tool_events_install_time_idx on public.tool_events (install_id, created_at);

-- ---------- Text säubern (Steuerzeichen raus, Länge begrenzen) ----------
create or replace function public.clean_text(p text, p_len int)
returns text
language sql immutable
as $$
  select nullif(left(regexp_replace(coalesce(p, ''), '[^[:print:]]', '', 'g'), p_len), '');
$$;

-- ---------- Passwort prüfen (gemeinsam, mit Bremse) ----------
-- Verzögert bei Fehlversuchen und protokolliert sie. Das echte Schutzschild
-- bleibt das 20-stellige Zufallspasswort; das hier erschwert nur Raten.
create or replace function public.check_dash_key(p_key text)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  if not exists (select 1 from dashboard_config where key = 'dashboard_key' and value = p_key) then
    perform pg_sleep(0.4);   -- bremst automatisiertes Durchprobieren aus (läuft vor dem Fehler)
    raise exception 'invalid dashboard key' using errcode = '28000';
  end if;
end $$;

-- =====================================================================
--  Funktionen neu – gleiche Signatur, innen gehärtet
-- =====================================================================

-- ---------- Lebenszeichen ----------
create or replace function public.heartbeat(
  p_id uuid, p_version text, p_os text, p_lang int, p_theme int, p_start boolean)
returns integer
language plpgsql security definer set search_path = public
as $$
declare
  v_online integer;
  v_last   timestamptz;
  v_inc    integer;
begin
  select last_seen into v_last from installs where id = p_id;
  -- Start nur zählen, wenn seit dem letzten Lebenszeichen >=40 s vergangen sind
  -- (verhindert hochgespammte "launches").
  v_inc := case when p_start and (v_last is null or v_last < now() - interval '40 seconds') then 1 else 0 end;

  insert into installs (id, version, os, lang, theme, launches)
  values (p_id, clean_text(p_version, 20), clean_text(p_os, 60),
          least(greatest(coalesce(p_lang, 0), 0), 1), least(greatest(coalesce(p_theme, 0), 0), 9), v_inc)
  on conflict (id) do update
    set last_seen = now(),
        version   = clean_text(p_version, 20),
        os        = clean_text(p_os, 60),
        lang      = least(greatest(coalesce(p_lang, 0), 0), 1),
        theme     = least(greatest(coalesce(p_theme, 0), 0), 9),
        launches  = installs.launches + v_inc;

  insert into activity (install_id) values (p_id) on conflict do nothing;

  select count(*) into v_online from installs where last_seen > now() - interval '2 minutes';
  return v_online;
end $$;

-- ---------- Tool-Nutzung (ohne Sitzung) ----------
create or replace function public.track_tool(p_id uuid, p_tool text)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  if not exists (select 1 from installs where id = p_id) then return; end if;
  -- Spam-Schutz: höchstens 30 Einträge je Installation pro Minute.
  if (select count(*) from tool_events where install_id = p_id and created_at > now() - interval '1 minute') >= 30 then
    return;
  end if;
  insert into tool_events (install_id, tool) values (p_id, clean_text(p_tool, 40));
end $$;

-- ---------- Tool-Nutzung (mit Sitzung) ----------
create or replace function public.track_tool_s(p_id uuid, p_tool text, p_session uuid)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  if not exists (select 1 from installs where id = p_id) then return; end if;
  if (select count(*) from tool_events where install_id = p_id and created_at > now() - interval '1 minute') >= 30 then
    return;
  end if;
  insert into tool_events (install_id, tool, session_id) values (p_id, clean_text(p_tool, 40), p_session);
end $$;

-- ---------- Sitzung beginnt ----------
create or replace function public.session_start(
  p_id uuid, p_session uuid, p_version text, p_os text, p_lang int, p_theme int, p_auto boolean, p_admin boolean)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  -- Spam-Schutz: höchstens 10 neue Sitzungen je Installation pro Minute.
  if (select count(*) from sessions where install_id = p_id and started_at > now() - interval '1 minute') >= 10 then
    return;
  end if;

  insert into installs (id, version, os, lang, theme)
  values (p_id, clean_text(p_version, 20), clean_text(p_os, 60),
          least(greatest(coalesce(p_lang, 0), 0), 1), least(greatest(coalesce(p_theme, 0), 0), 9))
  on conflict (id) do nothing;

  insert into sessions (id, install_id, version, os, lang, theme, auto_login, is_admin)
  values (p_session, p_id, clean_text(p_version, 20), clean_text(p_os, 60),
          least(greatest(coalesce(p_lang, 0), 0), 1), least(greatest(coalesce(p_theme, 0), 0), 9),
          coalesce(p_auto, false), coalesce(p_admin, false))
  on conflict (id) do update set last_seen = now();
end $$;

-- ---------- Lebenszeichen der Sitzung ----------
create or replace function public.session_ping(p_session uuid, p_lang int, p_theme int)
returns void
language plpgsql security definer set search_path = public
as $$
begin
  update sessions
     set last_seen = now(),
         lang = least(greatest(coalesce(p_lang, 0), 0), 1),
         theme = least(greatest(coalesce(p_theme, 0), 0), 9)
   where id = p_session and ended_at is null;
end $$;

-- ---------- Statistik fürs Dashboard (jetzt über check_dash_key) ----------
create or replace function public.get_stats(p_key text)
returns json
language plpgsql security definer set search_path = public
as $$
declare
  v_today date := (now() at time zone 'Europe/Berlin')::date;
begin
  perform check_dash_key(p_key);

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

-- ---------- Admin-Übersicht (jetzt über check_dash_key) ----------
create or replace function public.get_sessions(p_key text, p_days int)
returns json
language plpgsql security definer set search_path = public
as $$
declare
  v_days  int  := greatest(1, least(coalesce(p_days, 7), 90));
  v_today date := (now() at time zone 'Europe/Berlin')::date;
begin
  perform check_dash_key(p_key);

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

-- ---------- Rechte: check_dash_key bleibt serverintern ----------
revoke all on function public.check_dash_key(text) from public, anon, authenticated;
revoke all on function public.clean_text(text, int)  from public, anon, authenticated;

-- (Die öffentlichen Funktionen behalten ihre bestehenden Grants aus setup.sql.)

-- =====================================================================
--  Optional: alte Fake-/Müll-Daten aufräumen (erst prüfen, dann Kommentar entfernen)
-- =====================================================================
-- Installationen ohne jede Aktivität und ohne Sitzung, älter als 1 Tag:
-- delete from installs i
--   where i.first_seen < now() - interval '1 day'
--     and not exists (select 1 from sessions s where s.install_id = i.id)
--     and not exists (select 1 from tool_events e where e.install_id = i.id);
