using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class ShortcutSetupForm : Form, IMessageFilter
    {
        private readonly Func<ShortcutDefinition, string> applyShortcut;
        private readonly Func<ShortcutDefinition, string> checkShortcut;
        private readonly Action<AppThemeMode> applyTheme;
        private readonly List<Font> ownedFonts = new List<Font>();
        private readonly TableLayoutPanel footer;
        private readonly TableLayoutPanel content;
        private readonly TableLayoutPanel header;
        private readonly Label heading;
        private readonly FlowLayoutPanel themeStrip;
        private readonly HudButton darkThemeButton;
        private readonly HudButton lightThemeButton;
        private readonly HudButton systemThemeButton;
        private readonly HudCardPanel composerCard;
        private readonly TableLayoutPanel composer;
        private readonly ChordKeycapsControl chordReadout;
        private readonly StatusLabel statusLabel;
        private readonly Label statusDetail;
        private readonly TableLayoutPanel statusLayout;
        private readonly HudCardPanel statusPanel;
        private readonly HudButton recordButton;
        private readonly HudButton checkButton;
        private readonly HudButton saveButton;
        private readonly ShortcutKeyboard keyboard;
        private ShortcutDefinition candidate;
        private uint draftModifiers;
        private uint draftKey;
        private bool recording;
        private string lastStatusTitle = string.Empty;
        private string lastStatusDetail = string.Empty;
        private bool lastStatusIsError;
        private bool lastStatusIsAvailable;

        public ShortcutSetupForm(
            ShortcutDefinition selectedShortcut,
            string initialStatus,
            Icon icon,
            Func<ShortcutDefinition, string> applyShortcut,
            Func<ShortcutDefinition, string> checkShortcut = null,
            Action<AppThemeMode> applyTheme = null)
        {
            this.applyShortcut = applyShortcut;
            this.checkShortcut = checkShortcut;
            this.applyTheme = applyTheme;
            selectedShortcut = selectedShortcut ?? ShortcutDefinition.Default;

            Text = "Vertical App Switcher";
            Icon = icon;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(620, 440);
            MinimizeBox = false;
            ShowInTaskbar = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Font = CreateFont(10F, FontStyle.Regular);
            ClientSize = new Size(720, 480);
            BackColor = DarkHudTheme.PageBackground;
            ForeColor = DarkHudTheme.Ink;

            footer = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = DarkHudTheme.FooterBackground,
                Padding = new Padding(24, 12, 24, 12),
                ColumnCount = 4,
                RowCount = 1
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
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

            var clearButton = MakeButton(L10n.Text("Clear"), false);
            clearButton.AccessibleName = L10n.Text("ClearSelection");
            clearButton.MinimumSize = new Size(80, 38);
            clearButton.Anchor = AnchorStyles.Left;
            clearButton.Margin = Padding.Empty;
            clearButton.Click += delegate
            {
                StopRecording();
                draftModifiers = 0;
                draftKey = 0;
                RefreshCandidate();
            };
            footer.Controls.Add(clearButton, 0, 0);

            var cancelButton = MakeButton(L10n.Text("Cancel"), false);
            cancelButton.MinimumSize = new Size(92, 38);
            cancelButton.Anchor = AnchorStyles.Right;
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.Margin = new Padding(8, 0, 8, 0);
            footer.Controls.Add(cancelButton, 2, 0);
            saveButton = MakeButton(L10n.Text("SaveShortcut"), true);
            saveButton.MinimumSize = new Size(124, 38);
            saveButton.Anchor = AnchorStyles.Right;
            saveButton.Margin = Padding.Empty;
            saveButton.Click += OnSaveClick;
            footer.Controls.Add(saveButton, 3, 0);

            content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = DarkHudTheme.PageBackground,
                Padding = new Padding(24, 18, 24, 16),
                ColumnCount = 1,
                RowCount = 4
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            header = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                BackColor = DarkHudTheme.PageBackground,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 14)
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            heading = MakeLabel(L10n.Text("Shortcut"), 18F, FontStyle.Bold, DarkHudTheme.Ink);
            heading.Anchor = AnchorStyles.Left;
            heading.Margin = Padding.Empty;
            header.Controls.Add(heading, 0, 0);

            themeStrip = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                BackColor = DarkHudTheme.PageBackground,
                Margin = new Padding(12, 0, 0, 0),
                Padding = Padding.Empty
            };
            darkThemeButton = MakeThemeButton(L10n.Text("Dark"), AppThemeMode.Dark);
            lightThemeButton = MakeThemeButton(L10n.Text("Light"), AppThemeMode.Light);
            systemThemeButton = MakeThemeButton(L10n.Text("System"), AppThemeMode.System);
            systemThemeButton.Margin = Padding.Empty;
            themeStrip.Controls.Add(darkThemeButton);
            themeStrip.Controls.Add(lightThemeButton);
            themeStrip.Controls.Add(systemThemeButton);
            header.Controls.Add(themeStrip, 1, 0);
            content.Controls.Add(header, 0, 0);

            composerCard = new HudCardPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                CardFillColor = DarkHudTheme.Surface,
                CardBorderColor = DarkHudTheme.Border,
                CornerRadius = 10f,
                Padding = new Padding(18, 12, 16, 12),
                Margin = new Padding(0, 0, 0, 12)
            };
            composer = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = DarkHudTheme.Surface,
                Margin = Padding.Empty
            };
            composer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            composer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            composer.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            chordReadout = new ChordKeycapsControl
            {
                Dock = DockStyle.Fill,
                BackColor = DarkHudTheme.Surface,
                Font = CreateFont(10F, FontStyle.Regular),
                Margin = Padding.Empty
            };
            composer.Controls.Add(chordReadout, 0, 0);

            recordButton = MakeButton(L10n.Text("RecordKeys"), false);
            recordButton.MinimumSize = new Size(118, 38);
            recordButton.AccessibleDescription = L10n.Text("RecordDescription");
            recordButton.Anchor = AnchorStyles.Right;
            recordButton.Margin = new Padding(12, 0, 0, 0);
            recordButton.Click += delegate
            {
                if (recording)
                {
                    StopRecording();
                }
                else
                {
                    StartRecording();
                }
            };
            composer.Controls.Add(recordButton, 1, 0);
            composerCard.Controls.Add(composer);
            content.Controls.Add(composerCard, 0, 1);

            statusPanel = new HudCardPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                CardFillColor = DarkHudTheme.StatusInfoBg,
                CardBorderColor = DarkHudTheme.StatusInfoBorder,
                CornerRadius = 8f,
                Margin = new Padding(0, 0, 0, 12),
                Padding = new Padding(14, 8, 12, 8)
            };
            statusLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = DarkHudTheme.StatusInfoBg,
                ColumnCount = 2,
                RowCount = 2,
                Margin = Padding.Empty
            };
            statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            statusLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            statusLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            statusLabel = new StatusLabel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = CreateFont(9.5F, FontStyle.Bold),
                AccessibleRole = AccessibleRole.StatusBar,
                Margin = new Padding(0, 0, 0, 2)
            };
            statusDetail = MakeLabel(string.Empty, 8.5F, FontStyle.Regular, DarkHudTheme.Muted);
            statusDetail.Margin = Padding.Empty;
            statusLayout.Controls.Add(statusLabel, 0, 0);
            statusLayout.Controls.Add(statusDetail, 0, 1);
            checkButton = MakeButton(L10n.Text("CheckAgain"), false);
            checkButton.MinimumSize = new Size(100, 32);
            checkButton.Anchor = AnchorStyles.Right;
            checkButton.Margin = new Padding(12, 0, 0, 0);
            checkButton.Click += delegate { RefreshCandidate(); };
            statusLayout.Controls.Add(checkButton, 1, 0);
            statusLayout.SetRowSpan(checkButton, 2);
            statusPanel.Controls.Add(statusLayout);
            content.Controls.Add(statusPanel, 0, 2);

            keyboard = new ShortcutKeyboard
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Font = CreateFont(9F, FontStyle.Regular),
                AccessibleName = L10n.Text("ShortcutKeyboard"),
                AccessibleDescription = L10n.Text("ShortcutKeyboardDescription")
            };
            keyboard.KeyChosen += OnKeyboardKeyChosen;
            content.Controls.Add(keyboard, 0, 3);

            Controls.Add(content);
            Controls.Add(footer);
            AcceptButton = saveButton;
            CancelButton = cancelButton;
            UpdateThemeButtons();
            SetDraft(selectedShortcut);
            if (checkShortcut == null && !string.IsNullOrEmpty(initialStatus))
            {
                SetStatus(L10n.Text("CheckThisShortcut"), L10n.Text("SaveToCheckAgain", initialStatus), true, false);
            }
        }

        public void RefreshTheme()
        {
            BackColor = DarkHudTheme.PageBackground;
            ForeColor = DarkHudTheme.Ink;
            footer.BackColor = DarkHudTheme.FooterBackground;
            content.BackColor = DarkHudTheme.PageBackground;
            header.BackColor = DarkHudTheme.PageBackground;
            heading.ForeColor = DarkHudTheme.Ink;
            themeStrip.BackColor = DarkHudTheme.PageBackground;
            composerCard.CardFillColor = DarkHudTheme.Surface;
            composerCard.CardBorderColor = DarkHudTheme.Border;
            composer.BackColor = DarkHudTheme.Surface;
            chordReadout.BackColor = DarkHudTheme.Surface;
            keyboard.BackColor = DarkHudTheme.PageBackground;
            UpdateThemeButtons();
            SetStatus(lastStatusTitle, lastStatusDetail, lastStatusIsError, lastStatusIsAvailable);
            if (IsHandleCreated)
            {
                DarkHudTheme.ApplyTitleBarTheme(Handle);
            }

            Invalidate(true);
        }

        private HudButton MakeThemeButton(string text, AppThemeMode mode)
        {
            var button = new HudButton
            {
                Text = text,
                AccessibleName = L10n.Text("ThemeAccessible", text),
                Font = CreateFont(9F, FontStyle.Regular),
                CornerRadius = 6f,
                MinimumSize = new Size(64, 30),
                Padding = new Padding(10, 2, 10, 2),
                Margin = new Padding(0, 0, 6, 0)
            };
            button.Click += delegate
            {
                if (applyTheme != null)
                {
                    applyTheme(mode);
                }
                else
                {
                    DarkHudTheme.Mode = mode;
                }

                RefreshTheme();
            };
            return button;
        }

        private void UpdateThemeButtons()
        {
            AppThemeMode mode = DarkHudTheme.Mode;
            darkThemeButton.IsActive = mode == AppThemeMode.Dark;
            lightThemeButton.IsActive = mode == AppThemeMode.Light;
            systemThemeButton.IsActive = mode == AppThemeMode.System;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkHudTheme.ApplyTitleBarTheme(Handle);
        }

        protected override void OnShown(EventArgs eventArgs)
        {
            base.OnShown(eventArgs);
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int width = Math.Min(Width, Math.Max(320, area.Width - 32));
            int height = Math.Min(Height, Math.Max(320, area.Height - 32));
            MinimumSize = new Size(Math.Min(MinimumSize.Width, width), Math.Min(MinimumSize.Height, height));
            Bounds = new Rectangle(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height);
            recordButton.Focus();
        }

        protected override void OnDeactivate(EventArgs eventArgs)
        {
            StopRecording();
            base.OnDeactivate(eventArgs);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopRecording();
            }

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
            var font = LocalizedUiFont.Create("Segoe UI", size, style);
            ownedFonts.Add(font);
            return font;
        }

        private Label MakeLabel(string text, float size, FontStyle style, Color color)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = CreateFont(size, style),
                ForeColor = color,
                Margin = Padding.Empty
            };
        }

        private static HudButton MakeButton(string text, bool primary)
        {
            return new HudButton
            {
                Text = text,
                IsPrimary = primary,
                MinimumSize = new Size(104, 40)
            };
        }

        private sealed class StatusLabel : Label
        {
            public void SetStatus(string title, string detail)
            {
                string description = string.IsNullOrEmpty(detail) ? title : L10n.Text("AccessibleLabelPair", title, detail);
                if (AccessibleName == description)
                {
                    return;
                }

                Text = title;
                AccessibleName = description;
                AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
            }
        }
    }
}
