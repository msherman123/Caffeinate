using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Caffeinate
{
    public enum AwakeMode
    {
        ComputerAndMonitor,
        ComputerOnly
    }

    /// <summary>
    /// Holds a Windows power request while on. Windows drops the request by itself
    /// if the process ends, so a crash can never leave the computer stuck awake.
    /// </summary>
    public sealed class KeepAwake : IDisposable
    {
        private readonly IntPtr _request;
        private bool _systemHeld;
        private bool _displayHeld;

        public KeepAwake(AwakeMode mode)
        {
            Mode = mode;
            var reason = new ReasonContext { Flags = SimpleString, Reason = "Caffeinate is keeping this computer awake" };
            _request = PowerCreateRequest(ref reason);
            if (_request == IntPtr.Zero || _request == new IntPtr(-1))
                throw new Win32Exception();
        }

        public event Action Changed;

        public bool IsOn { get; private set; }
        public AwakeMode Mode { get; private set; }

        /// <summary>When it stops, or null for no limit.</summary>
        public DateTime? EndUtc { get; private set; }
        public TimeSpan Total { get; private set; }

        public TimeSpan Remaining
        {
            get
            {
                if (EndUtc == null) return TimeSpan.Zero;
                var left = EndUtc.Value - DateTime.UtcNow;
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        /// <param name="minutes">0 means no limit.</param>
        public void Start(int minutes)
        {
            Hold(true, Mode == AwakeMode.ComputerAndMonitor);
            Total = TimeSpan.FromMinutes(minutes);
            EndUtc = minutes > 0 ? DateTime.UtcNow + Total : (DateTime?)null;
            IsOn = true;
            Changed?.Invoke();
        }

        public void Stop()
        {
            Hold(false, false);
            IsOn = false;
            EndUtc = null;
            Changed?.Invoke();
        }

        public void Extend(int minutes)
        {
            if (!IsOn || EndUtc == null) return;
            var extra = TimeSpan.FromMinutes(minutes);
            EndUtc += extra;
            Total += extra;
            Changed?.Invoke();
        }

        public void SetMode(AwakeMode mode)
        {
            if (IsOn) Hold(true, mode == AwakeMode.ComputerAndMonitor);
            Mode = mode;
            Changed?.Invoke();
        }

        /// <summary>
        /// Stops once the end time has passed. It compares clock times instead of counting
        /// ticks, so it is still right after the computer was put to sleep by hand.
        /// </summary>
        public void StopIfExpired()
        {
            if (IsOn && EndUtc != null && DateTime.UtcNow >= EndUtc.Value) Stop();
        }

        public void Dispose()
        {
            CloseHandle(_request);
        }

        private void Hold(bool system, bool display)
        {
            Set(SystemRequired, system, ref _systemHeld);
            Set(DisplayRequired, display, ref _displayHeld);
        }

        // Windows counts requests, so each one must be set and cleared exactly once.
        private void Set(int type, bool wanted, ref bool held)
        {
            if (wanted == held) return;
            bool ok = wanted ? PowerSetRequest(_request, type) : PowerClearRequest(_request, type);
            if (!ok) throw new Win32Exception();
            held = wanted;
        }

        private const int DisplayRequired = 0;
        private const int SystemRequired = 1;
        private const uint SimpleString = 1;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ReasonContext
        {
            public uint Version;
            public uint Flags;
            [MarshalAs(UnmanagedType.LPWStr)] public string Reason;
            // The native struct holds a union whose other member is larger.
            private readonly IntPtr _pad1;
            private readonly IntPtr _pad2;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr PowerCreateRequest(ref ReasonContext context);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PowerSetRequest(IntPtr request, int type);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PowerClearRequest(IntPtr request, int type);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);
    }
}
