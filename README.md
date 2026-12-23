<div align="center">

<img src=".github/logo.png" width="64" alt="">

# ToolBox

A toolbox for Windows: auto clicker, mouse mover, virus scan, system repair,
network tools and more – all in one program.

[![Download](https://img.shields.io/badge/Download-ToolBox.exe-c8372d?logo=windows&logoColor=white)](../../releases/latest/download/ToolBox.exe)
![Windows 10/11](https://img.shields.io/badge/Windows-10%20%2F%2011-555555?logo=windows)
![Version](https://img.shields.io/github/v/release/notnixxus/toolbox?color=555555&label=Version)

by **notnixxus**

</div>

---

## Download

1. **[Download ToolBox.exe](../../releases/latest/download/ToolBox.exe)** (or see [Releases](../../releases))
2. Double-click it, no installation needed
3. Windows asks for **administrator rights**, because `sfc`, `DISM` and cleaning `C:\Windows\Temp` need them

> **Windows SmartScreen warning?** The EXE is not digitally signed. Click
> **"More info" → "Run anyway"**. The complete source code is in this repo in [`src/`](src).

**Requirements:** Windows 10 or 11. The required .NET Framework 4.8 is already installed there.

The app is available in **English and German** (*Settings → Language*).

---

## Features

**Look (new in v6.6):** black and white – a black background, light text and thin grey lines.
Main buttons are light with black text, secondary buttons are just outlined, and large words use a
thin font. The sections are listed in a sidebar on the left, with your account at the top and CPU,
RAM and the version at the bottom. You can pick the color for main buttons, switches and the
highlight from six colors under *Settings → Appearance*. **Ctrl+1 … Ctrl+9** jumps straight to a
section. The **Activity** log at the bottom shows what happened recently.

### External tools
| Tool | Description |
|---|---|
| **Mouse mover** | Moves the mouse cursor at a fixed interval (default: 15 s), e.g. so the PC doesn't go to sleep. Random position or a small movement. **Hotkey F8** |
| **Auto clicker** | A full auto clicker in the style of OP Auto Clicker: interval in **hours/minutes/seconds/milliseconds**, left/middle/right button, single or double click, **repeat** (fixed count or until stopped) and **target position** (current cursor or a fixed point via "Pick point"). **Hotkey F7** to start/stop |

### Security
| Tool | What it does |
|---|---|
| Update programs | `winget upgrade --all`: updates all installed programs |
| Virus scan (quick / full) | Microsoft Defender, updates the virus definitions first |
| Defender status | Is protection on? Which threats were found? |
| Check system files | `sfc /scannow`: repairs damaged Windows files |
| Repair Windows image | `DISM /RestoreHealth` |
| Firewall status | Is the firewall on for all network types? |
| Delete temporary files | empties `%temp%` and `C:\Windows\Temp`, asks first |
| Open ports | which programs are waiting for connections from the network |
| Recent errors | the latest error messages from Windows and programs |
| Hosts file | shows the file that can redirect individual web addresses |
| **Full check** | update → scan → DISM → sfc → temp, one after another in one window |

### Network
**Network devices**: shows every device currently connected to your Wi-Fi/LAN – with IP address, name, MAC address and a hint (router, this PC, phone/tablet with a private MAC). It only scans your own network and changes nothing.

Also: IP configuration, public IP address, ping test, traceroute, active connections (which program
talks to whom), Wi-Fi profiles and Wi-Fi passwords, flush DNS cache, use Cloudflare DNS, speed test
and reset network.

### System
Live **usage** of CPU, RAM and drive C:, plus the Windows version, processor and how long the PC has
been running. Also: system information, installed programs, startup programs, battery report, disk
cleanup, empty recycle bin, large files, Windows product key, environment variables, Task Manager,
Device Manager and Services.

### Optimize
| Tool | What it does |
|---|---|
| **Chris Titus WinUtil** | starts [WinUtil](https://github.com/ChrisTitusTech/winutil) (`irm https://christitus.com/win \| iex`): install programs, remove bloatware & telemetry, tweaks, updates. Asks for confirmation first. |
| Create restore point | saves the system state, **recommended before optimizing** |
| System restore | go back to a restore point |
| Ultimate performance | turns on the hidden power plan for maximum performance |
| Power options, visual effects | Windows settings for power and animations |
| Optimize drive | TRIM (SSD) or defragmentation (HDD) |
| Clear update cache | helps with stuck Windows updates |
| Manage startup apps | turn startup programs on or off |
| Free up memory | frees RAM that programs aren't using right now |

> WinUtil is a third-party tool (Chris Titus Tech). It is downloaded from the internet every time it starts and can make deep changes to Windows.

### Mouse & keyboard
| Tool | What it does |
|---|---|
| **Keyboard lock** | blocks all key presses so you can clean the keyboard (the mouse keeps working). Unlock with a mouse click, after a set time or with `Ctrl+Alt+Del`. |
| **Mouse lock** | blocks the mouse so you can clean it (the keyboard keeps working). Unlock with `Ctrl+Shift+M`, after a set time or with `Ctrl+Alt+Del`. |

### Files
| Tool | What it does |
|---|---|
| **Calculate checksum** | MD5/SHA1/SHA256 of a file (to check downloads) |
| **Find duplicate files** | finds identical files in a folder and shows how much space you would free (deletes nothing itself) |
| **Securely delete a file** | overwrites a file with random data and deletes it for good (not 100 % safe on SSDs, USB sticks and in OneDrive) |

### Privacy
| Tool | What it does |
|---|---|
| **Turn off telemetry** | reduces Windows data collection (DiagTrack off) |
| **Clear usage traces** | empties temp, prefetch, recently used items and the clipboard |
| **Turn off advertising ID** | disables the account's advertising ID |
| **Lock screen** | locks the PC right away |

### Settings
- **Local account** with email and password, *Remember sign-in*, change your password or reset it with a recovery code
- **Language:** Deutsch / English
- **Appearance:** six colors for main buttons, switches and the highlight: white, blue, green, orange, red, violet
- **Anonymous statistics** on or off
- **Effects:** smooth animations in the sidebar and usage bars, and the **start animation** – a short console window with the ToolBox logo in your color when the app opens; press any key to continue. Both can be turned off, the start animation also with the start parameter `/nointro`.
- **Updates:** on startup the ToolBox checks GitHub for a new version and shows it at the bottom of the sidebar. Under *Settings → Updates*, **Install now** downloads the new `ToolBox.exe`, replaces the old one and restarts.

Every action briefly explains **what it does**. Hover over it to see the exact command. Commands run visibly in their own PowerShell window. Anything that deletes or resets something asks first.

---

## Account and privacy

- The **account is local only**. It is stored in `%APPDATA%\ToolBox\accounts.dat` on your PC, the password only as a secure hash (PBKDF2-SHA256 with salt).
- **Remember sign-in:** you are signed in automatically the next time. The sign-in token is encrypted with Windows DPAPI and only works for your Windows user. "Sign out" deletes it.
- **Forgot your password?** When you register you get a **recovery code** (e.g. `K7QM-3XPA-9RTW-HD2C`). Use it on the sign-in screen under *"Forgot password?"* to set a new password. Under *Settings → Account* you can change your password or create a new code.
- **Anonymous usage statistics:** on first start the ToolBox asks whether it may send them. Only a random installation ID, program and Windows version, language and color, and which tools are used are sent. **No email, no password, no files.** You can turn it off any time in Settings.
- **Update check:** on startup the ToolBox asks GitHub for the latest version. Nothing about you is sent.
  Details (in German): **[DATENSCHUTZ.md](DATENSCHUTZ.md)**
- **Admin area:** the **Admin** section shows live numbers, sessions and the most used tools right in the program. It is **hidden from everyone by default**. As the operator you open it with **Ctrl+Shift+A** and the **admin password**, and under **"Manage access"** you can unlock it for individual users – including people who are online right now. Only they see the section (without a password). The password is **not** in the code; it is checked on the server and stored encrypted with Windows DPAPI for this PC only.

---

## Security

An honest assessment (in German) is in **[SICHERHEIT.md](SICHERHEIT.md)**. In short:

- **Protected:** your server, your data and your admin password (Row Level Security, fixed `search_path`, 20-character random password, brute-force throttling, input and spam limits).
- **Not possible (true for every client app):** protecting the EXE on other people's PCs against modding, or hiding the public Supabase key. A modder only affects their own PC, not your server.
- **Harden the server:** run **[`online/supabase-security-v4.6.sql`](online/supabase-security-v4.6.sql)**, **[`online/supabase-admin-access-v4.7.sql`](online/supabase-admin-access-v4.7.sql)**, **[`online/supabase-username-v4.8.sql`](online/supabase-username-v4.8.sql)** and **[`online/supabase-security-v6.2.sql`](online/supabase-security-v6.2.sql)** (turns off the old "share file" feature) once in the Supabase SQL editor.

---

## Note

Use the auto clicker and mouse mover responsibly. Many online games and some platforms forbid such tools in their terms of service. You use the ToolBox at your own risk.

---

## Build it yourself

All you need is the C# compiler that already comes with Windows. Visual Studio is not required.

```bash
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

`ToolBox.exe` then appears in the main folder.

| Path | Contents |
|---|---|
| [`src/ToolBox.cs`](src/ToolBox.cs) | complete source code (WinForms, C#) |
| [`src/build.ps1`](src/build.ps1) | build script |
| [`src/app.ico`](src/app.ico) | program icon |
| [`src/app.manifest`](src/app.manifest) | admin rights & DPI settings |
| [`online/`](online) | Supabase setup for the statistics and the admin area |

---

<div align="center">

ToolBox by **notnixxus**

</div>
