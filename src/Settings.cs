using System;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace Caffeinate
{
    /// <summary>The last choices, kept in %APPDATA%\Caffeinate\settings.txt.</summary>
    public sealed class Settings
    {
        public const int Custom = -1;
        public const int NoLimit = 0;
        public static readonly int[] Presets = { 15, 30, 60, 120, 240, 480, NoLimit, Custom };

        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Caffeinate", "settings.txt");

        public AwakeMode Mode = AwakeMode.ComputerAndMonitor;
        /// <summary>One of <see cref="Presets"/>.</summary>
        public int Duration = 120;
        public int CustomHours = 1;
        public int CustomMinutes = 30;

        public int Minutes => Duration == Custom ? CustomHours * 60 + CustomMinutes : Duration;

        public static bool IsValidCustom(int hours, int minutes) =>
            hours >= 0 && hours <= 99 && minutes >= 0 && minutes <= 59 && hours + minutes > 0;

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                int hours = s.CustomHours, minutes = s.CustomMinutes;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    var parts = line.Split('=');
                    if (parts.Length != 2 || !int.TryParse(parts[1], out int value)) continue;
                    switch (parts[0])
                    {
                        case "monitor": s.Mode = value == 0 ? AwakeMode.ComputerOnly : AwakeMode.ComputerAndMonitor; break;
                        case "duration": if (Presets.Contains(value)) s.Duration = value; break;
                        case "customHours": hours = value; break;
                        case "customMinutes": minutes = value; break;
                    }
                }
                if (IsValidCustom(hours, minutes))
                {
                    s.CustomHours = hours;
                    s.CustomMinutes = minutes;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Unreadable preferences are not worth stopping for: use the defaults.
            }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, new[]
                {
                    "monitor=" + (Mode == AwakeMode.ComputerAndMonitor ? 1 : 0),
                    "duration=" + Duration,
                    "customHours=" + CustomHours,
                    "customMinutes=" + CustomMinutes
                });
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // The choice still applies now; it just won't be remembered.
            }
        }
    }

    /// <summary>The "Start with Windows" entry for the current user.</summary>
    public static class StartWithWindows
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "Caffeinate";

        private static string Command =>
            "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\" --tray";

        public static bool Enabled
        {
            get
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return key?.GetValue(Name) != null;
            }
            set
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) key.SetValue(Name, Command);
                    else key.DeleteValue(Name, false);
                }
            }
        }

        /// <summary>Points the entry at this file if the .exe it names was moved or deleted.</summary>
        public static void RefreshPath()
        {
            string command;
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                command = key?.GetValue(Name) as string;
            if (command == null) return;
            var parts = command.Split('"');
            if (parts.Length < 2 || !File.Exists(parts[1])) Enabled = true;
        }
    }
}
