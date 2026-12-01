# ScreenPace

**Smart refresh rate and brightness for Windows. Smooth when you need it, power-efficient when you don't.**

ScreenPace sits in the notification area. It runs your monitor at a high refresh rate for games and drops it when you're idle or watching video, to save power. It can also dim the screen while you're away, which helps reduce OLED burn-in risk. Formerly called HzSwitcher.

`C#` `.NET 10` `WinForms` `Win32 API` `DDC/CI` `xUnit` `Inno Setup`

[![CI](https://github.com/Azrinfreeman/ScreenPace/actions/workflows/ci.yml/badge.svg)](https://github.com/Azrinfreeman/ScreenPace/actions/workflows/ci.yml)

[**⬇️ Download for Windows (v2.0.0)**](https://github.com/Azrinfreeman/ScreenPace/releases/latest) · Windows 10 or 11, x64 · .NET runtime included

| Main window | Tray menu |
| --- | --- |
| <img src="docs/screenshots/window.png" alt="ScreenPace Display page with refresh rate buttons, presets and a brightness slider" width="520"> | <img src="docs/screenshots/tray-menu.png" alt="ScreenPace tray menu with presets, brightness and automation options" width="200"> |

## Why I built it

I use an OLED screen, and I worry about leaving it on when I'm not looking at it.

- **OLED pixels wear out as they are used.** Each pixel makes its own light. Pixels that show the same thing for hours, like the taskbar, desktop icons or a game's on-screen display, wear faster than the rest and can leave a faint ghost image. That is burn-in.
- **Brightness speeds up the wear.** Brighter pixels carry more current and run hotter, so they age faster. Dimming the screen when nobody is watching cuts that wear.
- **The screen's own care routines need it to rest.** Most OLEDs run pixel refresh while in standby, so letting the display rest matters too.

I also want my PC to stay power-efficient. A high refresh rate is great in a game but wastes power on an idle desktop. ScreenPace lowers the refresh rate and brightness when I'm away and puts them back when I return.

## Features

| Area | What it does |
| --- | --- |
| Refresh rate | One-click switching from the tray or the window, with presets such as Gaming, Balanced and Battery saver |
| Auto power-saver | Lowers the refresh rate, and optionally brightness, when you're idle or a video plays with no input; never while a listed game is in front |
| Brightness | One slider for every monitor type, remembered per monitor |
| App profiles | A chosen refresh rate while a specific app is in front |
| Safety net | Checks every change and restores a safe refresh rate if something goes wrong, even after a crash |
| Always on top | Pin any window above others with a hotkey or a right-click on its title bar |
| Extras | Global hotkeys, multiple monitors, pause automation, and a diagnostics report that stays on your PC |

## Architecture

```mermaid
flowchart LR
    Tray["Tray menu and main window"] --> Services
    Hotkeys["Global hotkeys"] --> Services
    subgraph Services["Services"]
        Saver["Auto power-saver"] --> Display["Display service"]
        Profiles["App profiles"] --> Display
        Saver --> Brightness["Brightness service"]
        Safety["Safety net"] --> Display
    end
    Display --> Modes["Windows display modes"]
    Brightness --> DDC["DDC/CI: external monitors"]
    Brightness --> WMI["WMI: laptop panel"]
    Brightness --> Gamma["Software dimming: any monitor"]
    Services --> Store[("settings.json")]
```

The UI only talks to services, and services reach Windows through small wrappers in `Native/`. Interfaces in between let the tests run every service against fake displays, brightness and input.

## Design decisions and tradeoffs

| Decision | Why | Cost |
| --- | --- | --- |
| Three brightness methods, tried in order | Works on external monitors, laptop panels and anything else | Software dimming only darkens the picture and is labelled in the app |
| Saver brightness starts as "Unchanged" | The app never dims a screen unless you ask | OLED users must turn it on themselves |
| Every refresh change is checked, with a fallback rate | A bad mode never leaves the screen stuck, even after a crash | A little extra work on each change |
| The saver never runs while a listed game is in front | Games keep their full refresh rate | Games must be in the game list |
| Saver level and your own level are tracked separately | Your brightness comes back exactly when the saver ends | More state to restore after a crash |
| No brightness change at startup by default | Opening the app never surprises you | Restoring saved levels is an opt-in setting |

## Testing and current status

- **160 automated xUnit tests pass** (run on 1 December 2026), covering the services and the custom controls against fake displays and brightness.
- 2.0.0 is released with a Windows installer that upgrades HzSwitcher 1.8.0 and keeps its settings.
- **Known limits:** brightness over DDC/CI can be slow on some monitors, the refresh-rate list depends on the current resolution, and the installer is not code-signed, so SmartScreen will warn.

## Get started

**Use it:** download `ScreenPace-Setup-2.0.0.exe` from [Releases](https://github.com/Azrinfreeman/ScreenPace/releases/latest) and run it. Open ScreenPace from the Start menu, then left-click its tray icon. For OLED care, open **Automation**, turn on **Auto power-saver** and set **Saver brightness** below your usual level.

The [user guide](docs/USER_GUIDE.md) covers every setting, brightness methods, always on top, upgrading from HzSwitcher and building the installer.

**Build from source:** install the .NET 10 SDK, then run:

```powershell
dotnet build ScreenPace.csproj -c Debug
dotnet test tests\ScreenPace.Tests
```

## Trailer

[![Poster for the original HzSwitcher trailer](docs/poster.png)](docs/HzSwitcher-Trailer-55s.mp4)

The 55-second trailer was made before the rename, so it shows the old name HzSwitcher. It uses simulated display readings.

## Source map

| Folder | What is inside |
| --- | --- |
| `Services/` | Display, brightness, auto power-saver, profiles, safety net, settings and logging |
| `Native/` | Windows API wrappers for display modes, DDC/CI, gamma, input and windows |
| `UI/` | Main window, dialogs, theme, tray menu and custom dark controls |
| `tests/ScreenPace.Tests/` | xUnit tests for services and UI controls |
| `artifacts/installer/` | Inno Setup script for the installer |
| `docs/notes/` | Design and implementation notes from development |

Release history is in the [changelog](CHANGELOG.md).

## License

[MIT](LICENSE).
