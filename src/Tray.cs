using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Caffeinate
{
    /// <summary>The icon by the clock and its right-click menu.</summary>
    public sealed class Tray : IDisposable
    {
        private const string ClockGlyph = "\uE823", CheckGlyph = "\uE73E", StopGlyph = "\uE71A",
            WindowGlyph = "\uE8A7", ExitGlyph = "\uE711";

        private readonly Forms.NotifyIcon _icon = new Forms.NotifyIcon();
        private IntPtr _iconHandle;

        public Tray()
        {
            _icon.MouseUp += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left) App.Current.ShowWindow();
                if (e.Button == Forms.MouseButtons.Right) OpenMenu();
            };
        }

        public void UpdateState()
        {
            var awake = App.Current.Awake;
            var palette = Palette.For(awake);
            var png = CupIcon.ToPng(CupIcon.RenderTile(
                Forms.SystemInformation.SmallIconSize.Width, palette.Main, palette.On, awake.IsOn));
            using (var stream = new MemoryStream(png))
            using (var bitmap = new Bitmap(stream))
            {
                var old = _iconHandle;
                _iconHandle = bitmap.GetHicon();
                _icon.Icon = Icon.FromHandle(_iconHandle);
                if (old != IntPtr.Zero) DestroyIcon(old);
            }
            _icon.Text = "Caffeinate - " + StatusText();
            _icon.Visible = true;
        }

        public void Dispose()
        {
            _icon.Visible = false;
            _icon.Dispose();
            if (_iconHandle != IntPtr.Zero) DestroyIcon(_iconHandle);
        }

        private static string StatusText()
        {
            var awake = App.Current.Awake;
            if (!awake.IsOn) return "Off";
            return awake.EndUtc == null ? "On, no limit" : "On until " + App.Current.EndText();
        }

        // Built anew each time, so it always has the current colors and ticks.
        private static ContextMenu BuildMenu()
        {
            var app = App.Current;
            var menu = new ContextMenu
            {
                Style = (Style)app.FindResource("TrayMenu"),
                Placement = PlacementMode.MousePoint,
                Tag = StatusText()
            };
            AddDuration(menu, "Keep awake for 30 min", 30);
            AddDuration(menu, "Keep awake for 1 hour", 60);
            AddDuration(menu, "Keep awake for 2 hours", 120);
            AddDuration(menu, "Keep awake for 4 hours", 240);
            AddDuration(menu, "Keep awake, no limit", Settings.NoLimit);
            menu.Items.Add(new Separator());
            AddToggle(menu, "Keep monitor on too", app.Awake.Mode == AwakeMode.ComputerAndMonitor,
                on => app.SetMode(on ? AwakeMode.ComputerAndMonitor : AwakeMode.ComputerOnly));
            Add(menu, "Stop keeping awake", StopGlyph, app.Stop).IsEnabled = app.Awake.IsOn;
            menu.Items.Add(new Separator());
            AddToggle(menu, "Start with Windows", StartWithWindows.Enabled, on => StartWithWindows.Enabled = on);
            Add(menu, "Open Caffeinate", WindowGlyph, app.ShowWindow);
            Add(menu, "Exit", ExitGlyph, app.Shutdown);
            return menu;
        }

        private void OpenMenu()
        {
            var menu = BuildMenu();
            menu.IsOpen = true;
            // Without the focus, a tray menu stays open when you click somewhere else.
            if (PresentationSource.FromVisual(menu) is HwndSource source) SetForegroundWindow(source.Handle);
            menu.Focus(); // Lets Esc and the arrow keys work.
        }

        private static void AddDuration(ContextMenu menu, string text, int minutes) =>
            Add(menu, text, ClockGlyph, () => App.Current.Start(minutes));

        private static void AddToggle(ContextMenu menu, string text, bool isOn, Action<bool> changed)
        {
            var item = new MenuItem { Header = text, Tag = CheckGlyph, IsCheckable = true, IsChecked = isOn };
            // Not Click: screen readers can tick an item without clicking it.
            item.Checked += (s, e) => changed(true);
            item.Unchecked += (s, e) => changed(false);
            menu.Items.Add(item);
        }

        private static MenuItem Add(ContextMenu menu, string text, string glyph, Action action)
        {
            var item = new MenuItem { Header = text, Tag = glyph };
            item.Click += (s, e) => action();
            menu.Items.Add(item);
            return item;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr icon);
    }
}
