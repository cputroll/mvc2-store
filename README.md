# mvc2-store

One-click Windows installer and launcher for the **Marvel vs. Capcom 2** NAOMI arcade fan decompilation ([gibletto/mvc2-naomi-dc](https://github.com/gibletto/mvc2-naomi-dc) v1.1.4).

**Prepacked with the `mvsc2.zip` arcade ROM (MAME 0.218 set).** Download one exe, run it, and play — no separate ROM needed.

## Download

- Latest installer: https://github.com/cputroll/mvc2-store/releases/latest/download/mvc2-installer.exe

## What's new in v1.1.1

- **3-digit room codes (`000`–`999`) for Host & Join:** click **Host a game** to create a room and get a big gold 3-digit PIN (with a one-click **Copy code** button). Your friend types those 3 digits into **Join with a code** on their launcher to connect automatically.
- **Community relay built in (no port forwarding):** hosting routes through the community `mvc2-relay` (`161.153.32.156:7100`) and registers the session with the room registry (`http://161.153.32.156:8090`), refreshing automatically while the game stays open.
- **Backward-compatible Join:** **Join with a code** also still accepts full 18-character game codes, `IP:PORT`, and `mvc2://join/...` links.
- **Everything from v1.1.0:** dark single-window DPI-aware UI, Home & Install progress pages, **Controller input** toggle (**SDL3 (All pads)** vs **XInput (Xbox)**), prepacked `mvsc2.zip` arcade ROM, and game build `v1.1.4`.

## How to use

1. Download and run `mvc2-installer.exe`.
2. On a fresh PC, click **Install** (or run with `/multiplayer` / `/rom <path>`). The installer downloads the v1.1.4 native build into `C:\Games\MvC2\Arcade-Native`, unpacks the included `mvsc2.zip` arcade ROM, configures fullscreen 4:3 sharp GPU rendering and rollback netplay (keeping the normal Secret Factor points grind), and creates Desktop shortcuts:
   - **Marvel vs Capcom 2**
   - **Marvel vs Capcom 2 - Multiplayer**
3. Once installed, opening the exe (or the Multiplayer shortcut / `/multiplayer`) goes straight to the Home launcher.

## 3-digit room codes

- **Room registry:** `http://161.153.32.156:8090` (`POST /api/room`, `GET /api/room/<pin>`, `GET /health`; 20-minute TTL refreshed every 5 minutes while the host game stays open)
- **Game relay:** `161.153.32.156:7100` (`MVC2_NET_RELAY`, UDP; outbound internet only — no router port forwarding required)
- **Host:** click **Host a game (online / LAN)** -> launcher starts `mvc2.exe --host 7000` with the community relay, reads the session code from `mvc2.log`, registers it, and shows your 3-digit PIN with a **Copy code** button.
- **Join:** enter the 3-digit room code in **Join with a code** (spaces and dashes are ignored) and click **Join**. Full 18-char codes, `IP:PORT`, and `mvc2://join/...` continue to work directly.

## Controller input toggle

- **SDL3 (All pads, default):** sets `SDL_JOYSTICK_HIDAPI=1` — supports DualSense, DS4, Switch, and Xbox controllers.
- **XInput (Xbox):** sets `SDL_JOYSTICK_HIDAPI=0` and `SDL_JOYSTICK_RAWINPUT=0` — uses XInput only for Xbox pads and DS4Windows / ViGEm users.
- Saved to `launcher.ini` beside the exe when changed (`input_mode = sdl3 | xinput`).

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
