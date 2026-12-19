using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class ShortcutSetupForm : Form, IMessageFilter
    {
        private static Color Ink { get { return SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(26, 34, 53); } }
        private static Color Muted { get { return SystemInformation.HighContrast ? SystemColors.GrayText : Color.FromArgb(78, 91, 113); } }
        private static Color Accent { get { return SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(67, 56, 202); } }
        private static Color AccentText { get { return SystemInformation.HighContrast ? SystemColors.HighlightText : Color.White; } }
        private static Color Surface { get { return SystemInformation.HighContrast ? SystemColors.Window : Color.White; } }
        private static Color PageBackground { get { return SystemInformation.HighContrast ? SystemColors.Window : Color.FromArgb(247, 249, 252); } }
        private readonly Func<ShortcutDefinition, string> applyShortcut;
        private readonly Func<ShortcutDefinition, string> checkShortcut;
        private readonly List<Font> ownedFonts = new List<Font>();
        private readonly ComboBox shortcutSelector;
        private readonly Label chordLabel;
        private readonly StatusLabel statusLabel;
        private readonly Label statusDetail;
        private readonly Panel statusPanel;
        private readonly Button recordButton;
        private readonly Button checkButton;
        private readonly Button saveButton;
        private readonly ShortcutKeyboard keyboard;
        private ShortcutDefinition candidate;
        private uint draftModifiers;
        private uint draftKey;
        private bool recording;
        private bool updatingSelector;

        public ShortcutSetupForm(
            ShortcutDefinition selectedShortcut,
            string initialStatus,
            Icon icon,
            Func<ShortcutDefinition, string> applyShortcut,
            Func<ShortcutDefinition, string> checkShortcut = null)
        {
            this.applyShortcut = applyShortcut;
            this.checkShortcut = checkShortcut;
            selectedShortcut = selectedShortcut ?? ShortcutDefinition.Default;

            Text = "Shortcut settings - Vertical App Switcher";
            Icon = icon;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(740, 580);
            MinimizeBox = false;
            ShowInTaskbar = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Font = CreateFont(10F, FontStyle.Regular);
            ClientSize = new Size(960, 772);
            BackColor = PageBackground;
            ForeColor = Ink;

            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 74,
                BackColor = Surface,
                Padding = new Padding(28, 14, 28, 14),
                ColumnCount = 3,
                RowCount = 1
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var cancelButton = MakeButton("Cancel", false);
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.Margin = new Padding(8, 0, 8, 0);
            footer.Controls.Add(cancelButton, 1, 0);
            saveButton = MakeButton("Save shortcut", true);
            saveButton.Margin = Padding.Empty;
            saveButton.Click += OnSaveClick;
            footer.Controls.Add(saveButton, 2, 0);

            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            var content = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                Padding = new Padding(28, 22, 28, 16),
                ColumnCount = 1,
                RowCount = 8
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int row = 0; row < content.RowCount; row++)
            {
                content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            var heading = MakeLabel("Choose a shortcut", 23F, FontStyle.Bold, Ink);
            heading.Margin = new Padding(0, 0, 0, 6);
            content.Controls.Add(heading, 0, 1);
            var introduction = MakeLabel(
                "For example, Ctrl + K. Key positions shown are US layout.",
                10F, FontStyle.Regular, Muted);
            introduction.Margin = new Padding(0, 0, 0, 18);
            content.Controls.Add(introduction, 0, 2);

            var composer = new TableLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                BackColor = Surface,
                Padding = new Padding(18, 12, 18, 12),
                Margin = new Padding(0, 0, 0, 12)
            };
            composer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            composer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            composer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            composer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            composer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            chordLabel = MakeLabel(selectedShortcut.DisplayText, 24F, FontStyle.Bold, Ink);
            chordLabel.AccessibleName = "Selected shortcut: " + selectedShortcut.DisplayText;
            chordLabel.Margin = Padding.Empty;
            composer.Controls.Add(chordLabel, 0, 1);
            var clearButton = MakeButton("Clear selection", false);
            clearButton.Anchor = AnchorStyles.Right;
            clearButton.Margin = new Padding(16, 0, 0, 0);
            clearButton.Click += delegate
            {
                StopRecording();
                draftModifiers = 0;
                draftKey = 0;
                RefreshCandidate();
            };
            composer.Controls.Add(clearButton, 1, 0);
            composer.SetRowSpan(clearButton, 2);
            recordButton = MakeButton("Record keys", false);
            recordButton.AccessibleDescription = "Record keys in this window only. Escape or Tab stops recording.";
            recordButton.Anchor = AnchorStyles.Right;
            recordButton.Margin = new Padding(8, 0, 0, 0);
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
            composer.Controls.Add(recordButton, 2, 0);
            composer.SetRowSpan(recordButton, 2);
            content.Controls.Add(composer, 0, 3);

            var presets = new TableLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 12)
            };
            presets.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            presets.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var presetsLabel = MakeLabel("Or choose a &preset", 10F, FontStyle.Regular, Ink);
            presetsLabel.Anchor = AnchorStyles.Left;
            presetsLabel.Margin = new Padding(0, 0, 14, 0);
            presets.Controls.Add(presetsLabel, 0, 0);
            shortcutSelector = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                AccessibleName = "Shortcut preset",
                Margin = Padding.Empty,
                IntegralHeight = true
            };
            foreach (ShortcutDefinition shortcut in ShortcutDefinition.Available)
            {
                shortcutSelector.Items.Add(shortcut);
            }

            shortcutSelector.SelectedIndexChanged += OnPresetChanged;
            presets.Controls.Add(shortcutSelector, 1, 0);
            content.Controls.Add(presets, 0, 4);

            statusPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, 16),
                Padding = new Padding(14, 10, 14, 10)
            };
            var statusLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 2
            };
            statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            statusLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            statusLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            statusLabel = new StatusLabel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = CreateFont(10F, FontStyle.Bold),
                AccessibleRole = AccessibleRole.StatusBar,
                Margin = new Padding(0, 0, 0, 3)
            };
            statusDetail = MakeLabel(string.Empty, 9F, FontStyle.Regular, Muted);
            statusDetail.Margin = Padding.Empty;
            statusLayout.Controls.Add(statusLabel, 0, 0);
            statusLayout.Controls.Add(statusDetail, 0, 1);
            checkButton = MakeButton("Check again", false);
            checkButton.Anchor = AnchorStyles.Right;
            checkButton.Margin = new Padding(12, 0, 0, 0);
            checkButton.Click += delegate { RefreshCandidate(); };
            statusLayout.Controls.Add(checkButton, 1, 0);
            statusLayout.SetRowSpan(checkButton, 2);
            statusPanel.Controls.Add(statusLayout);
            content.Controls.Add(statusPanel, 0, 5);

            keyboard = new ShortcutKeyboard
            {
                Dock = DockStyle.Fill,
                Height = 282,
                Margin = new Padding(0, 0, 0, 10),
                Font = CreateFont(9F, FontStyle.Regular),
                AccessibleName = "Shortcut keyboard",
                AccessibleDescription = "Choose modifiers and one key. Arrow keys move. Space or Enter toggles a key. Tab leaves the keyboard."
            };
            keyboard.KeyChosen += OnKeyboardKeyChosen;
            content.Controls.Add(keyboard, 0, 6);
            var limits = MakeLabel(
                "The check finds registered shortcuts only. Windows or another app may still act on some combinations.",
                9F, FontStyle.Regular, Muted);
            limits.Margin = Padding.Empty;
            content.Controls.Add(limits, 0, 7);

            scroll.Controls.Add(content);
            Controls.Add(scroll);
            Controls.Add(footer);
            AcceptButton = saveButton;
            CancelButton = cancelButton;
            SetDraft(selectedShortcut);
            if (checkShortcut == null && !string.IsNullOrEmpty(initialStatus))
            {
                SetStatus("Check this shortcut", initialStatus + " Save to check again.", true, false);
            }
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
            var font = new Font("Segoe UI", size, style);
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

        private static Button MakeButton(string text, bool primary)
        {
            bool highContrast = SystemInformation.HighContrast;
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(104, 42),
                Padding = new Padding(12, 4, 12, 4),
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Accent : Surface,
                ForeColor = primary ? AccentText : Ink,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = highContrast
                ? SystemColors.WindowText
                : primary ? Accent : Color.FromArgb(172, 183, 202);
            button.FlatAppearance.MouseOverBackColor = highContrast
                ? SystemColors.Highlight
                : primary ? Color.FromArgb(54, 44, 173) : Color.FromArgb(238, 242, 251);
            button.FlatAppearance.MouseDownBackColor = highContrast
                ? SystemColors.Highlight
                : primary ? Color.FromArgb(45, 36, 145) : Color.FromArgb(224, 230, 247);
            return button;
        }

        private sealed class StatusLabel : Label
        {
            public void SetStatus(string title, string detail)
            {
                string description = title + ". " + detail;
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
