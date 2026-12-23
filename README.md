# Caffeinate

A small Windows tray app that keeps the computer, or the computer and monitor, awake for a set time.

## Download

- **[Caffeinate-Setup.exe](https://github.com/msherman123/Caffeinate/releases/latest/download/Caffeinate-Setup.exe)** installs it with a Start menu entry. It needs no admin rights, and you can uninstall it from Windows Settings.
- **[Caffeinate.exe](https://github.com/msherman123/Caffeinate/releases/latest/download/Caffeinate.exe)** is the app on its own. Run it from anywhere, nothing to install.

It uses the .NET Framework 4.8 that is part of Windows 11. The files aren't code-signed, so Windows may show a warning the first time.

## Using it

| Color | State |
|---|---|
| Coffee | Off, normal Windows sleep settings |
| Teal | Computer stays awake, monitor may turn off |
| Amber | Computer and monitor stay awake |

- Left-click the tray icon to open the window, right-click it for the menu.
- Closing the window leaves the app in the tray. **Exit** in the menu ends it.
- `Caffeinate.exe --tray` starts without opening the window. "Start with Windows" uses this.
- `Caffeinate.exe --exit` closes a running copy. The installer uses this.
- Preferences are in `%APPDATA%\Caffeinate\settings.txt`.

It only stops automatic sleep. Choosing Sleep, the power button and closing a laptop lid still work as usual.

## Building

Needs the .NET SDK. This writes `dist\Caffeinate.exe`:

```powershell
dotnet build -c Release
```

To build the installer, `dist\Caffeinate-Setup.exe`, install [Inno Setup 6](https://jrsoftware.org/isinfo.php) and run its compiler:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\Caffeinate.iss
```

After changing the cup or its colors in `src\CupIcon.cs`, redraw the `.exe` icon with `powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1`.

## License

[MIT](LICENSE)
