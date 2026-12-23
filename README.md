# Caffeinate

A small Windows tray app that keeps the computer, or the computer and monitor, awake for a set time.

**[Download Caffeinate.exe](https://github.com/msherman123/Caffeinate/releases/latest/download/Caffeinate.exe)** and run it. It is a single file with nothing to install, and uses the .NET Framework 4.8 that is part of Windows 11. It isn't code-signed, so Windows may show a warning the first time.

| Color | State |
|---|---|
| Coffee | Off, normal Windows sleep settings |
| Teal | Computer stays awake, monitor may turn off |
| Amber | Computer and monitor stay awake |

- Left-click the tray icon to open the window, right-click it for the menu.
- Closing the window leaves the app in the tray. **Exit** in the menu ends it.
- `Caffeinate.exe --tray` starts without opening the window. "Start with Windows" uses this.
- Preferences are in `%APPDATA%\Caffeinate\settings.txt`.

It only stops automatic sleep. Choosing Sleep, the power button and closing a laptop lid still work as usual.

## Building

Needs the .NET SDK. This writes `dist\Caffeinate.exe`:

```powershell
dotnet build -c Release
```

After changing the cup or its colors in `src\CupIcon.cs`, redraw the `.exe` icon with `powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1`.
