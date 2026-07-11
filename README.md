# BorderFX

Neon window border customizer for Windows 11. Recolors the border around every open app window using the native DWM per-window border API — no hooks, no injection, no overlays. Runs quietly from the system tray.

## Tutorial

![BorderFX tutorial preview](media/tutorial-preview.gif)

Full walkthrough video: [media/tutorial.mp4](media/tutorial.mp4)

<video src="media/tutorial.mp4" controls width="700"></video>

> **GitHub tip:** GitHub doesn't play repo-relative videos inline. To get an embedded player on your GitHub README, open the README in GitHub's web editor and drag `media/tutorial.mp4` into it — GitHub uploads it and inserts an auto-embedding link. The GIF preview above renders inline everywhere either way.

## Requirements (Or run the exe in realeses)

- Windows 11 (build 22000+) — Windows 10 does not expose `DWMWA_BORDER_COLOR`
- .NET 10 SDK to build

## Build the installer (no Inno Setup needed)

Run `build-setup.bat` from the project root. It publishes BorderFX as a self-contained single-file EXE, embeds it inside a native C# installer (`setup/` project), and drops the result at:

```
dist\BorderFX-Setup.exe
```

The installer is a dark-themed WinForms app of its own:

- installs to `%LocalAppData%\Programs\BorderFX` by default (no admin needed), path is changeable
- optional Start Menu shortcut, desktop shortcut, and launch-at-startup
- registers in Settings > Apps > Installed apps with a working uninstaller (`uninstall.exe --uninstall`)
- uninstall kills the app, removes shortcuts + startup entry + settings, and deletes itself

### Alternative: Inno Setup

`build-installer.bat` still exists if you prefer Inno. It now checks Program Files, `%LocalAppData%\Programs\Inno Setup 6` (per-user installs), and PATH before giving up.

## Build without any installer

```
cd src
dotnet build -c Release
```

Run `bin\Release\net10.0-windows\BorderFX.exe`

Standalone single-file EXE:

```
cd src
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

Output: `bin\Release\net10.0-windows\win-x64\publish\BorderFX.exe`

## Features

**Effects for all windows** (native DWM border color):

- **Static** — one solid color
- **Rainbow** — full-spectrum hue cycle
- **Wave** — rainbow with a per-window hue offset
- **Pulse** — primary color breathing to black
- **Breathe** — fade between primary and secondary
- **Strobe** — hard flashing between primary and secondary
- **Gradient** — cycles through your own list of up to 10 colors
- **Heartbeat** — double-thump pulse
- **Fire** — flickering ember tones
- **Aurora** — slow drifting northern-lights hues
- **Neon Flicker** — faulty-neon random dropouts
- **Color Jump** — snaps to a random color every beat

**Focus FX** (drawn on a click-through overlay around the focused window):

- **Ripple** — glowing rings ripple outward around the window in circles
- **Comet** — a bright comet with a fading tail orbits the border
- **Dual Comet** — two comets chase each other
- **Spectrum Ring** — a rainbow marches around the perimeter
- **Sparkle** — glints twinkle along the border

**Controls:**

- Effect grid with hover tooltips and a live description of the selected effect
- Speed, Thickness (with one-click reset to default), and Glow sliders
- 8 neon presets + full pickers for primary / secondary / active colors
- Custom gradient editor (click to edit a color, right-click to remove, + to add)
- Optional focused-window color override
- Live animated preview, launch-at-startup toggle, instant reset to stock Windows borders
- Settings persist to `%AppData%\BorderFX\settings.json`

**Note on thickness:** Windows fixes the native border at 1px, so the Thickness slider applies to the Focus FX overlay effects (Ripple, Comet, Dual Comet, Spectrum Ring, Sparkle), where BorderFX draws its own border and can make it as chunky as you like.

## Notes

- Windows belonging to elevated (admin) processes can't be recolored unless BorderFX is also run elevated — the DWM call is simply ignored for them.
- The border only renders where Windows normally draws one (the 1px window outline). Thickness is controlled by DWM and can't be changed per-window.
- Everything is local. No network calls, no telemetry.
