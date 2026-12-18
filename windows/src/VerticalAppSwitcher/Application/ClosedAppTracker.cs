using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class ClosedAppTracker : IDisposable
    {
        // While hidden, closes arrive through the window-destroy hook, so the fallback scan
        // (tray apps, missed events) is slow. A 500 ms scan used 9-11% of one core while idle,
        // and a 5 s scan about 1%. Showing the switcher starts a scan at once, so the
        // list is current when it opens.
        private const int BackgroundPollIntervalMilliseconds = 15000;
        private const int VisiblePollIntervalMilliseconds = 100;
        private readonly AppStateStore stateStore;
        private readonly Func<Task<IList<WindowSnapshot>>> captureSnapshotsAsync;
        private readonly Timer pollTimer;
        private Dictionary<IntPtr, WindowSnapshot> knownWindows =
            new Dictionary<IntPtr, WindowSnapshot>();
        private bool disposed;
        private bool pollInFlight;
        private int observeGeneration;
        private bool pollRequested;

        public ClosedAppTracker(AppStateStore stateStore)
            : this(stateStore, CaptureSnapshotsAsync)
        {
        }

        internal ClosedAppTracker(
            AppStateStore stateStore,
            Func<Task<IList<WindowSnapshot>>> captureSnapshotsAsync)
        {
            this.stateStore = stateStore;
            this.captureSnapshotsAsync = captureSnapshotsAsync ?? CaptureSnapshotsAsync;
            pollTimer = new Timer
            {
                Interval = BackgroundPollIntervalMilliseconds
            };
            pollTimer.Tick += OnPollTimerTick;
            ForegroundWindowOrder.WindowDestroyed += OnWindowDestroyed;
        }

        public event Action<string> Error;
        public event Action<IList<ClosedWindowUpdate>> WindowsClosed;

        public void Start()
        {
            if (disposed)
            {
                throw new ObjectDisposedException("ClosedAppTracker");
            }

            Poll();
            pollTimer.Start();
        }

        public void ObserveWindows(IEnumerable<AppWindow> windows)
        {
            foreach (AppWindow window in windows)
            {
                ObserveWindow(window);
            }
        }

        public void ObserveWindow(AppWindow window)
        {
            if (disposed
                || window == null
                || window.ProcessId == 0
                || window.ProcessId == (uint)Environment.ProcessId
                || (window.Handle == IntPtr.Zero && !window.IsTray))
            {
                return;
            }

            // Displayed rows capture process identity once, not on every catalog poll.
            window.CaptureProcessIdentity();
            observeGeneration++;
            WindowSnapshot snapshot = WindowSnapshot.FromWindow(window);
            knownWindows[snapshot.TrackingKey] = PreserveKnownIdentity(snapshot);
        }

        public void SetOverlayVisible(bool visible)
        {
            if (disposed)
            {
                return;
            }

            pollTimer.Interval = visible
                ? VisiblePollIntervalMilliseconds
                : BackgroundPollIntervalMilliseconds;
            if (visible)
            {
                OnPollTimerTick(this, EventArgs.Empty);
            }
        }

        private void OnWindowDestroyed(IntPtr handle)
        {
            if (!disposed && knownWindows.ContainsKey(handle))
            {
                OnPollTimerTick(this, EventArgs.Empty);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            pollTimer.Stop();
            pollTimer.Tick -= OnPollTimerTick;
            ForegroundWindowOrder.WindowDestroyed -= OnWindowDestroyed;
            pollTimer.Dispose();
        }
    }
}
