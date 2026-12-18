using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed class UpdatePreferences
    {
        public bool AutomaticChecks { get; set; } = true;
        public DateTimeOffset PostponedUntil { get; set; }
    }

    internal sealed class UpdateController : IDisposable
    {
        private readonly UpdateClient client = new UpdateClient();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly System.Windows.Forms.Timer timer;
        private readonly NotifyIcon tray;
        private readonly Action exit;
        private readonly Func<bool> canShow;
        private readonly ToolStripMenuItem checkItem;
        private readonly ToolStripMenuItem automaticItem;
        private readonly string settingsPath;
        private UpdatePreferences preferences;
        private UpdateRelease release;
        private string workspace;
        private string status = "Check GitHub Releases for a newer stable version.";
        private UpdateForm form;
        private bool busy;
        private bool installing;
        private bool disposed;

        public UpdateController(ContextMenuStrip menu, NotifyIcon tray, Action exit, Func<bool> canShow)
        {
            this.tray = tray;
            this.exit = exit;
            this.canShow = canShow;
            settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VerticalAppSwitcher", "updates.json");
            preferences = LoadPreferences();
            checkItem = new ToolStripMenuItem("Check for updates...");
            checkItem.Click += async delegate { await OpenAsync(); };
            automaticItem = new ToolStripMenuItem("Check for updates automatically") { Checked = preferences.AutomaticChecks };
            automaticItem.Click += delegate
            {
                preferences.AutomaticChecks = !preferences.AutomaticChecks;
                automaticItem.Checked = preferences.AutomaticChecks;
                SavePreferences();
            };
            int index = menu.Items.Count - 2;
            menu.Items.Insert(index, checkItem);
            menu.Items.Insert(index + 1, automaticItem);
            tray.BalloonTipClicked += OnBalloonClick;
            timer = new System.Windows.Forms.Timer { Interval = 20000 };
            timer.Tick += async delegate
            {
                if (!canShow()) return;
                timer.Interval = 12 * 60 * 60 * 1000;
                if (preferences.AutomaticChecks && DateTimeOffset.UtcNow >= preferences.PostponedUntil)
                {
                    await CheckAsync(false);
                }
            };
            timer.Start();
        }

        private async void OnBalloonClick(object sender, EventArgs eventArgs)
        {
            if (workspace != null) await OpenAsync();
        }

        private async Task OpenAsync()
        {
            if (disposed || !canShow()) return;
            if (form != null)
            {
                form.Activate();
                return;
            }

            form = new UpdateForm(UpdateRelease.CurrentVersion, tray.Icon);
            form.InstallRequested += Install;
            form.PostponeRequested += delegate
            {
                preferences.PostponedUntil = DateTimeOffset.UtcNow.AddDays(1);
                SavePreferences();
            };
            form.FormClosed += delegate { form = null; };
            RefreshForm();
            form.Show();
            if (!busy) await CheckAsync(true);
        }

        private async Task CheckAsync(bool manual)
        {
            if (disposed || busy) return;
            busy = true;
            status = "Checking GitHub Releases...";
            RefreshForm();
            try
            {
                UpdateRelease available = await client.CheckAsync(lifetime.Token);
                if (disposed) return;
                if (available == null)
                {
                    DeleteDownload();
                    release = null;
                    checkItem.Text = "Check for updates...";
                    status = "You have the latest stable version available to this app.";
                    return;
                }

                if (workspace == null || release == null || release.Version != available.Version)
                {
                    DeleteDownload();
                    release = available;
                    status = "Downloading and checking version " + release.Version + "...";
                    RefreshForm();
                    workspace = await client.DownloadAsync(release, lifetime.Token);
                }
                if (disposed)
                {
                    DeleteDownload();
                    return;
                }
                status = "Version " + release.Version + " is ready. The app restarts after the update."
                    + "\nThe package is checked with SHA-256. The executable is not code-signed.";
                checkItem.Text = "Update to " + release.Version;
                if (form == null && canShow() && DateTimeOffset.UtcNow >= preferences.PostponedUntil)
                {
                    tray.ShowBalloonTip(5000, "Update available", "Version " + release.Version
                        + " is ready. Choose Update to " + release.Version + " in the tray menu.", ToolTipIcon.Info);
                }
            }
            catch (OperationCanceledException) when (disposed) { }
            catch (Exception exception)
            {
                DeleteDownload();
                release = null;
                checkItem.Text = "Check for updates...";
                status = "Could not prepare an update. " + exception.Message;
                DiagnosticLog.Write("Update check: " + exception.Message);
            }
            finally
            {
                busy = false;
                if (!disposed) RefreshForm();
            }
        }

        private async void Install()
        {
            if (disposed || busy || workspace == null || !canShow()) return;
            busy = true;
            installing = true;
            status = "Preparing to restart...";
            RefreshForm();
            try
            {
                await Task.Run(() => UpdateInstaller.Start(workspace, release));
                if (!disposed) exit();
            }
            catch (Exception exception)
            {
                installing = false;
                status = "The update could not start. " + exception.Message + "\nThe current app is still open.";
                DiagnosticLog.Write("Update install: " + exception.Message);
                busy = false;
                if (!disposed) RefreshForm();
                if (!disposed && form == null)
                {
                    tray.ShowBalloonTip(5000, "Update not installed",
                        "The current app is still open. Details are in the diagnostic log.", ToolTipIcon.Warning);
                }
            }
        }

        private void RefreshForm()
        {
            form?.SetStatus(status, workspace != null && !busy);
        }

        private UpdatePreferences LoadPreferences()
        {
            try
            {
                return File.Exists(settingsPath)
                    ? JsonSerializer.Deserialize<UpdatePreferences>(File.ReadAllText(settingsPath)) ?? new UpdatePreferences()
                    : new UpdatePreferences();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is JsonException)
            {
                DiagnosticLog.Write("Update preferences: " + exception.Message);
                return new UpdatePreferences();
            }
        }

        private void SavePreferences()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
                File.WriteAllText(settingsPath + ".tmp", JsonSerializer.Serialize(preferences));
                File.Move(settingsPath + ".tmp", settingsPath, true);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                DiagnosticLog.Write("Update preferences: " + exception.Message);
                tray.ShowBalloonTip(4000, "Update setting not saved", "The change applies only until the app exits.", ToolTipIcon.Warning);
            }
        }

        private void DeleteDownload()
        {
            if (workspace == null || installing) return;
            try { Directory.Delete(workspace, true); }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                DiagnosticLog.Write("Update cleanup: " + exception.Message);
            }
            workspace = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            timer.Stop();
            timer.Dispose();
            lifetime.Cancel();
            tray.BalloonTipClicked -= OnBalloonClick;
            form?.Dispose();
            client.Dispose();
            lifetime.Dispose();
            DeleteDownload();
        }
    }

    internal sealed class UpdateForm : Form
    {
        private readonly System.Collections.Generic.List<Font> ownedFonts = new System.Collections.Generic.List<Font>();
        private readonly Label status;
        private readonly HudButton install;
        public event Action InstallRequested;
        public event Action PostponeRequested;

        public UpdateForm(string version, Icon icon)
        {
            Text = "Vertical App Switcher updates";
            AccessibleName = Text;
            Icon = icon;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Font = CreateFont(10F, FontStyle.Regular);
            ClientSize = new Size(520, 290);
            MinimumSize = new Size(460, 270);
            BackColor = DarkHudTheme.PageBackground;
            ForeColor = DarkHudTheme.Ink;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;

            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = DarkHudTheme.FooterBackground,
                Padding = new Padding(24, 12, 24, 12),
                ColumnCount = 3,
                RowCount = 1
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            footer.Paint += delegate (object sender, PaintEventArgs paintArgs)
            {
                using (var pen = new Pen(DarkHudTheme.Border, 1f))
                {
                    paintArgs.Graphics.DrawLine(pen, 0, 0, footer.Width - 1, 0);
                }
            };

            var later = MakeButton("Remind me tomorrow", false);
            later.DialogResult = DialogResult.Cancel;
            later.Margin = new Padding(0, 0, 8, 0);
            later.Click += delegate { PostponeRequested?.Invoke(); Close(); };
            footer.Controls.Add(later, 1, 0);

            install = MakeButton("Update", true);
            install.Enabled = false;
            install.Margin = Padding.Empty;
            install.Click += delegate { InstallRequested?.Invoke(); };
            footer.Controls.Add(install, 2, 0);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = DarkHudTheme.PageBackground,
                Padding = new Padding(24, 20, 24, 16),
                RowCount = 4,
                ColumnCount = 1
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var heading = new Label
            {
                Text = "Updates",
                AutoSize = true,
                Font = CreateFont(16F, FontStyle.Bold),
                ForeColor = DarkHudTheme.Ink,
                Margin = new Padding(0, 0, 0, 4)
            };
            layout.Controls.Add(heading, 0, 0);

            var installedVersion = new Label
            {
                Text = "Installed version: " + version,
                AutoSize = true,
                ForeColor = DarkHudTheme.Muted,
                Margin = new Padding(0, 0, 0, 14)
            };
            layout.Controls.Add(installedVersion, 0, 1);

            var statusCard = new HudCardPanel
            {
                Dock = DockStyle.Fill,
                CardFillColor = DarkHudTheme.Surface,
                CardBorderColor = DarkHudTheme.Border,
                CornerRadius = 10f,
                Padding = new Padding(14, 12, 14, 12),
                Margin = new Padding(0, 0, 0, 12)
            };
            status = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                BackColor = DarkHudTheme.Surface,
                ForeColor = DarkHudTheme.Ink,
                AccessibleName = "Update status"
            };
            statusCard.Controls.Add(status);
            layout.Controls.Add(statusCard, 0, 2);

            var releaseLink = new LinkLabel
            {
                Text = "Open GitHub Releases",
                AutoSize = true,
                LinkColor = DarkHudTheme.LinkAccent,
                ActiveLinkColor = DarkHudTheme.PrimaryPressed,
                VisitedLinkColor = DarkHudTheme.LinkAccent,
                Margin = Padding.Empty
            };
            releaseLink.LinkClicked += delegate
            {
                try { Process.Start(new ProcessStartInfo(UpdateRelease.RepositoryUrl + "/releases") { UseShellExecute = true }); }
                catch (Exception exception) { MessageBox.Show(this, exception.Message, Text); }
            };
            layout.Controls.Add(releaseLink, 0, 3);

            Controls.Add(layout);
            Controls.Add(footer);
            AcceptButton = install;
            CancelButton = later;
        }

        public void SetStatus(string text, bool canInstall)
        {
            status.Text = text;
            status.AccessibleName = text;
            install.Enabled = canInstall;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkHudTheme.ApplyDarkTitleBar(Handle);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                foreach (Font font in ownedFonts)
                {
                    font.Dispose();
                }

                ownedFonts.Clear();
            }
        }

        private Font CreateFont(float size, FontStyle style)
        {
            var font = new Font("Segoe UI", size, style);
            ownedFonts.Add(font);
            return font;
        }

        private static HudButton MakeButton(string text, bool primary)
        {
            return new HudButton
            {
                Text = text,
                IsPrimary = primary,
                MinimumSize = new Size(96, 38)
            };
        }
    }
}
