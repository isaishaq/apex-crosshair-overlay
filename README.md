# Apex Crosshair Overlay Studio

A lightweight, native Windows click-through **Crosshair Overlay & Real-Time Customizer** designed for **Apex Legends** and competitive FPS games.

Built with native **WPF + Win32 Interop** (`~60 KB` standalone binary, zero external dependencies, zero `npm` / Electron bloat) so it compiles and runs out-of-the-box on any Windows 10 or Windows 11 PC.

---

## Features

- **100% Click-Through & Always-On-Top Overlay**:
  - Uses Win32 `WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` flags so mouse clicks pass directly through to your game, `Alt+Tab` stays clean, and focus is never stolen.
  - Compact `320x320` centered hardware-composited surface minimizes DWM overdraw and frame latency compared to full-screen overlay windows.
  - **Easy Anti-Cheat (EAC) Safe**: Pure external desktop window—does **not** hook DirectX, read game memory, or inject DLLs into the game process.
- **Full Real-Time Customization Studio**:
  - **Colors & Contrast**: 8 instant competitive color swatches, custom `#RRGGBB` hex input, RGB sliders, and Master Opacity.
  - **Crosshair Arms / Lines**: Toggle lines, **T-Crosshair mode** (hides top line for unobstructed headshot/recoil tracking), Length, Thickness, Center Gap, and Rotation (`0°` standard `+` up to `45°` `X` hitmarker style).
  - **Center Dot**: Independent toggle and diameter control (`1–20 px`).
  - **Outer Circle / Spread Ring**: Great for Peacekeeper / Mastiff / hipfire spread reference.
  - **High-Contrast Outline**: Configurable thickness, color, and opacity so bright snow (World's Edge) or bright sky (Olympus) never washes out your reticle.
  - **Map Lighting Preview**: Test your reticle live against Dark, Snow, Sky, and Foliage backdrops inside the Studio before dropping into a match.
  - **Multi-Monitor & Sub-Pixel Alignment**: Per-monitor DPI-aware centering with `-250` to `+250 px` X/Y fine-tune offsets and `-1 / 0 / +1 px` nudge controls.
- **Built-in Apex Legends Presets & Share Codes**:
  - Ships with 6 presets (*Apex Pro Cyan*, *Wingman Precision Dot*, *Headshot T-Cross*, *Shotgun Hipfire Ring*, *Hitmarker X-Cross*, *Micro Tight Plus*).
  - Save unlimited custom profiles to `settings.json`, plus one-click **Copy Share Code** / **Import Clipboard** JSON sharing.
- **In-Game Global Hotkeys & System Tray**:
  - `F8` — Show / Hide Crosshair Overlay
  - `F9` — Cycle Saved Presets on the fly mid-match
  - `F10` — Open / Hide Customizer Studio Window

---

## Quick Start (Zero Dependencies Needed)

Every Windows 10/11 PC includes the required `.NET Framework 4.x` compiler (`csc.exe`) pre-installed.

1. **Build & Run in one click**:
   Double-click `run.bat` (or run `.\build.ps1` in PowerShell to compile `dist\ApexCrosshair.exe`).
2. **Apex Legends Display Setup**:
   In **Apex Legends → Settings → Video → Display Mode**, select **Borderless Window** so Windows renders the external topmost overlay above the game frame.
3. **Customize & Play**:
   Adjust your crosshair in real time, then click **Minimize to Tray (`F10`)** (or close the studio window) to keep the lightweight overlay active in your system tray.

---

## Project Structure

```text
├── src/
│   ├── Program.cs                    # Entry point, single-instance guard, system tray & hotkeys
│   ├── Models/CrosshairConfig.cs     # Reticle settings model & built-in Apex Legends presets
│   ├── Native/Win32Interop.cs        # Win32 P/Invoke (WS_EX_TRANSPARENT, RegisterHotKey, DPI)
│   ├── Rendering/CrosshairRenderer.cs# Shared 1:1 vector reticle renderer (overlay & preview)
│   ├── Services/ConfigService.cs     # JSON persistence (settings.json) & clipboard share codes
│   └── UI/
│       ├── OverlayWindow.cs          # Click-through topmost reticle window
│       └── CustomizerWindow.cs       # Dark-themed real-time customization studio
├── ApexCrosshair.csproj              # Visual Studio / MSBuild project file
├── build.ps1 / build.bat             # Zero-dependency PowerShell / Batch build scripts
└── run.bat                           # One-click build-if-needed & launch helper
```

## License

Released under the [MIT License](LICENSE).
