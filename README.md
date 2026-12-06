# ❄️ WinSnow

<p align="center">
  <strong>A lightweight, native .NET 10 / WPF desktop snow &amp; winter physics overlay for Windows 11</strong><br/>
  Inspired by macOS <em>Festivitas</em> — engineered with Win32/DWM window tracking, interactive snowmen, ice crystals, and a snowplow truck.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?logo=dotnet&logoColor=white" alt=".NET 10 WPF"/>
  <img src="https://img.shields.io/badge/Platform-Windows%2011%20(x64)-0078D6?logo=windows&logoColor=white" alt="Windows 11"/>
  <img src="https://img.shields.io/badge/Release-v1.1.0-22C55E" alt="Release v1.1.0"/>
  <img src="https://img.shields.io/badge/Multi--Monitor-Per--Monitor%20DPI%20V2-38BDF8" alt="Per-Monitor DPI"/>
</p>

---

## ✨ Features

| Feature | Description |
|---|---|
| 🪟 **Window-Edge Accumulation** | Occlusion-aware Win32/DWM (`DWMWA_EXTENDED_FRAME_BOUNDS`) tracking lets snow settle only on exposed top edges of open windows—and tumble down when minimized or closed. |
| 🚜 **Snowplow Truck Clearing** | Clearing snow dispatches an animated amber snowplow with a blinking beacon across your taskbar, scooping snow piles into airborne sprays while snowmen hop out of the way. |
| ⛄ **Interactive Snowmen** | Snowmen waddle along the taskbar, blink, track your cursor, tip their hats &amp; blush when hovered, do a 360° flip on fast swipes, and have snowball fights with each other. |
| ❄️ **Roll &amp; Build Snowmen** | Spawn rollable snowballs (`Roll Snowball`) and push them with your cursor—combine **3 snowballs** to merge them into a brand-new Snowman, or spawn a **1.55× Stronger Snowman**. |
| 🧊 **Idle Ice Crystals (Icicles)** | Translucent icicles grow downward along the top edge of your screen when idle. Swipe them with your cursor to snap them off and watch them shatter on the snow below. |
| 🏠 **Cozy Cabin &amp; Gingerbread Man** | Features a glowing snowy cabin on the taskbar and wandering animated Gingerbread Men. |
| 🖱️ **Cursor Parting &amp; Carving** | Falling flakes dynamically part around your pointer, and moving your cursor through the bottom snowbank carves/shovels trails. |
| 🌦️ **Weather Auto-Snow** | Optional Open-Meteo integration automatically turns snow on when your local forecast predicts snow. |

---

## 🎮 Controls & CLI Automation

Double-click or right-click the **WinSnow** snowflake icon in the Windows system tray to open **Settings** or trigger actions:

```powershell
# Single-instance named-pipe CLI commands (works with Task Scheduler, PowerToys, Stream Deck)
WinSnow.exe --on           # Enable snowfall
WinSnow.exe --off          # Pause snowfall
WinSnow.exe --toggle       # Toggle snowfall on/off
WinSnow.exe --clear        # Dispatch snowplow truck & shed window snow
WinSnow.exe --snowball     # Spawn a rollable snowball
WinSnow.exe --snowman      # Build a snowman
WinSnow.exe --gingerbread  # Add a gingerbread man
WinSnow.exe --settings     # Open the Settings window
```

Settings are persisted automatically to `%APPDATA%\WinSnow\settings.json`.

---

## 🏗️ Architecture

```text
WinSnow/
├── Models/AppSettings.cs          # JSON-persisted physics & appearance settings
├── Platform/
│   ├── Win32Interop.cs            # WS_EX_TRANSPARENT click-through & DWM P/Invoke
│   └── WindowTracker.cs           # Background z-order occlusion-aware ledge scanner
├── Simulation/SnowSimulation.cs   # Particles, heightmaps, snowmen, icicles, snowplow
├── SnowCanvas.cs                  # Hardware-accelerated DrawingContext renderer
├── OverlayWindow.xaml(.cs)        # Per-monitor DPI-aware transparent overlay window
├── SnowOverlayManager.cs          # Multi-monitor lifecycle & 90 ms background tracker
├── Services/
│   ├── TrayService.cs             # Programmatic snowflake tray icon & menu
│   └── WeatherService.cs          # Open-Meteo geocoding & WMO snow-code polling
└── SettingsWindow.xaml(.cs)       # Live dark-mode physics & automation controls
```

---

## 🚀 Download or Build from Source

### Option 1: Download Prebuilt Binary
Grab `WinSnow.exe` (self-contained single-file) or `WinSnow-v1.1.0-win-x64.zip` from the [**Latest GitHub Release**](https://github.com/0-Name-Alex/WinSnow/releases/latest).

### Option 2: Build & Run Locally (`.NET 10 SDK`)
```powershell
git clone https://github.com/0-Name-Alex/WinSnow.git
cd WinSnow
dotnet build WinSnow.csproj -c Release
dotnet run --project WinSnow.csproj -c Release
```

### Publish Self-Contained Single-File `.exe`
```powershell
dotnet publish WinSnow.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```
