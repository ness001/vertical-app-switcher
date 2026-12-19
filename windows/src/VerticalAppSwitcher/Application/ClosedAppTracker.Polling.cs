using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace VerticalAppSwitcher
{
    internal sealed partial class ClosedAppTracker
    {
        private static readonly BlockingCollection<
            TaskCompletionSource<IList<WindowSnapshot>>> ScanRequests =
                new BlockingCollection<
                    TaskCompletionSource<IList<WindowSnapshot>>>();
        private static Thread scanThread;

        // The window scan runs on a background STA thread; only the comparison runs on the
        // UI thread. The scan took about 35 ms p95 per poll on the UI thread and delayed
        // key presses (VAS_PERF_TRACE timing).
        private void OnPollTimerTick(object sender, EventArgs eventArgs)
        {
            _ = RunPollAsync();
        }

        internal async Task RunPollAsync()
        {
            if (pollInFlight)
            {
                pollRequested = true;
                return;
            }

            pollInFlight = true;
            try
            {
                while (!disposed)
                {
                    pollRequested = false;
                    int generation = observeGeneration;
                    try
                    {
                        long perfStart = Stopwatch.GetTimestamp();
                        IList<WindowSnapshot> snapshots = await captureSnapshotsAsync();
                        long perfCaptured = Stopwatch.GetTimestamp();
                        // A row observed during the scan can be missing from it; the next poll handles it.
                        if (!disposed && generation == observeGeneration)
                        {
                            UpdateSnapshots(snapshots);
                        }

                        if (SwitcherOverlay.PerfTrace)
                        {
                            DiagnosticLog.Write("perf poll=" + SwitcherOverlay.PerfMs(
                                    perfCaptured, Stopwatch.GetTimestamp())
                                + " capture=" + SwitcherOverlay.PerfMs(perfStart, perfCaptured));
                        }
                    }
                    catch (IOException exception)
                    {
                        pollTimer.Stop();
                        RaiseError("Recently closed apps could not be saved: " + exception.Message);
                        break;
                    }
                    catch (UnauthorizedAccessException exception)
                    {
                        pollTimer.Stop();
                        RaiseError("Windows denied access to recently closed apps: " + exception.Message);
                        break;
                    }
                    catch (SecurityException exception)
                    {
                        pollTimer.Stop();
                        RaiseError("Windows blocked recently closed app storage: " + exception.Message);
                        break;
                    }
                    catch (SerializationException exception)
                    {
                        pollTimer.Stop();
                        RaiseError("Recently closed app data could not be serialized: " + exception.Message);
                        break;
                    }
                    catch (Exception exception)
                    {
                        DiagnosticLog.Write("Closed app poll failed: " + exception);
                        break;
                    }

                    if (!pollRequested)
                    {
                        break;
                    }
                }
            }
            finally
            {
                pollInFlight = false;
            }
        }

        // One long-lived STA thread serves every scan; a new thread per poll added
        // about 30 process handles over 60 opens.
        private static Task<IList<WindowSnapshot>> CaptureSnapshotsAsync()
        {
            if (scanThread == null)
            {
                scanThread = new Thread(delegate ()
                {
                    foreach (var request in ScanRequests.GetConsumingEnumerable())
                    {
                        try
                        {
                            request.SetResult(WindowCatalog.GetSwitchableWindowSnapshots());
                        }
                        catch (Exception exception)
                        {
                            request.SetException(exception);
                        }
                    }
                })
                {
                    IsBackground = true,
                    Name = "Closed app scan"
                };
                // Shell and virtual-desktop COM lookups expect an STA thread.
                scanThread.SetApartmentState(ApartmentState.STA);
                scanThread.Start();
            }

            var completion = new TaskCompletionSource<IList<WindowSnapshot>>();
            ScanRequests.Add(completion);
            return completion.Task;
        }

        private void Poll()
        {
            long perfStart = SwitcherOverlay.PerfTrace ? Stopwatch.GetTimestamp() : 0;
            UpdateSnapshots(WindowCatalog.GetSwitchableWindowSnapshots());
            if (SwitcherOverlay.PerfTrace)
            {
                DiagnosticLog.Write("perf poll=" + SwitcherOverlay.PerfMs(
                    perfStart, Stopwatch.GetTimestamp()));
            }
        }

        internal void UpdateSnapshots(IList<WindowSnapshot> snapshots)
        {
            var current = new Dictionary<IntPtr, WindowSnapshot>();
            var currentByIdentity =
                new Dictionary<string, List<WindowSnapshot>>(
                StringComparer.OrdinalIgnoreCase);

            foreach (WindowSnapshot captured in snapshots)
            {
                WindowSnapshot snapshot = PreserveKnownIdentity(captured);
                current[snapshot.TrackingKey] = snapshot;
                AddIdentitySnapshot(currentByIdentity, snapshot);
            }

            foreach (KeyValuePair<IntPtr, WindowSnapshot> previous in knownWindows)
            {
                WindowSnapshot snapshot = previous.Value;
                if (current.ContainsKey(previous.Key) || !snapshot.IsOpen)
                {
                    continue;
                }

                bool hasReplacement = false;
                List<WindowSnapshot> matchingIdentity;
                if (!string.IsNullOrEmpty(snapshot.IdentityKey)
                    && currentByIdentity.TryGetValue(
                        snapshot.IdentityKey,
                        out matchingIdentity))
                {
                    foreach (WindowSnapshot candidate in matchingIdentity)
                    {
                        if (snapshot.IsTray
                            || (candidate.IsTray && candidate.ProcessId == snapshot.ProcessId))
                        {
                            hasReplacement = true;
                            break;
                        }
                    }
                }

                if (!hasReplacement)
                {
                    // Hidden or temporarily cloaked windows can still close later.
                    current[previous.Key] = snapshot;
                    AddIdentitySnapshot(currentByIdentity, snapshot);
                }
            }

            var closed = new List<WindowSnapshot>();
            var replacements =
                new Dictionary<WindowSnapshot, WindowSnapshot>();
            var recentCandidates = new List<WindowSnapshot>();
            var recentCandidateIdentities = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<IntPtr, WindowSnapshot> previous in knownWindows)
            {
                WindowSnapshot snapshot = previous.Value;
                WindowSnapshot currentSnapshot;
                bool sameWindowIdentity =
                    current.TryGetValue(previous.Key, out currentSnapshot)
                    && snapshot.ProcessId == currentSnapshot.ProcessId
                    && (!snapshot.ProcessStartTimeUtc.HasValue
                        || !currentSnapshot.ProcessStartTimeUtc.HasValue
                        || snapshot.ProcessStartTimeUtc == currentSnapshot.ProcessStartTimeUtc)
                    && string.Equals(
                        snapshot.IdentityKey,
                        currentSnapshot.IdentityKey,
                        StringComparison.OrdinalIgnoreCase);
                if (sameWindowIdentity)
                {
                    continue;
                }

                closed.Add(snapshot);

                WindowSnapshot replacement = null;
                List<WindowSnapshot> matchingIdentity;
                if (!string.IsNullOrEmpty(snapshot.IdentityKey)
                    && currentByIdentity.TryGetValue(
                        snapshot.IdentityKey,
                        out matchingIdentity))
                {
                    replacement = matchingIdentity[0];
                }

                if (replacement != null)
                {
                    replacements[snapshot] = replacement;
                }
                else if (!string.IsNullOrEmpty(snapshot.IdentityKey)
                    && recentCandidateIdentities.Add(snapshot.IdentityKey))
                {
                    recentCandidates.Add(snapshot);
                }
            }

            if (closed.Count > 0)
            {
                IList<WindowSnapshot> accepted =
                    stateStore.AddRecentlyClosed(recentCandidates);
                var acceptedSet = new HashSet<WindowSnapshot>(accepted);
                var updates = new List<ClosedWindowUpdate>(closed.Count);
                foreach (WindowSnapshot snapshot in closed)
                {
                    WindowSnapshot replacement;
                    replacements.TryGetValue(snapshot, out replacement);
                    updates.Add(new ClosedWindowUpdate(
                        snapshot,
                        replacement,
                        acceptedSet.Contains(snapshot)));
                }

                DiagnosticLog.Write(
                    "Closed app list updated: "
                    + closed.Count
                    + " closed, "
                    + accepted.Count
                    + " recent.");
                Action<IList<ClosedWindowUpdate>> handler = WindowsClosed;
                if (handler != null)
                {
                    handler(updates);
                }
            }

            knownWindows = current;
        }

        private WindowSnapshot PreserveKnownIdentity(WindowSnapshot snapshot)
        {
            WindowSnapshot previous;
            if (knownWindows.TryGetValue(snapshot.TrackingKey, out previous)
                && previous.ProcessId == snapshot.ProcessId
                && (!previous.ProcessStartTimeUtc.HasValue
                    || !snapshot.ProcessStartTimeUtc.HasValue
                    || previous.ProcessStartTimeUtc == snapshot.ProcessStartTimeUtc)
                && string.IsNullOrEmpty(snapshot.IdentityKey)
                && !string.IsNullOrEmpty(previous.IdentityKey))
            {
                return previous;
            }

            return snapshot;
        }

        private static void AddIdentitySnapshot(
            Dictionary<string, List<WindowSnapshot>> snapshotsByIdentity,
            WindowSnapshot snapshot)
        {
            if (string.IsNullOrEmpty(snapshot.IdentityKey))
            {
                return;
            }

            List<WindowSnapshot> matchingIdentity;
            if (!snapshotsByIdentity.TryGetValue(
                    snapshot.IdentityKey,
                    out matchingIdentity))
            {
                matchingIdentity = new List<WindowSnapshot>();
                snapshotsByIdentity[snapshot.IdentityKey] = matchingIdentity;
            }

            matchingIdentity.Add(snapshot);
        }

        private void RaiseError(string message)
        {
            Action<string> handler = Error;
            if (handler != null)
            {
                handler(message);
            }
        }
    }
}
