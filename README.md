# mvc2-store

One-click Windows installer and launcher for the **Marvel vs. Capcom 2** NAOMI arcade fan decompilation ([gibletto/mvc2-naomi-dc](https://github.com/gibletto/mvc2-naomi-dc) v1.1.4).

**Prepacked with the `mvsc2.zip` arcade ROM (MAME 0.218 set).** Download one exe, run it, and play — no separate ROM needed.

## Download

- Latest installer: https://github.com/cputroll/mvc2-store/releases/latest/download/mvc2-installer.exe
- Release manifest: https://github.com/cputroll/mvc2-store/releases/latest/download/manifest.json

## What's new in v1.2.1

- **Room server & relay moved to vps3 (`158.101.16.142`):** 3-digit room registry (`http://158.101.16.142:8090`) and UDP game relay (`158.101.16.142:7100`) now run on `158.101.16.142`.
- **Automatic self-update:** ~1.5 s after the launcher opens, it checks `releases/latest/download/manifest.json` in the background (non-blocking, 8 s timeout, silent when offline). When a newer version is available, a slim banner appears at the top with a gold **Update now** button and **Later** dismiss.
- **Verified in-place update:** clicking **Update now** downloads the new installer with live progress, verifies its SHA-256 against the manifest, launches the new exe with `/applyupdate`, replaces the running exe (and best-effort updates known sibling copies at `C:\Games\MvC2\MvC2-Setup.exe` and the Desktop), and restarts automatically.
- **Version footer & manual check:** the bottom bar shows `Launcher v1.2.1` alongside a **Check for updates** link.
- **Note for existing installs:** `v1.2.0` updates itself automatically via the Update banner; `v1.1.1` and older need one manual run.
- **Everything from earlier releases:** 3-digit room codes (`000`–`999`) via the community relay (`158.101.16.142:7100` / `http://158.101.16.142:8090`), backward-compatible Join (full codes / `IP:PORT` / `mvc2://join/...`), dark single-window DPI-aware UI, **Controller input** toggle (**SDL3 (All pads)** vs **XInput (Xbox)**), prepacked `mvsc2.zip` arcade ROM, and game build `v1.1.4`.

## How to use

1. Download and run `mvc2-installer.exe`.
2. On a fresh PC, click **Install** (or run with `/multiplayer` / `/rom <path>`). The installer downloads the v1.1.4 native build into `C:\Games\MvC2\Arcade-Native`, unpacks the included `mvsc2.zip` arcade ROM, configures fullscreen 4:3 sharp GPU rendering and rollback netplay (keeping the normal Secret Factor points grind), and creates Desktop shortcuts:
   - **Marvel vs Capcom 2**
   - **Marvel vs Capcom 2 - Multiplayer**
3. Once installed, opening the exe (or the Multiplayer shortcut / `/multiplayer`) goes straight to the Home launcher.

## 3-digit room codes

- **Room registry:** `http://158.101.16.142:8090` (`POST /api/room`, `GET /api/room/<pin>`, `GET /health`; 20-minute TTL refreshed every 5 minutes while the host game stays open)
- **Game relay:** `158.101.16.142:7100` (`MVC2_NET_RELAY`, UDP; outbound internet only — no router port forwarding required)
- **Host:** click **Host a game (online / LAN)** -> launcher starts `mvc2.exe --host 7000` with the community relay, reads the session code from `mvc2.log`, registers it, and shows your 3-digit PIN with a **Copy code** button.
- **Join:** enter the 3-digit room code in **Join with a code** (spaces and dashes are ignored) and click **Join**. Full 18-char codes, `IP:PORT`, and `mvc2://join/...` continue to work directly.

## Controller input toggle

- **SDL3 (All pads, default):** sets `SDL_JOYSTICK_HIDAPI=1` — supports DualSense, DS4, Switch, and Xbox controllers.
- **XInput (Xbox):** sets `SDL_JOYSTICK_HIDAPI=0` and `SDL_JOYSTICK_RAWINPUT=0` — uses XInput only for Xbox pads and DS4Windows / ViGEm users.
- Saved to `launcher.ini` beside the exe when changed (`input_mode = sdl3 | xinput`).

## Auto-update & release manifest

Every release (starting with `v1.2.0`) publishes three assets:

1. `mvc2-installer.exe` — prepacked single-file launcher/installer
2. `manifest.json` — update metadata fetched from `https://github.com/cputroll/mvc2-store/releases/latest/download/manifest.json`
3. `SHA256SUMS.txt` — SHA-256 checksums for the release assets

Manifest schema:

```json
{
  "version": "1.2.1",
  "exe": "mvc2-installer.exe",
  "sha256": "<64-hex-sha256-of-mvc2-installer.exe>",
  "url": "https://github.com/cputroll/mvc2-store/releases/latest/download/mvc2-installer.exe",
  "notes": "Short release summary"
}
```

### Update CLI flags

- `/checkupdate [/out <file>] [/fakeversion <v>]` — headless manifest check; writes `current=<v>`, `latest=<v>`, `update=yes|no` (exit `0` on success, non-zero if unreachable/invalid).
- `/applyupdate "<target>" [/norestart]` — waits up to 30 s for `<target>` to unlock, atomically replaces it (plus best-effort updates of known sibling copies), and relaunches `<target>` unless `/norestart` is passed.

## Building from source

`installer-src.cs` can be compiled with or without the embedded ROM resource:

- Prepacked: `csc.exe /nologo /target:winexe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:MvC2-Setup.exe /resource:"path\to\mvsc2.zip",mvsc2_rom.zip installer-src.cs`
- Without embedded ROM (falls back to auto-detect / file picker): `csc.exe /nologo /target:winexe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:MvC2-Setup.exe installer-src.cs`

## Play modes

- **Play (Single player)** — launch straight into the game
- **Join with a code** — type a friend's 3-digit room code (or paste a full game code, `IP:PORT`, or `mvc2://join/CODE`)
- **Host a game (online / LAN)** — host a rollback netplay session through the community relay (`--host 7000`) and get a shareable 3-digit room code
- **Join on this network (LAN)** — connect directly to a host on your local network (`--join lan`)
- **Online lobby (everyone)** — use the built-in online lobby (`F1` -> `Tab` -> `NETPLAY` -> `Play online`)
