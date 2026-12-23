<img src=".github/logo.png" width="56" align="right" alt="">

# ToolBox

A small Windows program I put together so I don't have to dig through ten different menus every
time I want to scan for viruses, fix Windows, check my network or keep my PC from going to sleep.
It's one exe, you don't install anything.

**[Download the latest ToolBox.exe](../../releases/latest/download/ToolBox.exe)** (older versions are under [Releases](../../releases))

Runs on Windows 10 and 11. It asks for admin rights when it starts, because things like `sfc`,
`DISM` and cleaning `C:\Windows\Temp` don't work without them.

The exe isn't signed, so Windows SmartScreen will probably complain the first time. Click
"More info" and then "Run anyway". If you don't trust it, the whole source is in [`src/`](src)
and you can build it yourself (see below).

The app is in English and German, you can switch under Settings.

## What's in it

The sections are on the left. Ctrl+1 to Ctrl+9 jumps between them, and the log at the bottom shows
what you did last.

**External tools**
- Auto clicker: interval from hours down to milliseconds, left/middle/right button, single or
  double click, a fixed number of clicks or until you stop it, at the cursor or at a point you
  pick. F7 starts and stops it.
- Mouse mover: nudges the mouse every few seconds (15 by default) so the PC stays awake. F8.

**Security**
- Update all programs (`winget upgrade --all`)
- Quick or full virus scan with Microsoft Defender, and the Defender status
- `sfc /scannow` and `DISM /RestoreHealth`
- Firewall status, open ports, recent errors, the hosts file
- Delete temp files (asks first)
- Full check: update, scan, DISM, sfc and temp cleanup one after another

**Network**
- Network devices: lists everything on your Wi-Fi/LAN with IP, name and MAC. Only looks at your
  own network and doesn't change anything.
- IP configuration, public IP, ping, traceroute, active connections
- Wi-Fi profiles and saved Wi-Fi passwords
- Flush DNS, switch to Cloudflare DNS, speed test, reset network

**System**
- Live CPU, RAM and drive C: usage
- System info, installed programs, startup programs, battery report, large files,
  Windows product key, environment variables
- Shortcuts to disk cleanup, Task Manager, Device Manager and Services, plus empty recycle bin

**Optimize**
- Chris Titus WinUtil. This one comes from a third party (Chris Titus Tech), gets downloaded
  every time you start it and can change a lot in Windows, so the ToolBox asks before running it.
- Create a restore point (do this before you start tweaking) and system restore
- Ultimate performance power plan, power options, visual effects
- Optimize drive (TRIM on SSDs, defrag on HDDs), clear the Windows Update cache
- Manage startup apps, free up memory

**Mouse & keyboard**
- Keyboard lock and mouse lock, for when you want to clean them. Unlock with a click,
  Ctrl+Shift+M, a timer or Ctrl+Alt+Del.

**Files**
- Checksums (MD5, SHA1, SHA256)
- Find duplicate files. It only shows them, it doesn't delete anything.
- Securely delete a file by overwriting it first. Not reliable on SSDs, USB sticks or OneDrive.

**Privacy**
- Turn off telemetry and the advertising ID
- Clear usage traces (temp, prefetch, recent files, clipboard)
- Lock the screen

Every tool has a short line saying what it does, and if you hover over it you see the exact
command. Commands run in their own PowerShell window so you can watch them, and anything that
deletes or resets something asks first.

**Settings:** account, language, the accent color (white, blue, green, orange, red or violet),
animations, the little start screen (turn it off there or start with `/nointro`), anonymous
statistics and updates. The ToolBox checks GitHub for a new version on startup and can install it
for you.

## Your account and data

The account only exists on your PC (`%APPDATA%\ToolBox\accounts.dat`). The password is stored as a
salted PBKDF2 hash. "Remember sign-in" saves a token encrypted with Windows DPAPI, so it only works
for your Windows user. When you register you get a recovery code. Keep it somewhere, it's the only
way to reset a forgotten password.

On first start the app asks if it may send anonymous usage stats: a random install ID, versions,
language, color and which tools get used. No email, no password, no files. You can turn it off in
Settings whenever you want. The full list is in [PRIVACY.md](PRIVACY.md).

There's also a hidden admin section with live numbers (Ctrl+Shift+A plus a password that is checked
on the server, not stored in the code). Nobody sees it unless I unlock it for them.

What is and isn't protected is written down honestly in [SECURITY.md](SECURITY.md). If you run
your own Supabase backend, run the SQL files in [`online/`](online) once, the instructions are in
there.

## Please be sensible

The auto clicker and mouse mover are against the rules in a lot of online games and on some
platforms. If you get banned for using them, that's on you.

## Building it yourself

You don't need Visual Studio, the C# compiler that ships with Windows is enough:

```
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

`ToolBox.exe` ends up in the main folder. All the code is in `src/ToolBox.cs`, the icon and
manifest are next to it.

Made by notnixxus.
