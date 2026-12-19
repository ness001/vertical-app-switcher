using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VerticalAppSwitcher
{
    internal enum AppThemeMode
    {
        Dark,
        Light,
        System
    }

    internal static class DarkHudTheme
    {
        private const string PersonalizeRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        public static AppThemeMode Mode { get; set; } = AppThemeMode.Dark;

        public static bool IsHighContrast { get { return SystemInformation.HighContrast; } }

        public static bool IsDark
        {
            get
            {
                if (IsHighContrast)
                {
                    return true;
                }

                switch (Mode)
                {
                    case AppThemeMode.Light:
                        return false;
                    case AppThemeMode.System:
                        return ReadSystemUsesDarkTheme();
                    case AppThemeMode.Dark:
                    default:
                        return true;
                }
            }
        }

        public static AppThemeMode ParseMode(string value)
        {
            if (string.Equals(value, "light", StringComparison.OrdinalIgnoreCase))
            {
                return AppThemeMode.Light;
            }

            if (string.Equals(value, "system", StringComparison.OrdinalIgnoreCase))
            {
                return AppThemeMode.System;
            }

            return AppThemeMode.Dark;
        }

        public static string ToSettingValue(AppThemeMode mode)
        {
            switch (mode)
            {
                case AppThemeMode.Light:
                    return "light";
                case AppThemeMode.System:
                    return "system";
                case AppThemeMode.Dark:
                default:
                    return "dark";
            }
        }

        public static string NormalizeThemeName(string value)
        {
            return ToSettingValue(ParseMode(value));
        }

        private static bool ReadSystemUsesDarkTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(PersonalizeRegistryPath))
                {
                    object value = key?.GetValue("AppsUseLightTheme");
                    if (value is int intValue)
                    {
                        return intValue == 0;
                    }
                }
            }
            catch
            {
                // Fall back to dark when registry personalization settings are unavailable.
            }

            return true;
        }

        private static Color Pick(Color highContrast, Color dark, Color light)
        {
            return IsHighContrast ? highContrast : (IsDark ? dark : light);
        }

        public static Color PageBackground { get { return Pick(SystemColors.Window, Color.FromArgb(15, 20, 29), Color.FromArgb(244, 246, 250)); } }
        public static Color FooterBackground { get { return Pick(SystemColors.Window, Color.FromArgb(19, 26, 38), Color.FromArgb(255, 255, 255)); } }
        public static Color Surface { get { return Pick(SystemColors.Window, Color.FromArgb(22, 30, 46), Color.FromArgb(255, 255, 255)); } }
        public static Color SurfaceElevated { get { return Pick(SystemColors.Control, Color.FromArgb(29, 39, 59), Color.FromArgb(248, 250, 252)); } }
        public static Color Recessed { get { return Pick(SystemColors.Window, Color.FromArgb(11, 15, 23), Color.FromArgb(232, 238, 245)); } }
        public static Color Border { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(42, 54, 77), Color.FromArgb(208, 217, 230)); } }
        public static Color BorderStrong { get { return Pick(SystemColors.WindowText, Color.FromArgb(58, 76, 107), Color.FromArgb(148, 163, 184)); } }
        public static Color Ink { get { return Pick(SystemColors.WindowText, Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42)); } }
        public static Color Muted { get { return Pick(SystemColors.GrayText, Color.FromArgb(148, 163, 184), Color.FromArgb(71, 85, 105)); } }
        public static Color Accent { get { return Pick(SystemColors.WindowText, Color.FromArgb(96, 165, 250), Color.FromArgb(37, 99, 235)); } }
        public static Color LinkAccent { get { return Pick(SystemColors.HotTrack, Color.FromArgb(96, 165, 250), Color.FromArgb(37, 99, 235)); } }
        public static Color FocusRing { get { return Pick(SystemColors.Highlight, Color.FromArgb(96, 165, 250), Color.FromArgb(37, 99, 235)); } }

        public static Color PrimaryFill { get { return Pick(SystemColors.Highlight, Color.FromArgb(37, 99, 235), Color.FromArgb(37, 99, 235)); } }
        public static Color PrimaryHover { get { return Pick(SystemColors.Highlight, Color.FromArgb(59, 130, 246), Color.FromArgb(29, 78, 216)); } }
        public static Color PrimaryPressed { get { return Pick(SystemColors.Highlight, Color.FromArgb(29, 78, 216), Color.FromArgb(30, 64, 175)); } }
        public static Color PrimaryText { get { return Pick(SystemColors.HighlightText, Color.White, Color.White); } }

        public static Color SecondaryFill { get { return Pick(SystemColors.ButtonFace, Color.FromArgb(29, 39, 59), Color.FromArgb(255, 255, 255)); } }
        public static Color SecondaryHover { get { return Pick(SystemColors.Highlight, Color.FromArgb(38, 52, 78), Color.FromArgb(239, 244, 251)); } }
        public static Color SecondaryPressed { get { return Pick(SystemColors.Highlight, Color.FromArgb(22, 31, 48), Color.FromArgb(226, 234, 246)); } }

        public static Color ActiveFill { get { return Pick(SystemColors.Highlight, Color.FromArgb(24, 42, 74), Color.FromArgb(219, 234, 254)); } }
        public static Color ActiveHover { get { return Pick(SystemColors.Highlight, Color.FromArgb(32, 55, 94), Color.FromArgb(191, 219, 254)); } }
        public static Color ActiveBorder { get { return Pick(SystemColors.HighlightText, Color.FromArgb(96, 165, 250), Color.FromArgb(37, 99, 235)); } }

        public static Color DisabledFill { get { return Pick(SystemColors.Window, Color.FromArgb(23, 31, 46), Color.FromArgb(232, 237, 244)); } }
        public static Color DisabledBorder { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(37, 48, 69), Color.FromArgb(203, 213, 225)); } }
        public static Color DisabledText { get { return Pick(SystemColors.GrayText, Color.FromArgb(100, 116, 139), Color.FromArgb(100, 116, 139)); } }

        public static Color StatusOkBg { get { return Pick(SystemColors.Window, Color.FromArgb(15, 38, 30), Color.FromArgb(236, 253, 243)); } }
        public static Color StatusOkBorder { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(31, 92, 69), Color.FromArgb(134, 239, 172)); } }
        public static Color StatusOkText { get { return Pick(SystemColors.WindowText, Color.FromArgb(110, 231, 183), Color.FromArgb(22, 101, 52)); } }

        public static Color StatusErrorBg { get { return Pick(SystemColors.Window, Color.FromArgb(43, 20, 25), Color.FromArgb(254, 242, 242)); } }
        public static Color StatusErrorBorder { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(127, 41, 51), Color.FromArgb(252, 165, 165)); } }
        public static Color StatusErrorText { get { return Pick(SystemColors.WindowText, Color.FromArgb(252, 165, 165), Color.FromArgb(153, 27, 27)); } }

        public static Color StatusInfoBg { get { return Pick(SystemColors.Window, Color.FromArgb(20, 32, 51), Color.FromArgb(239, 246, 255)); } }
        public static Color StatusInfoBorder { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(44, 67, 102), Color.FromArgb(147, 197, 253)); } }
        public static Color StatusInfoText { get { return Pick(SystemColors.WindowText, Color.FromArgb(147, 197, 253), Color.FromArgb(30, 64, 175)); } }

        public static Color KeyCapFill { get { return Pick(SystemColors.ButtonFace, Color.FromArgb(26, 35, 51), Color.FromArgb(255, 255, 255)); } }
        public static Color KeyCapBorder { get { return Pick(SystemColors.WindowText, Color.FromArgb(46, 60, 84), Color.FromArgb(203, 213, 225)); } }
        public static Color KeyCapLip { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(13, 19, 29), Color.FromArgb(184, 197, 214)); } }
        public static Color KeyCapText { get { return Pick(SystemColors.ControlText, Color.FromArgb(226, 232, 240), Color.FromArgb(15, 23, 42)); } }
        public static Color KeyCapHoverFill { get { return Pick(SystemColors.ControlLight, Color.FromArgb(35, 48, 71), Color.FromArgb(239, 246, 255)); } }
        public static Color KeyCapHoverBorder { get { return Pick(SystemColors.Highlight, Color.FromArgb(96, 165, 250), Color.FromArgb(96, 165, 250)); } }
        public static Color KeyCapSelectedFill { get { return Pick(SystemColors.Highlight, Color.FromArgb(37, 99, 235), Color.FromArgb(37, 99, 235)); } }
        public static Color KeyCapSelectedBorder { get { return Pick(SystemColors.HighlightText, Color.FromArgb(96, 165, 250), Color.FromArgb(29, 78, 216)); } }
        public static Color KeyCapSelectedText { get { return Pick(SystemColors.HighlightText, Color.White, Color.White); } }
        public static Color KeyCapDisabledFill { get { return Pick(SystemColors.Window, Color.FromArgb(18, 24, 36), Color.FromArgb(226, 232, 240)); } }
        public static Color KeyCapDisabledBorder { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(30, 39, 56), Color.FromArgb(203, 213, 225)); } }
        public static Color KeyCapDisabledText { get { return Pick(SystemColors.GrayText, Color.FromArgb(71, 85, 105), Color.FromArgb(100, 116, 139)); } }

        public static Color ChordChipFill { get { return Pick(SystemColors.Control, Color.FromArgb(24, 36, 56), Color.FromArgb(239, 246, 255)); } }
        public static Color ChordChipBorder { get { return Pick(SystemColors.WindowText, Color.FromArgb(56, 84, 128), Color.FromArgb(147, 197, 253)); } }
        public static Color ChordChipTopHighlight { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(75, 114, 173), Color.FromArgb(255, 255, 255)); } }
        public static Color ChordChipText { get { return Pick(SystemColors.ControlText, Color.FromArgb(248, 250, 252), Color.FromArgb(30, 58, 138)); } }
        public static Color ChordPlaceholderFill { get { return Pick(SystemColors.Window, Color.FromArgb(17, 24, 37), Color.FromArgb(241, 245, 249)); } }
        public static Color ChordPlaceholderBorder { get { return Pick(SystemColors.WindowFrame, Color.FromArgb(42, 54, 77), Color.FromArgb(203, 213, 225)); } }

        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;

        public static void ApplyTitleBarTheme(IntPtr handle)
        {
            if (handle == IntPtr.Zero || IsHighContrast)
            {
                return;
            }

            try
            {
                int useDark = IsDark ? 1 : 0;
                if (DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkModeBefore20H1, ref useDark, sizeof(int));
                }
            }
            catch
            {
                // Ignore DWM failures on unsupported Windows builds.
            }
        }

        public static void ApplyDarkTitleBar(IntPtr handle)
        {
            ApplyTitleBarTheme(handle);
        }

        public static GraphicsPath CreateRoundedPath(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            if (bounds.Width <= 0f || bounds.Height <= 0f)
            {
                return path;
            }

            float clamped = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f);
            if (clamped <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            float diameter = clamped * 2f;
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int attributeSize);
    }

    internal sealed class HudButton : Button
    {
        private bool isPrimary;
        private bool isActive;
        private bool isHovered;
        private bool isPressed;

        public HudButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(14, 4, 14, 4);
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsPrimary
        {
            get { return isPrimary; }
            set
            {
                if (isPrimary != value)
                {
                    isPrimary = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsActive
        {
            get { return isActive; }
            set
            {
                if (isActive != value)
                {
                    isActive = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float CornerRadius { get; set; } = 8f;

        protected override void OnMouseEnter(EventArgs e)
        {
            isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            isHovered = false;
            isPressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                isPressed = true;
                Invalidate();
            }

            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            isPressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            isPressed = false;
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics graphics = pevent.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBack = Parent != null ? Parent.BackColor : DarkHudTheme.PageBackground;
            using (var clearBrush = new SolidBrush(parentBack))
            {
                graphics.FillRectangle(clearBrush, ClientRectangle);
            }

            bool highContrast = DarkHudTheme.IsHighContrast;
            Color fill;
            Color border;
            Color textColor;

            if (!Enabled)
            {
                fill = DarkHudTheme.DisabledFill;
                border = DarkHudTheme.DisabledBorder;
                textColor = DarkHudTheme.DisabledText;
            }
            else if (isPrimary)
            {
                fill = isPressed ? DarkHudTheme.PrimaryPressed
                    : isHovered ? DarkHudTheme.PrimaryHover
                    : DarkHudTheme.PrimaryFill;
                border = highContrast ? SystemColors.WindowText : fill;
                textColor = DarkHudTheme.PrimaryText;
            }
            else if (isActive)
            {
                fill = isPressed ? DarkHudTheme.SecondaryPressed
                    : isHovered ? DarkHudTheme.ActiveHover
                    : DarkHudTheme.ActiveFill;
                border = DarkHudTheme.ActiveBorder;
                textColor = highContrast ? SystemColors.HighlightText : DarkHudTheme.Accent;
            }
            else
            {
                fill = isPressed ? DarkHudTheme.SecondaryPressed
                    : isHovered ? DarkHudTheme.SecondaryHover
                    : DarkHudTheme.SecondaryFill;
                border = highContrast
                    ? SystemColors.WindowText
                    : isHovered ? DarkHudTheme.BorderStrong : DarkHudTheme.Border;
                textColor = highContrast && (isHovered || isPressed)
                    ? SystemColors.HighlightText
                    : DarkHudTheme.Ink;
            }

            float scale = DeviceDpi / 96f;
            float radius = CornerRadius * scale;
            var rect = new RectangleF(0.5f, 0.5f, Math.Max(1f, Width - 1.5f), Math.Max(1f, Height - 1.5f));

            using (GraphicsPath path = DarkHudTheme.CreateRoundedPath(rect, radius))
            using (var fillBrush = new SolidBrush(fill))
            using (var borderPen = new Pen(border, isActive ? 1.5f : 1f))
            {
                graphics.FillPath(fillBrush, path);
                graphics.DrawPath(borderPen, path);
            }

            if (Focused && ShowFocusCues)
            {
                var focusRect = RectangleF.Inflate(rect, -2.5f, -2.5f);
                Color ringColor = isPrimary && !highContrast ? Color.White : DarkHudTheme.FocusRing;
                using (GraphicsPath focusPath = DarkHudTheme.CreateRoundedPath(focusRect, Math.Max(2f, radius - 2f)))
                using (var focusPen = new Pen(ringColor, 2f))
                {
                    graphics.DrawPath(focusPen, focusPath);
                }
            }

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            if (!ShowKeyboardCues)
            {
                flags |= TextFormatFlags.HidePrefix;
            }

            TextRenderer.DrawText(graphics, Text, Font, ClientRectangle, textColor, flags);
        }
    }

    internal sealed class HudCardPanel : Panel
    {
        private Color cardFillColor = DarkHudTheme.Surface;
        private Color cardBorderColor = DarkHudTheme.Border;
        private float cornerRadius = 10f;

        public HudCardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = DarkHudTheme.Surface;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color CardFillColor
        {
            get { return cardFillColor; }
            set
            {
                if (cardFillColor != value)
                {
                    cardFillColor = value;
                    BackColor = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color CardBorderColor
        {
            get { return cardBorderColor; }
            set
            {
                if (cardBorderColor != value)
                {
                    cardBorderColor = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float CornerRadius
        {
            get { return cornerRadius; }
            set
            {
                if (Math.Abs(cornerRadius - value) > 0.01f)
                {
                    cornerRadius = value;
                    Invalidate();
                }
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBack = Parent != null ? Parent.BackColor : DarkHudTheme.PageBackground;
            using (var parentBrush = new SolidBrush(parentBack))
            {
                graphics.FillRectangle(parentBrush, ClientRectangle);
            }

            float radius = cornerRadius * (DeviceDpi / 96f);
            var rect = new RectangleF(0.5f, 0.5f, Math.Max(1f, Width - 1.5f), Math.Max(1f, Height - 1.5f));
            using (GraphicsPath path = DarkHudTheme.CreateRoundedPath(rect, radius))
            using (var fillBrush = new SolidBrush(cardFillColor))
            using (var borderPen = new Pen(cardBorderColor, 1f))
            {
                graphics.FillPath(fillBrush, path);
                graphics.DrawPath(borderPen, path);
            }
        }
    }

    internal sealed class ChordKeycapsControl : Control
    {
        private readonly List<string> keycaps = new List<string>();
        private bool isPending;
        private bool isPlaceholder;
        private Font chipFont;
        private Font plusFont;

        public ChordKeycapsControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
            MinimumSize = new Size(0, 40);
            Height = 40;
            chipFont = new Font("Segoe UI", 12F, FontStyle.Bold);
            plusFont = new Font("Segoe UI", 11F, FontStyle.Bold);
        }

        public void SetChord(uint modifiers, uint virtualKey, bool recording)
        {
            keycaps.Clear();
            if ((modifiers & NativeMethods.ModControl) != 0) keycaps.Add("Ctrl");
            if ((modifiers & NativeMethods.ModAlt) != 0) keycaps.Add("Alt");
            if ((modifiers & NativeMethods.ModShift) != 0) keycaps.Add("Shift");
            if ((modifiers & NativeMethods.ModWin) != 0) keycaps.Add("Win");

            string keyText = ShortcutDefinition.GetKeyDisplayText(virtualKey);
            if (!string.IsNullOrEmpty(keyText))
            {
                keycaps.Add(keyText);
            }

            string chord = ShortcutDefinition.GetChordDisplayText(modifiers, virtualKey);
            if (string.IsNullOrEmpty(chord))
            {
                isPlaceholder = true;
                isPending = recording;
                Text = recording ? L10n.Text("PressKeys") : L10n.Text("ChooseKeys");
            }
            else
            {
                isPlaceholder = false;
                isPending = virtualKey == 0;
                Text = chord + (virtualKey == 0 ? " + …" : string.Empty);
            }

            AccessibleName = L10n.Text("SelectedShortcut", Text);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                chipFont?.Dispose();
                plusFont?.Dispose();
            }

            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBack = Parent != null ? Parent.BackColor : DarkHudTheme.Surface;
            using (var bgBrush = new SolidBrush(parentBack))
            {
                graphics.FillRectangle(bgBrush, ClientRectangle);
            }

            float scale = DeviceDpi / 96f;
            float chipHeight = Math.Min(Height - 4f, 34f * scale);
            float top = (Height - chipHeight) / 2f;
            float x = 0f;
            float radius = 7f * scale;

            if (isPlaceholder)
            {
                Size textSize = TextRenderer.MeasureText(graphics, Text, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
                float pillWidth = Math.Min(Width - 2f, textSize.Width + 24f * scale);
                var pillRect = new RectangleF(x + 0.5f, top + 0.5f, pillWidth, chipHeight - 1f);
                using (GraphicsPath path = DarkHudTheme.CreateRoundedPath(pillRect, radius))
                using (var fillBrush = new SolidBrush(DarkHudTheme.ChordPlaceholderFill))
                using (var borderPen = new Pen(isPending ? DarkHudTheme.Accent : DarkHudTheme.ChordPlaceholderBorder, 1f))
                {
                    graphics.FillPath(fillBrush, path);
                    graphics.DrawPath(borderPen, path);
                }

                TextRenderer.DrawText(
                    graphics,
                    Text,
                    Font,
                    Rectangle.Round(pillRect),
                    isPending ? DarkHudTheme.Accent : DarkHudTheme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                return;
            }

            for (int index = 0; index < keycaps.Count; index++)
            {
                if (index > 0)
                {
                    DrawPlus(graphics, ref x, top, chipHeight, scale);
                }

                string label = keycaps[index];
                bool isMainKey = index == keycaps.Count - 1 && !isPending;
                DrawKeycap(graphics, label, isMainKey, ref x, top, chipHeight, radius, scale);
            }

            if (isPending)
            {
                DrawPlus(graphics, ref x, top, chipHeight, scale);
                DrawPendingEllipsis(graphics, ref x, top, chipHeight, radius, scale);
            }
        }

        private void DrawPlus(Graphics graphics, ref float x, float top, float chipHeight, float scale)
        {
            float width = 20f * scale;
            var rect = new Rectangle((int)x, (int)top, (int)width, (int)chipHeight);
            TextRenderer.DrawText(
                graphics,
                "+",
                plusFont,
                rect,
                DarkHudTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            x += width;
        }

        private void DrawKeycap(
            Graphics graphics,
            string label,
            bool isMainKey,
            ref float x,
            float top,
            float chipHeight,
            float radius,
            float scale)
        {
            Size measured = TextRenderer.MeasureText(graphics, label, chipFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            float minWidth = 36f * scale;
            float chipWidth = Math.Max(minWidth, measured.Width + 20f * scale);
            if (x + chipWidth > Width - 2f)
            {
                chipWidth = Math.Max(20f, Width - 2f - x);
            }

            var rect = new RectangleF(x + 0.5f, top + 0.5f, chipWidth, chipHeight - 1f);
            Color fill = DarkHudTheme.ChordChipFill;
            Color border = isMainKey && !DarkHudTheme.IsHighContrast
                ? DarkHudTheme.Accent
                : DarkHudTheme.ChordChipBorder;
            Color textColor = isMainKey && !DarkHudTheme.IsHighContrast
                ? DarkHudTheme.Accent
                : DarkHudTheme.ChordChipText;

            using (GraphicsPath path = DarkHudTheme.CreateRoundedPath(rect, radius))
            using (var fillBrush = new SolidBrush(fill))
            using (var borderPen = new Pen(border, 1f))
            {
                graphics.FillPath(fillBrush, path);
                graphics.DrawPath(borderPen, path);
            }

            if (!DarkHudTheme.IsHighContrast)
            {
                using (var highlightPen = new Pen(DarkHudTheme.ChordChipTopHighlight, 1f))
                {
                    graphics.DrawLine(highlightPen, rect.Left + radius, rect.Top + 1f, rect.Right - radius, rect.Top + 1f);
                }
            }

            TextRenderer.DrawText(
                graphics,
                label,
                chipFont,
                Rectangle.Round(rect),
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            x += chipWidth;
        }

        private void DrawPendingEllipsis(Graphics graphics, ref float x, float top, float chipHeight, float radius, float scale)
        {
            float chipWidth = 36f * scale;
            var rect = new RectangleF(x + 0.5f, top + 0.5f, chipWidth, chipHeight - 1f);
            using (GraphicsPath path = DarkHudTheme.CreateRoundedPath(rect, radius))
            using (var fillBrush = new SolidBrush(DarkHudTheme.ChordPlaceholderFill))
            using (var borderPen = new Pen(DarkHudTheme.Accent, 1f))
            {
                borderPen.DashStyle = DashStyle.Dash;
                graphics.FillPath(fillBrush, path);
                graphics.DrawPath(borderPen, path);
            }

            TextRenderer.DrawText(
                graphics,
                "…",
                chipFont,
                Rectangle.Round(rect),
                DarkHudTheme.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            x += chipWidth;
        }
    }
}
