# Privacy notice – ToolBox

**Last updated:** December 2026 (v6.6) · **Responsible:** notnixxus (creator of the ToolBox)

## 1. What stays on your PC?

- **User account** (email address, password hash, language, color): stored locally only in `%APPDATA%\ToolBox\`.
  This data is **never** transmitted.
- The tools themselves (virus scan, sfc, network tools etc.) run entirely on your PC.
  Exception: **"Public IP address"** asks the service `api.ipify.org` to show your public IP.
- **Update check:** on startup and under *Settings → Updates* the ToolBox asks
  `api.github.com` for the latest version. When you install an update, `ToolBox.exe` is downloaded from `github.com`.
  No data about you or your account is sent. For technical reasons GitHub sees your IP address.

## 2. Anonymous usage statistics (only with your consent)

On first start the ToolBox asks whether it may send anonymous statistics.
Only if you choose **"Yes"** is the following data transmitted:

| Data | Purpose |
|---|---|
| random installation ID (not linked to you or your account) | counting different installations |
| **freely chosen username** (set when you register; no real name needed) | telling installations apart in the admin area |
| program version, Windows version | seeing which versions are in use |
| chosen language and color | statistics about settings |
| which tools are clicked (only the tool's name) | finding popular features |
| time of the last sign of life (about every minute while the ToolBox is running) | showing "online now" |
| sessions: time of sign-in and sign-out, random session ID, whether signed in via "Remember sign-in", whether started with administrator rights, which tools were used in the session | overview of usage (when and how long the ToolBox is used) |

**Not** transmitted: email address, password, PC name, files and tool results. The **username** is
transmitted – it is freely chosen and doesn't have to be a real name; you can change it any time under *Settings → Account*.
Sessions can only be linked to the random installation ID, not to your account or to you.

**Recipient:** the data is stored at [Supabase](https://supabase.com) (database provider, servers in the EU).
For technical reasons the server sees your IP address when data is sent. The ToolBox does not store it in the statistics.

**Opting out:** any time under **Settings → Statistics → Off**. After that nothing is sent.
The random ID is stored in `%APPDATA%\ToolBox\install.id`. If you delete the file, you get a new ID.

## 3. Contact

Questions about privacy, or a request to delete the statistics for your installation ID:
please open an [issue in this repository](../../issues) and include the ID from `install.id`.
