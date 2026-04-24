# SmackBook 🖐️

**SmackBook** is a tiny Windows tray app inspired by the classic macOS [SmackBook Pro](https://www.youtube.com/watch?v=C5kB3PwPsTA). It uses your laptop's built-in accelerometer to detect a physical side-smack and switches Windows virtual desktops in response — no keyboard shortcut needed.

Smack the **left side** → go to the previous desktop  
Smack the **right side** → go to the next desktop

---

## Requirements

- Windows 10 (build 19041+) or Windows 11
- A laptop with an accelerometer / motion sensor (most modern laptops have one — check Device Manager → Sensors)
- [.NET 9 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) *(only needed if you run the compiled binary without self-contained publish)*

---

## Quick start

### Run from source

```powershell
git clone https://github.com/your-username/smackbook
cd smackbook
dotnet run
```

### Build a standalone exe

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The resulting `SmackBook.exe` in `bin\Release\net9.0-windows10.0.19041.0\win-x64\publish\` runs without installing .NET.

---

## Usage

SmackBook starts minimised to the **system tray**. Look for the blue ◀▶ icon near the clock.

**Right-click** the tray icon to access all options:

| Menu item | Description |
|---|---|
| **Enabled** *(checkbox)* | Toggle smack detection on/off without quitting |
| **Sensitivity → Low** | 0.05 G — barely touch the side |
| **Sensitivity → Medium** *(default)* | 0.10 G — gentle tap |
| **Sensitivity → High** | 0.30 G — firm smack |
| **Calibrate…** | Opens the calibration wizard (see below) |
| **Quit SmackBook** | Exit the application |

### Enable / Disable

Click **Enabled** in the menu to pause detection temporarily (e.g. when on a call or carrying your laptop). The tray tooltip will show **PAUSED**. Click again to resume.

---

## Calibration

Because every laptop and every person's smacking style is different, SmackBook includes a guided calibration wizard.

1. Right-click the tray icon → **Calibrate…**
2. A window opens showing a **live accelerometer bar**. The dashed lines show the current threshold.
3. Click **▶ Start Recording**.
4. Smack the left and right sides of your laptop several times, as you naturally would.
5. Click **■ Stop**.
6. SmackBook analyses your smacks and suggests a threshold at **70 % of your weakest smack** — strong enough to catch real smacks while ignoring normal movement.
7. Click **Apply & Close** — the calibrated value is stored as the **Medium** preset and activated immediately.

> **Tip:** During calibration, desktop-switching is automatically paused so you won't accidentally change desktops.

---

## How it works

1. **Sensor** — `Windows.Devices.Sensors.Accelerometer` (WinRT API) polls at ~60 Hz.
2. **Detection** — if the raw X-axis reading exceeds the threshold, a smack is registered. Direction is determined by the sign (`+` = right, `−` = left).  
   Using the raw value (not a derivative) prevents the oscillation bounce-back that would cause a right smack to trigger a false left smack.
3. **Cooldown** — a configurable 800 ms cooldown prevents a single physical smack from triggering multiple desktop switches.
4. **Switching** — `Win + Ctrl + ←/→` is sent via `keybd_event` (user32.dll).

---

## Settings

SmackBook saves your threshold automatically to:

```
%APPDATA%\SmackBook\settings.json
```

Your sensitivity preference (including calibrated values) is restored every time the app starts. To reset to defaults, delete that file.

---

## Auto-start with Windows

To launch SmackBook automatically at login:

1. Press `Win + R` → type `shell:startup` → Enter
2. Create a shortcut to `SmackBook.exe` in the folder that opens

---

## Threshold reference

| Preset | Threshold | Typical use |
|---|---|---|
| Low | 0.05 G | Very light touch, fingertip tap |
| Medium *(default)* | 0.10 G | Gentle tap with knuckle |
| High | 0.30 G | Firm smack |
| Calibrated | varies | Based on your actual smacking style |

---

## Project structure

```
SmackBook.csproj       — project file (.NET 9, WinForms, WinRT sensors)
Program.cs             — entry point, tray icon & menu
SmackDetector.cs       — threshold logic, cooldown, pause flag
NativeMethods.cs       — P/Invoke declarations for keybd_event
TrayIconHelper.cs      — generates the blue ◀▶ tray icon at runtime
CalibrationForm.cs     — calibration wizard with live accelerometer bar
Settings.cs            — load/save threshold to %APPDATA%\SmackBook\settings.json
nuget.config           — uses nuget.org only (bypasses corporate feeds)
```

---

## License

MIT — do whatever you like with it.
