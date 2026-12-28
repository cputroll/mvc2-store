# mvc2-store

One-click Windows installer and launcher for the **Marvel vs. Capcom 2** NAOMI arcade fan decompilation ([gibletto/mvc2-naomi-dc](https://github.com/gibletto/mvc2-naomi-dc) v1.1.4).

**Prepacked with the `mvsc2.zip` arcade ROM (MAME 0.218 set).** Download one exe, run it, and play — no separate ROM needed.

## Download

- Latest installer: https://github.com/cputroll/mvc2-store/releases/latest/download/mvc2-installer.exe

## What's new in v1.1.0

- **Redesigned dark single-window UI** (DPI-aware for 4K / 150% displays) with inline Home and Install progress pages — no popup dialogs.
- **Play / Play with a friend** right on the Home screen: one-click Play, inline Join with a code (auto-fills from clipboard), Host a game (`--host 7000`), Join on this network (`--join lan`), and Online lobby.
- **Controller input toggle** on the Home screen: switch between **SDL3 (All pads)** (default — DualSense, DS4, Switch, Xbox) and **XInput (Xbox)** (XInput only — for Xbox pads and DS4Windows / ViGEm virtual Xbox pads). Saved to `launcher.ini` beside the exe only when changed (`input_mode = sdl3 | xinput`).

## How to use

1. Download and run `mvc2-installer.exe`.
2. On a fresh PC, click **Install** (or run with `/multiplayer` / `/rom <path>`). The installer downloads the v1.1.4 native build into `C:\Games\MvC2\Arcade-Native`, unpacks the included `mvsc2.zip` arcade ROM, configures fullscreen 4:3 sharp GPU rendering and rollback netplay (keeping the normal Secret Factor points grind), and creates Desktop shortcuts:
   - **Marvel vs Capcom 2**
   - **Marvel vs Capcom 2 - Multiplayer**
3. Once installed, opening the exe (or the Multiplayer shortcut / `/multiplayer`) goes straight to the Home launcher.

## Controller input toggle

- **SDL3 (All pads, default):** sets `SDL_JOYSTICK_HIDAPI=1` — supports DualSense, DS4, Switch, and Xbox controllers.
- **XInput (Xbox):** sets `SDL_JOYSTICK_HIDAPI=0` and `SDL_JOYSTICK_RAWINPUT=0` — uses XInput only for Xbox pads and DS4Windows / ViGEm users.

## Building from source

`installer-src.cs` can be compiled with or without the embedded ROM resource:

- Prepacked: `csc.exe /nologo /target:winexe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:MvC2-Setup.exe /resource:"path\to\mvsc2.zip",mvsc2_rom.zip installer-src.cs`
- Without embedded ROM (falls back to auto-detect / file picker): `csc.exe /nologo /target:winexe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:MvC2-Setup.exe installer-src.cs`

## Play modes

- **Play (Single player)** — launch straight into the game
- **Join with a code** — paste or auto-fill a friend's host code, IP:PORT, or `mvc2://join/CODE`
- **Host a game (online/LAN)** — host a rollback netplay session (`--host 7000`) and get a shareable code (`Ctrl+C` copies it in game)
- **Join on this network (LAN)** — connect directly to a host on your local network (`--join lan`)
- **Online lobby (everyone)** — use the built-in online lobby (`F1` -> `Tab` -> `NETPLAY` -> `Play online`)