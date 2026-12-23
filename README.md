# 🎯 Apex Legends & FPS Custom Crosshair Overlay Studio (Windows)

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D4?logo=windows)](https://github.com/isaishaq/apex-crosshair-overlay)
[![Binary Size](https://img.shields.io/badge/Size-~60%20KB-00E676)](https://github.com/isaishaq/apex-crosshair-overlay)
[![Dependencies](https://img.shields.io/badge/Dependencies-Zero%20(Native%20Win32%20%2B%20WPF)-00F0FF)](https://github.com/isaishaq/apex-crosshair-overlay)
[![Anti-Cheat Safe](https://img.shields.io/badge/EAC%20%2F%20Anti--Cheat-Safe%20Micro--Widget-FF4655)](#easy-anti-cheat-eac-safety-architecture)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

> **Tired of losing your default reticle in muzzle flash, World's Edge snow, or chaotic gunfights?**  
> **Crosshair Overlay Studio** gives you a razor-sharp, 100% customizable, zero-lag **custom crosshair overlay for Apex Legends and any competitive FPS / TPS game on Windows** — packed into a tiny **`~60 KB` native executable** with **zero bloat**, **zero Electron/Node installs**, and **zero game-file or memory injection**.

---

## Why FPS Players Use This Crosshair Overlay

- **⚡ Zero Input Lag & ~0% CPU/GPU Overhead**: Built with native Windows **WPF + Win32**, not a 250 MB Chromium browser wrapper. Uses a shrink-wrapped **`46×46 px` micro-surface** instead of a full-screen overlay so Windows DWM composition stays instant.
- **🛡️ Easy Anti-Cheat (EAC) Safe by Design**: Pure external desktop widget — no DLL injection, no DirectX/Vulkan hooks, no process/memory handles, no low-level mouse/keyboard hooks, and no full-screen ESP-sized transparent window.
- **🎨 Real-Time Customizer Studio**: Tweak center dot, 4-way cross, **open-top T-Crosshair** (for unobstructed headshots), **shotgun hipfire spread ring**, **`45°` X-hitmarker reticle**, high-contrast outline, RGB/Hex colors, and sub-pixel monitor alignment live on screen.
- **⌨️ Switch Reticles Mid-Match**: Press `F9` in-game to cycle from a **Wingman Precision Dot** to a **Peacekeeper Shotgun Ring** or **R-301 / Flatline Tracking Cross** without ever pressing `Alt+Tab`.

---

## Dual-Mode Display Engine (Exclusive Fullscreen + Borderless Window)

Just like **Crosshair X on Steam**, **Crosshair Overlay Studio v2.0** supports **BOTH** display modes while staying **100% Easy Anti-Cheat (EAC) safe**:

### Mode 1: Exclusive Fullscreen Mode (via Official Xbox Game Bar Extension — `Win + G`)
Because Exclusive Fullscreen games bypass Windows DWM, drawing over them normally requires injecting a DirectX DLL (which triggers anti-cheat blocks/flags). Just like **Crosshair X**, this project includes a companion **UWP Xbox Game Bar Widget (`microsoft.gameBarUIExtension`)** so Microsoft's own signed, EAC-whitelisted Xbox Game Bar renders your custom reticle directly over **Exclusive Fullscreen** games:
1. Open **Crosshair Studio** (`run.bat`) and click **`Install Extension`** in the **Exclusive Fullscreen (Game Bar)** card *(or run `.\install-fullscreen-extension.ps1`)*.
2. Launch **Apex Legends** (or any FPS game) in **Exclusive Fullscreen** mode.
3. Press **`Win + G`** to open Xbox Game Bar → open **Widget Menu → Crosshair Studio**.
4. Click **`Center Screen`** and click the **📌 Pin** icon at the top-right of the widget, then press **`Win + G`** to return to your game!
5. When Game Bar closes, all widget chrome/borders disappear completely, leaving a **100% click-through floating crosshair** that **live-syncs in real time** (`127.0.0.1:47832`) whenever you adjust sliders in Crosshair Studio (plus `Ctrl + Alt + C` in-game preset cycling).

### Mode 2: Borderless Window / Windowed Mode (Instant Zero-Install Micro-Overlay)
Works immediately out-of-the-box via `run.bat` (`dist\CrosshairStudio.exe`) using a shrink-wrapped `46×46 px` native Win32 click-through desktop widget with `F8` / `F9` / `F10` global hotkeys.

---

## Works With Apex Legends & Any FPS / Shooter Game

Works over **Exclusive Fullscreen** (via the included Xbox Game Bar Extension) AND **Borderless Window / Windowed** mode on Windows 10 & Windows 11, including:

| Battle Royale & Extraction | Tactical & Arena FPS | Survival & Hero Shooters |
| :--- | :--- | :--- |
| **Apex Legends** | **The Finals** | **Rust** (bow / hipfire aim) |
| **Call of Duty: Warzone** | **Counter-Strike 2 (CS2)** | **Overwatch 2** |
| **PUBG: Battlegrounds** | **Halo Infinite** | **Marvel Rivals** |
| **Escape from Tarkov** | **Battlefield** series | **Deadlock** / **Fortnite** |

---

## Easy Anti-Cheat (EAC) Safety Architecture

Unlike invasive game overlays that hook DirectX/DXGI or full-screen transparent windows that trigger external ESP heuristics, **Crosshair Overlay Studio** enforces strict anti-cheat boundaries (auditable anytime via `.\verify-safety.ps1`):

1. **Zero Process, Memory, or Graphics Hooking**:
   - Never imports or calls `OpenProcess`, `ReadProcessMemory`, `WriteProcessMemory`, `VirtualAllocEx`, `CreateRemoteThread`, or `LoadLibrary` injection.
   - Never hooks DirectX (`d3d11.dll` / `dxgi.dll`), Vulkan, or OpenGL.
   - Never enumerates or probes `r5apex.exe` or game window handles (`FindWindow`, `GetForegroundWindow`, `GetWindowThreadProcessId` are completely absent from the binary).
2. **Shrink-Wrapped Micro-Window Footprint (`46×46 px` default)**:
   - External cheat/ESP overlays require a **full-screen** transparent `WS_EX_LAYERED | WS_EX_TRANSPARENT` window matching the game's resolution (`1920×1080` / `2560×1440`), which is a primary anti-cheat overlay detection heuristic.
   - This app dynamically shrink-wraps its window strictly around the active reticle (e.g., **`46×46 px`** for the default cross — less than `0.1%` of a 1080p screen, capped at `240×240 px` max), making full-viewport rendering physically impossible.
3. **Zero Low-Level Input Hooks or Synthetic Input**:
   - Does **not** use `SetWindowsHookEx` (`WH_KEYBOARD_LL` / `WH_MOUSE_LL`), `GetAsyncKeyState` polling, or `SendInput` / `mouse_event`.
   - Uses only standard Windows `RegisterHotKey` (`F8` / `F9` / `F10`), the same OS shortcut API used by Discord, ShareX, and Spotify.
4. **Zero Background Z-Order Fighting Loops**:
   - Does **not** run continuous `SetWindowPos(HWND_TOPMOST)` timer loops while you play. Window positioning updates only when you change settings or when Windows fires `DisplaySettingsChanged`.
5. **Standard User Privilege (`asInvoker`, `uiAccess="false"`)**:
   - Embedded Win32 manifest explicitly runs without Administrator elevation and without UIPI bypass (`uiAccess="false"`), ensuring Windows OS security boundaries prevent any privileged handle access to protected game processes.

### Safe Usage Best Practices
- **Run normally (do NOT select "Run as Administrator")**: Running at standard user privilege (`asInvoker`) is both all you need for **Borderless Window** mode and strictly safer around kernel anti-cheats.
- **Set Display Mode to Borderless Window**: Exclusive Fullscreen bypasses the Windows Desktop Window Manager (DWM); **Borderless Window** lets Windows composite desktop widgets cleanly on top with modern DX11/DX12 flip-model presentation.
- **Verify anytime**: Run `powershell -ExecutionPolicy Bypass -File .\verify-safety.ps1` to audit the source code, compiled PE binary imports/manifest, and runtime window footprint yourself.

---

## Customization Features

- **Colors & Contrast**: 8 instant competitive color swatches (Cyber Cyan, Neon Green, Crimson Red, Magenta, Optic Yellow, Solar Orange, Pure White, Electric Blue), custom `#RRGGBB` hex input, RGB sliders, and Master Opacity.
- **Crosshair Arms / Lines**: Toggle lines, **T-Crosshair mode** (hides top line for clear long-range recoil/bullet-drop sightlines), Length, Thickness, Center Gap, and Rotation (`0°` standard `+` up to `45°` `X` hitmarker style).
- **Center Dot**: Independent toggle and diameter control (`1–20 px`).
- **Outer Circle / Spread Ring**: Adjustable radius and stroke thickness for shotgun & hipfire spread reference.
- **High-Contrast Outline**: Configurable thickness, color, and opacity so bright snow, sky, or zone glare never washes out your aim point.
- **Live Map Lighting Tester**: Preview your crosshair live against **Dark**, **Snow**, **Sky**, and **Foliage** backdrops before queuing into a match.
- **Multi-Monitor & Sub-Pixel Alignment**: Per-monitor DPI-aware centering with `-250` to `+250 px` X/Y fine-tune offsets and `-1 / 0 / +1 px` nudge controls.
- **6 Built-in Presets + Squad Share Codes**:
  - *Pro Cyan (AR / SMG)* · *Precision Dot (Marksman / Pistol)* · *Headshot T-Cross* · *Shotgun Hipfire Ring* · *Hitmarker X-Cross* · *Micro Tight Plus*
  - Save unlimited custom profiles to `settings.json`, plus one-click **Copy Share Code** / **Import Clipboard** JSON sharing.

### In-Game Global Hotkeys
| Hotkey | Action |
| :--- | :--- |
| **`F8`** | Show / Hide Crosshair Overlay |
| **`F9`** | Cycle Saved Crosshair Presets Mid-Game |
| **`F10`** | Open / Hide Customizer Studio Window |

---

## Quick Start (Zero Installs Required)

Every Windows 10 & Windows 11 PC already includes the `.NET Framework 4.x` compiler pre-installed:

1. **Clone or Download** this repository.
2. **Launch in one click**: Double-click `run.bat` (compiles `dist\CrosshairStudio.exe` in under 1 second on first launch and opens the Studio).
3. **Set Game to Borderless Window**: In your game's Video Settings, set **Display Mode → Borderless Window**, customize your reticle, and press `F10` to minimize the Studio to your Windows System Tray!

---

## Project Structure

```text
├── gamebar-extension/                # UWP Xbox Game Bar Widget (Exclusive Fullscreen Mode)
│   ├── Package.appxmanifest          # microsoft.gameBarUIExtension (Pinning + Transparency)
│   ├── CrosshairWidgetPage.xaml/.cs  # Auto-centered click-through Game Bar reticle + live sync
│   └── CrosshairGameBarWidget.csproj # UWP AppContainer project (Microsoft.Gaming.XboxGameBar)
├── src/
│   ├── app.manifest                  # Standard-user (asInvoker, uiAccess=false) Win32 manifest
│   ├── Program.cs                    # Entry point, single-instance guard, system tray & hotkeys
│   ├── Properties/AssemblyInfo.cs    # Win32 PE VERSIONINFO metadata (v1.1.0.0)
│   ├── Models/CrosshairConfig.cs     # Reticle settings, dynamic tight bounding-box & presets
│   ├── Native/Win32Interop.cs        # Minimal Win32 P/Invoke (click-through, RegisterHotKey, DPI)
│   ├── Rendering/CrosshairRenderer.cs# Shared 1:1 vector reticle renderer (overlay & preview)
│   ├── Services/
│   │   ├── ConfigService.cs          # JSON persistence (settings.json) & clipboard share codes
│   │   └── GameBarSyncServer.cs      # Loopback (127.0.0.1:47832) real-time Game Bar sync
│   └── UI/
│       ├── OverlayWindow.cs          # Shrink-wrapped micro-window reticle widget
│       └── CustomizerWindow.cs       # Dark-themed real-time customization studio
├── CrosshairStudio.csproj            # Visual Studio / MSBuild project file
├── build.ps1 / build.bat             # Zero-dependency PowerShell / Batch build scripts
├── install-fullscreen-extension.ps1  # One-click Exclusive Fullscreen Game Bar Widget installer
├── verify-safety.ps1                 # Static, PE binary, manifest & runtime EAC safety auditor
└── run.bat                           # One-click build-if-needed & launch helper
```

## License

Released under the [MIT License](LICENSE).
