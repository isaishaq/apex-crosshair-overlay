# Crosshair Overlay Studio

A lightweight, native Windows click-through **Crosshair Overlay & Real-Time Customizer** designed for **Apex Legends** and competitive FPS games, specifically engineered with a **non-invasive desktop widget architecture** to stay safe alongside **Easy Anti-Cheat (EAC)**.

Built with native **WPF + Win32 Interop** (`~60 KB` standalone binary, zero external dependencies, zero Electron bloat) so it compiles and runs out-of-the-box on any Windows 10 or Windows 11 PC.

---

## Easy Anti-Cheat (EAC) Safety Architecture

Unlike invasive game overlays that hook DirectX/DXGI or full-screen transparent windows that trigger external ESP heuristics, **Crosshair Overlay Studio** enforces strict anti-cheat boundaries (auditable anytime via `.\verify-safety.ps1`):

1. **Zero Process, Memory, or Graphics Hooking**:
   - Never imports or calls `OpenProcess`, `ReadProcessMemory`, `WriteProcessMemory`, `VirtualAllocEx`, `CreateRemoteThread`, or `LoadLibrary` injection.
   - Never hooks DirectX (`d3d11.dll` / `dxgi.dll`), Vulkan, or OpenGL.
   - Never enumerates or probes `r5apex.exe` or game window handles (`FindWindow`, `GetForegroundWindow`, `GetWindowThreadProcessId` are completely absent from the binary).
2. **Shrink-Wrapped Micro-Window Footprint (`46×46 px` default)**:
   - External cheat/ESP overlays require a **full-screen** transparent `WS_EX_LAYERED | WS_EX_TRANSPARENT` window matching the game's resolution (`1920×1080` / `2560×1440`), which is a primary anti-cheat overlay detection heuristic.
   - This app dynamically shrink-wraps its window strictly around the active reticle (e.g., **`46×46 px`** for the default cross—less than `0.1%` of a 1080p screen, capped at `240×240 px` max), making full-viewport rendering physically impossible.
3. **Zero Low-Level Input Hooks or Synthetic Input**:
   - Does **not** use `SetWindowsHookEx` (`WH_KEYBOARD_LL` / `WH_MOUSE_LL`), `GetAsyncKeyState` polling, or `SendInput` / `mouse_event`.
   - Uses only standard Windows `RegisterHotKey` (`F8` / `F9` / `F10`), the same OS shortcut API used by Discord, ShareX, and Spotify.
4. **Zero Background Z-Order Fighting Loops**:
   - Does **not** run continuous `SetWindowPos(HWND_TOPMOST)` timer loops while you play. Window positioning updates only when you change settings or when Windows fires `DisplaySettingsChanged`.
5. **Standard User Privilege (`asInvoker`, `uiAccess="false"`)**:
   - Embedded Win32 manifest explicitly runs without Administrator elevation and without UIPI bypass (`uiAccess="false"`), ensuring Windows OS security boundaries prevent any privileged handle access to protected game processes.

### Safe Usage Best Practices
- **Run normally (do NOT select "Run as Administrator")**: Running at standard user privilege (`asInvoker`) is both all you need for **Borderless Window** mode and strictly safer around kernel anti-cheats.
- **Set Apex Legends to Borderless Window**: Exclusive Fullscreen bypasses the Windows Desktop Window Manager (DWM); **Borderless Window** lets Windows composite desktop widgets cleanly on top with modern DX11/DX12 flip-model presentation.
- **Verify anytime**: Run `powershell -ExecutionPolicy Bypass -File .\verify-safety.ps1` to audit the source code, compiled PE binary imports/manifest, and runtime window footprint yourself.

---

## Features

- **Real-Time Customization Studio**:
  - **Colors & Contrast**: 8 instant competitive color swatches, custom `#RRGGBB` hex input, RGB sliders, and Master Opacity.
  - **Crosshair Arms / Lines**: Toggle lines, **T-Crosshair mode** (hides top line for unobstructed headshot/recoil tracking), Length, Thickness, Center Gap, and Rotation (`0°` standard `+` up to `45°` `X` hitmarker style).
  - **Center Dot**: Independent toggle and diameter control (`1–20 px`).
  - **Outer Circle / Spread Ring**: Great for shotgun / hipfire spread reference.
  - **High-Contrast Outline**: Configurable thickness, color, and opacity so bright snow (World's Edge) or bright sky (Olympus) never washes out your reticle.
  - **Map Lighting Preview**: Test your reticle live against Dark, Snow, Sky, and Foliage backdrops inside the Studio.
  - **Multi-Monitor & Sub-Pixel Alignment**: Per-monitor DPI-aware centering with `-250` to `+250 px` X/Y fine-tune offsets and `-1 / 0 / +1 px` nudge controls.
- **Built-in Presets & Share Codes**:
  - Ships with 6 presets (*Pro Cyan*, *Precision Dot*, *Headshot T-Cross*, *Shotgun Hipfire Ring*, *Hitmarker X-Cross*, *Micro Tight Plus*).
  - Save unlimited custom profiles to `settings.json`, plus one-click **Copy Share Code** / **Import Clipboard** JSON sharing.
- **In-Game Global Hotkeys & System Tray**:
  - `F8` — Show / Hide Crosshair Overlay
  - `F9` — Cycle Saved Presets on the fly mid-match
  - `F10` — Open / Hide Customizer Studio Window

---

## Quick Start (Zero Dependencies Needed)

1. **Build & Run in one click**:
   Double-click `run.bat` (or run `.\build.ps1 -RunTest` in PowerShell to compile `dist\CrosshairStudio.exe` and run the EAC safety audit).
2. **In-Game Display Setup**:
   In **Settings → Video → Display Mode**, select **Borderless Window**.

---

## Project Structure

```text
├── src/
│   ├── app.manifest                  # Standard-user (asInvoker, uiAccess=false) Win32 manifest
│   ├── Program.cs                    # Entry point, single-instance guard, system tray & hotkeys
│   ├── Properties/AssemblyInfo.cs    # Win32 PE VERSIONINFO metadata (v1.1.0.0)
│   ├── Models/CrosshairConfig.cs     # Reticle settings, dynamic tight bounding-box & presets
│   ├── Native/Win32Interop.cs        # Minimal Win32 P/Invoke (click-through, RegisterHotKey, DPI)
│   ├── Rendering/CrosshairRenderer.cs# Shared 1:1 vector reticle renderer (overlay & preview)
│   ├── Services/ConfigService.cs     # JSON persistence (settings.json) & clipboard share codes
│   └── UI/
│       ├── OverlayWindow.cs          # Shrink-wrapped micro-window reticle widget
│       └── CustomizerWindow.cs       # Dark-themed real-time customization studio
├── CrosshairStudio.csproj            # Visual Studio / MSBuild project file
├── build.ps1 / build.bat             # Zero-dependency PowerShell / Batch build scripts
├── verify-safety.ps1                 # Static, PE binary, manifest & runtime EAC safety auditor
└── run.bat                           # One-click build-if-needed & launch helper
```

## License

Released under the [MIT License](LICENSE).
