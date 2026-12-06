# WinSnow

A lightweight, native **.NET 10 / WPF** desktop snow overlay for Windows inspired by Festivitas.

## Features
- **Window-Edge Snow Settling:** Snow accumulates along the exposed top edges of open app windows (occlusion-aware via Win32/DWM) and tumbles down when windows are minimized or closed.
- **Taskbar Snow Piles & Shoveling:** Snow builds up along the taskbar and can be scooped/flung with your mouse cursor.
- **Cursor Parting:** Falling snowflakes dynamically part around your pointer.
- **Interactive Snowmen:** Build snowmen from the tray menu or Settings—they waddle, blink, track your cursor, wave, hop, and toss playful snowballs.
- **Customizable Physics:** Adjust snow rate, flake size, opacity, fall speed, wind direction/strength, and max pile height in real time.
- **Multi-Monitor & Weather Automation:** Supports all displays with per-monitor DPI scaling, plus optional Open-Meteo weather auto-snow and CLI triggers (`--on`, `--off`, `--toggle`, `--clear`, `--snowman`, `--settings`).

## Build & Run
```powershell
dotnet build WinSnow.csproj -c Release
dotnet run --project WinSnow.csproj -c Release
```
