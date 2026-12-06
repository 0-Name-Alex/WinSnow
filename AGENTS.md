# WinSnow — AI Agent Guide

Lightweight, native **.NET 10 / C# 14 / WPF** desktop snow overlay for Windows 11 with Win32/DWM window-edge accumulation, cursor shoveling/carving, interactive snowmen, ice crystals (icicles), and a snowplow truck.

## 1. Project Structure
- [`Models/AppSettings.cs`](Models/AppSettings.cs): Persisted user configuration (`%APPDATA%\WinSnow\settings.json`).
- [`Platform/Win32Interop.cs`](Platform/Win32Interop.cs) & [`Platform/WindowTracker.cs`](Platform/WindowTracker.cs): Z-order occlusion-aware top-edge window tracking (`DWMWA_EXTENDED_FRAME_BOUNDS`) running off the UI thread (`PeriodicTimer`).
- [`Simulation/SnowSimulation.cs`](Simulation/SnowSimulation.cs): Particle & heightmap physics (falling snow, window-edge drifts, minimize-fall shedding, taskbar snow piles, cursor parting/carving, snowplow truck, icicles/ice shards, rollable snowballs that merge into snowmen, interactive snowmen, and gingerbread men).
- [`SnowCanvas.cs`](SnowCanvas.cs): Hardware-accelerated `DrawingContext` renderer with frozen brushes/pens.
- [`OverlayWindow.xaml.cs`](OverlayWindow.xaml.cs) & [`SnowOverlayManager.cs`](SnowOverlayManager.cs): Per-monitor DPI-aware click-through topmost overlays (`WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`).
- [`Services/TrayService.cs`](Services/TrayService.cs), [`Services/WeatherService.cs`](Services/WeatherService.cs), [`SettingsWindow.xaml.cs`](SettingsWindow.xaml.cs), [`App.xaml.cs`](App.xaml.cs): System tray menu, Open-Meteo auto-snow, dark settings UI, and single-instance named-pipe CLI (`--on`, `--off`, `--toggle`, `--clear`, `--snowman`, `--snowball`, `--gingerbread`, `--settings`).

## 2. Build & Run Commands
- **Release build**: `dotnet build WinSnow.csproj -c Release`
- **Run**: `dotnet run --project WinSnow.csproj -c Release`
- **Single-file publish**: `dotnet publish WinSnow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish`
