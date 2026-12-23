using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Caffeinate
{
    public partial class App : Application
    {
        private const string ShowEventName = @"Local\Caffeinate.Show";

        private EventWaitHandle _showEvent;
        private RegisteredWaitHandle _showWait;
        private DispatcherTimer _timer;
        private MainWindow _window;
        private Tray _tray;

        public static new App Current => (App)Application.Current;

        public Settings Settings { get; private set; }
        public KeepAwake Awake { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            bool startInTray = e.Args.Contains("--tray");

            // One copy at a time: starting it again just opens the window of the first.
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName, out bool isFirst);
            if (!isFirst)
            {
                if (!startInTray) _showEvent.Set();
                Shutdown();
                return;
            }
            _showWait = ThreadPool.RegisterWaitForSingleObject(
                _showEvent, (s, timedOut) => Dispatcher.BeginInvoke(new Action(ShowWindow)), null, Timeout.Infinite, false);

            Settings = Settings.Load();
            Awake = new KeepAwake(Settings.Mode);
            StartWithWindows.RefreshPath();
            Resources["IsSteaming"] = false;
            Theme.Apply(Awake);

            _window = new MainWindow();
            _tray = new Tray();
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (s, a) => OnTick();
            Awake.Changed += OnAwakeChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            OnAwakeChanged();
            if (!startInTray) ShowWindow();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            _showWait?.Unregister(null);
            _tray?.Dispose();
            Awake?.Dispose();
            base.OnExit(e);
        }

        public void ShowWindow()
        {
            _window.Show();
            if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
            _window.Activate();
        }

        public void Start(int duration)
        {
            Settings.Duration = duration;
            Settings.Save();
            Try(() => Awake.Start(Settings.Minutes));
        }

        public void Stop() => Try(Awake.Stop);

        public void SetMode(AwakeMode mode)
        {
            Settings.Mode = mode;
            Settings.Save();
            Try(() => Awake.SetMode(mode));
        }

        /// <summary>When it will stop, such as "3:42 PM", with the day added if that isn't today.</summary>
        public string EndText()
        {
            var end = Awake.EndUtc.Value.ToLocalTime();
            return end.Date == DateTime.Today ? end.ToString("t") : end.ToString("ddd ") + end.ToString("t");
        }

        private static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Win32Exception e)
            {
                MessageBox.Show("Windows refused the keep-awake request.\n\n" + e.Message, "Caffeinate",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnTick()
        {
            Try(Awake.StopIfExpired);
            _window.UpdateTime();
        }

        private void OnAwakeChanged()
        {
            Resources["IsSteaming"] = Awake.IsOn;
            Theme.Apply(Awake);
            _timer.IsEnabled = Awake.IsOn && Awake.EndUtc != null;
            _window.UpdateState();
            _tray.UpdateState();
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            // Raised when Windows switches between light and dark.
            if (e.Category == UserPreferenceCategory.General)
                Dispatcher.BeginInvoke(new Action(() => Theme.Apply(Awake)));
        }
    }
}
