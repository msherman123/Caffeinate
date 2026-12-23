using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace Caffeinate
{
    public partial class MainWindow : Window
    {
        private static readonly string[] DurationNames =
            { "15 min", "30 min", "1 hour", "2 hours", "4 hours", "8 hours", "No limit", "Custom" };

        public MainWindow()
        {
            InitializeComponent();
            for (int i = 0; i < Settings.Presets.Length; i++)
            {
                var chip = new RadioButton
                {
                    Style = (Style)FindResource("Chip"),
                    GroupName = "Duration",
                    Content = DurationNames[i],
                    Tag = Settings.Presets[i],
                    Margin = new Thickness(3)
                };
                chip.Click += OnDuration;
                Durations.Children.Add(chip);
            }
            HoursBox.Text = Settings.CustomHours.ToString();
            MinutesBox.Text = Settings.CustomMinutes.ToString();
        }

        private static Settings Settings => App.Current.Settings;
        private static KeepAwake Awake => App.Current.Awake;

        public void UpdateState()
        {
            BothMode.IsChecked = Awake.Mode == AwakeMode.ComputerAndMonitor;
            ComputerMode.IsChecked = Awake.Mode == AwakeMode.ComputerOnly;
            foreach (var chip in Durations.Children.OfType<RadioButton>())
                chip.IsChecked = (int)chip.Tag == Settings.Duration;

            CustomPanel.Visibility = Visible(Settings.Duration == Settings.Custom);
            ApplyButton.Visibility = Visible(Awake.IsOn);
            if (Settings.Duration != Settings.Custom) ShowError(null);

            StartButton.Visibility = Visible(!Awake.IsOn);
            StopButton.Visibility = Visible(Awake.IsOn);
            ExtendButton.Visibility = Visible(Awake.IsOn && Awake.EndUtc != null);

            var palette = Palette.For(Awake);
            Icon = CupIcon.RenderTile(64, palette.Main, palette.On, Awake.IsOn);
            UpdateTime();
        }

        public void UpdateTime()
        {
            if (!Awake.IsOn)
            {
                TimeText.Text = "Off";
                DetailText.Text = "Normal sleep settings";
                CountdownRing.Fraction = 0;
            }
            else if (Awake.EndUtc == null)
            {
                TimeText.Text = "On";
                DetailText.Text = "Until you stop it";
                CountdownRing.Fraction = 1;
            }
            else
            {
                var left = TimeSpan.FromSeconds(Math.Ceiling(Awake.Remaining.TotalSeconds));
                TimeText.Text = $"{(int)left.TotalHours}:{left.Minutes:00}:{left.Seconds:00}";
                DetailText.Text = "Until " + App.Current.EndText();
                CountdownRing.Fraction = Awake.Remaining.TotalSeconds / Awake.Total.TotalSeconds;
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            // Rounded corners on Windows 11. Windows 10 doesn't know this setting and ignores it.
            int round = 2;
            DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref round, sizeof(int));
        }

        // Closing only hides the window: Exit in the tray menu ends the app.
        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = true;
            Hide();
        }

        private void OnClose(object sender, RoutedEventArgs e) => Close();
        private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void OnStop(object sender, RoutedEventArgs e) => App.Current.Stop();
        private void OnExtend(object sender, RoutedEventArgs e) => Awake.Extend(30);

        private void OnMode(object sender, RoutedEventArgs e) =>
            App.Current.SetMode(sender == BothMode ? AwakeMode.ComputerAndMonitor : AwakeMode.ComputerOnly);

        private void OnDuration(object sender, RoutedEventArgs e)
        {
            int duration = (int)((RadioButton)sender).Tag;
            if (Awake.IsOn && duration != Settings.Custom)
            {
                App.Current.Start(duration);
                return;
            }
            // A custom time needs typing first, so it starts from a button or Enter.
            Settings.Duration = duration;
            Settings.Save();
            UpdateState();
            if (duration == Settings.Custom) HoursBox.Focus();
        }

        private void OnStart(object sender, RoutedEventArgs e)
        {
            if (Settings.Duration == Settings.Custom) StartCustom();
            else App.Current.Start(Settings.Duration);
        }

        private void OnApplyCustom(object sender, RoutedEventArgs e) => StartCustom();

        private void OnCustomKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) StartCustom();
        }

        private void StartCustom()
        {
            if (!TryRead(HoursBox, out int hours) || !TryRead(MinutesBox, out int minutes) ||
                !Settings.IsValidCustom(hours, minutes))
            {
                ShowError("Enter up to 99 hours and 59 minutes, and at least 1 minute.");
                return;
            }
            Settings.CustomHours = hours;
            Settings.CustomMinutes = minutes;
            App.Current.Start(Settings.Custom);
        }

        // An empty box counts as zero, so "45 minutes" doesn't need a 0 for the hours.
        private static bool TryRead(TextBox box, out int value)
        {
            value = 0;
            return box.Text.Trim().Length == 0 || int.TryParse(box.Text, out value);
        }

        private void OnNumberInput(object sender, TextCompositionEventArgs e) =>
            e.Handled = !e.Text.All(c => c >= '0' && c <= '9');

        private void OnCustomChanged(object sender, TextChangedEventArgs e) => ShowError(null);

        private void ShowError(string message)
        {
            if (ErrorText == null) return; // Text is set while the window is still loading.
            ErrorText.Text = message ?? "";
            ErrorText.Visibility = Visible(message != null);
        }

        private static Visibility Visible(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    }
}
