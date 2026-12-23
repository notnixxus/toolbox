# Security – ToolBox

An honest assessment of what can and cannot be protected in this app.
In short: **your server, your data and your admin password are protected.
Nobody can stop the EXE on other people's PCs from being changed ("modded") –
no client app can, and it isn't necessary, because a modder only affects their
own PC.**

## What is NOT possible (a technical limit, not laziness)

- **Making the EXE impossible to mod.** `ToolBox.exe` runs on other people's
  computers. Anyone can open, read and change it with standard tools (dnSpy,
  ILSpy). Obfuscation only makes that harder, it doesn't prevent it. The source
  code is public on GitHub anyway. **A modder only harms their own installation.**
- **Keeping the public Supabase key secret.** It has to be in the app so it can
  send statistics. It is deliberately a *publishable* key. Security comes from
  the server rules (below), not from hiding it.
- **Stopping anyone at all from sending data with the key.** All that is
  possible is limiting the **amount and effect** (see server hardening).

## What IS protected

### Admin area (in the program)
- The **Admin** section is **hidden from everyone by default**. The operator opens it with **Ctrl+Shift+A** + the **admin password** and, under "Manage access", chooses per user who may see it (new users: off).
- Unlocked users only see **anonymous** numbers (no emails, no names). Access is tied to the random installation ID; **managing** access (on/off) always requires the admin password.
- The password is **not** in the code. It is checked on the Supabase server.
- After unlocking, it is stored encrypted with **Windows DPAPI**
  (`%APPDATA%\ToolBox\admin.key`). It can be read **only** by the same Windows
  account on the **same** PC. If someone copies the file, it is useless on another PC.
- Wrong or expired password → the admin area locks itself again automatically.

### The program itself (since v6.2)
- **Updates only from the right place:** the ToolBox looks for updates at `github.com/notnixxus/toolbox`
  (new GitHub name) and only accepts download links from exactly this repo. The new EXE is downloaded
  to a folder that only administrators can write to, and installed without a `.cmd` file. So no other
  program can swap it on the way.
- **No planted programs:** PowerShell, Device Manager, Services etc. are always started with their
  full path from `System32`, and Windows DLLs are only loaded from `System32`. A file with the same
  name in the download folder next to the ToolBox is therefore never run with admin rights.
- **Browser without admin rights:** web pages and the battery report open through the signed-in
  user's Explorer, not with the ToolBox's admin rights.
- **File and folder names** are safely escaped for PowerShell, including typographic quotes (’).
  A crafted file name cannot inject commands.

### PC only – no phone/browser dashboard (since v6.2)
- The former web dashboard (Netlify) and "share file" via QR code have been **removed**. The ToolBox
  only runs on the PC; the numbers are shown in the admin area inside the program.
- `supabase-security-v6.2.sql` closes the old "share" storage. Until then, anyone with the public key
  could upload files there and list all shared files.

### Statistics data (Supabase)
- **Row Level Security** on all tables, **no** direct read/write access with the
  public key. Only the checked functions are allowed.
- Functions run as `security definer` with a **fixed `search_path`**
  (prevents slipping in your own functions).
- The **admin password** is 20 random characters. That is the real protection of
  the admin numbers. In addition, the server slows down wrong attempts by 0.4 s
  (`supabase-security-v4.6.sql`), which makes automated guessing unattractive.

### Run the server SQL once in the SQL editor
`supabase-security-v4.6.sql` (hardening) **and** `supabase-admin-access-v4.7.sql` (per-user access).

Hardening (`supabase-security-v4.6.sql`):
- **Inputs are limited:** language/color to valid values, version/OS in length
  and character set (no control characters) – against junk and trick data.
- **Spam protection:** at most 30 tool entries and 10 new sessions per
  installation per minute; "launches" can't be inflated.
- **Brute-force throttling** on the admin password (0.4 s per failed attempt).

## What you should still do
- **Protect the old GitHub name:** ToolBox versions up to 6.1 still look for updates at
  `github.com/notanom4ly/toolbox`. As long as GitHub redirects from there, they get the update to
  6.2 (which then uses the new name). If a stranger registered the old name, they could push a fake
  update to these old versions. So: in a few weeks, once everyone has updated, create a free GitHub
  organization named `notanom4ly`. Then nobody can take it over.
- **Per-IP rate limiting** belongs at the server/network level. In Supabase:
  *Project Settings → API*, or an Edge Function / WAF in front. SQL alone can't
  do it, because the IP isn't reliably available inside the database function.
- **Keep the admin password secret** and, if in doubt, set a new one in the
  `dashboard_config` table (this invalidates all admin unlocks).
- **Remove old web leftovers:** in Supabase under *Storage*, delete the `share` bucket and – if it
  still exists – delete the old dashboard site on Netlify (*Site configuration → Delete site*).
- For junk data: the commented-out cleanup statement at the end of the security SQL.

## What is deliberately left open (and harmless)
- Someone can send **anonymous** fake statistics with the public key. Result:
  possibly inflated numbers – **no** access to real data, **no** other PC
  affected. The rate limits above keep this small.
