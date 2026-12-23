using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace Caffeinate
{
    /// <summary>The colors for one state: off, computer only, or computer and monitor.</summary>
    public sealed class Palette
    {
        public Color Main, On, Soft, Track, InkLight, InkDark;

        public static readonly Palette Off = Make("#6F5E53", "#FFFFFF", "#E3D8CF", "#8F7D71", "#4A3D35", "#E0D5CD");
        public static readonly Palette ComputerOnly = Make("#1F5F50", "#FFFFFF", "#B4D9CD", "#4A8E7D", "#1F5F50", "#8FD0BE");
        public static readonly Palette ComputerAndMonitor = Make("#CF8A2B", "#2F1B04", "#3F2406", "#E3B36C", "#6B430A", "#EDBE7C");

        public static Palette For(AwakeMode mode) =>
            mode == AwakeMode.ComputerAndMonitor ? ComputerAndMonitor : ComputerOnly;

        public static Palette For(KeepAwake awake) => awake.IsOn ? For(awake.Mode) : Off;

        private static Palette Make(string main, string on, string soft, string track, string inkLight, string inkDark) =>
            new Palette
            {
                Main = Theme.Parse(main),
                On = Theme.Parse(on),
                Soft = Theme.Parse(soft),
                Track = Theme.Parse(track),
                InkLight = Theme.Parse(inkLight),
                InkDark = Theme.Parse(inkDark)
            };
    }

    /// <summary>Publishes the current colors as resources that the XAML binds to.</summary>
    public static class Theme
    {
        public static void Apply(KeepAwake awake)
        {
            bool dark = IsDark();
            var state = Palette.For(awake);
            var next = Palette.For(awake.Mode);

            Set("StateBrush", state.Main);
            Set("OnStateBrush", state.On);
            Set("SoftBrush", state.Soft);
            Set("TrackBrush", state.Track);
            Set("InkBrush", dark ? state.InkDark : state.InkLight);
            var tint = dark ? state.Track : state.Main;
            tint.A = (byte)(dark ? 64 : 40);
            Set("TintBrush", tint);

            // The start button previews the color it switches to.
            Set("StartBrush", next.Main);
            Set("OnStartBrush", next.On);

            Set("SurfaceBrush", dark ? "#242120" : "#FFFFFF");
            Set("MenuBrush", dark ? "#2D2A28" : "#FFFFFF");
            Set("TextBrush", dark ? "#F3EFEC" : "#1F1B18");
            Set("SubtextBrush", dark ? "#B9AFA8" : "#6B625B");
            Set("LineBrush", dark ? "#4A4440" : "#D9D2CC");
            Set("HoverBrush", dark ? "#3B3734" : "#F2EEEA");
            Set("ErrorBrush", dark ? "#FF9E94" : "#B3261E");
        }

        public static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);

        private static bool IsDark()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
        }

        private static void Set(string name, string hex) => Set(name, Parse(hex));

        private static void Set(string name, Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            Application.Current.Resources[name] = brush;
        }
    }
}
