# mvc2-store

One-click Windows installer for the **Marvel vs. Capcom 2** NAOMI arcade fan decompilation ([gibletto/mvc2-naomi-dc](https://github.com/gibletto/mvc2-naomi-dc) v1.1.4).

**Prepacked with the `mvsc2.zip` arcade ROM (MAME 0.218 set).** Download one exe, run it, and play — no separate ROM needed.

## Download

- Latest installer: https://github.com/cputroll/mvc2-store/releases/latest/download/mvc2-installer.exe

## How to use

1. Download and run `mvc2-installer.exe`.
2. The installer downloads the v1.1.4 native build into `C:\Games\MvC2\Arcade-Native`, unpacks the included `mvsc2.zip` arcade ROM (or uses `/rom <path>` if provided), configures fullscreen 4:3 upscaled GPU rendering and rollback netplay (keeping the normal Secret Factor points grind), and creates Desktop shortcuts:
   - **Marvel vs Capcom 2**
   - **Marvel vs Capcom 2 - Multiplayer**
3. Run with `/multiplayer` (or use the Multiplayer shortcut) to open the play chooser directly.

## Building from source

`installer-src.cs` can be compiled with or without the embedded ROM resource:

- Prepacked: `csc.exe /nologo /target:winexe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:MvC2-Setup.exe /resource:"path\to\mvsc2.zip",mvsc2_rom.zip installer-src.cs`
- Without embedded ROM (falls back to auto-detect / file picker): `csc.exe /nologo /target:winexe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:MvC2-Setup.exe installer-src.cs`

## Play modes

- **Single player** — launch straight into the game
- **Host a game (online/LAN)** — host a rollback netplay session and get a shareable code
- **Join with a code** — connect to a friend's host code
- **Join on this LAN** — connect directly to a host on your local network
- **Online lobby** — use the built-in online lobby
