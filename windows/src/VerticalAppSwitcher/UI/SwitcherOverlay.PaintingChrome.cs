using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherOverlay
    {
        private void DrawHeader(Graphics graphics, float width)
        {
            using (var titleBrush = new SolidBrush(theme.HeaderTitle))
            using (var subtitleBrush = new SolidBrush(theme.Subtitle))
            using (var chipBrush = new SolidBrush(shortcutChipHovered
                ? theme.ChipHoverBackground
                : theme.ChipBackground))
            using (var chipBorder = new Pen(shortcutChipHovered
                ? theme.ChipHoverBorder
                : theme.ChipBorder, 1f))
            using (var accentBrush = new SolidBrush(shortcutChipHovered && theme.IsHighContrast
                ? theme.TabSelectedForeground
                : theme.Accent))
            using (var dividerPen = new Pen(theme.Divider, 1f))
            {
                graphics.DrawString(
                    L10n.Text("AppSwitcher"),
                    headerFont,
                    titleBrush,
                    new PointF(20f, 15f));

                using (StringFormat subtitleFormat = CreateEllipsisFormat())
                {
                    graphics.DrawString(
                        tabs[activeTab].Description,
                        subtitleFont,
                        subtitleBrush,
                        new RectangleF(21f, 48f, Math.Max(0f, width - 42f), 20f),
                        subtitleFormat);
                }

                string chipText = invocationShortcut;
                float maximumChipWidth = width - 174f;
                float shortcutWidth = graphics.MeasureString(
                    chipText,
                    shortcutFont).Width;
                float chipWidth = Math.Min(
                    maximumChipWidth,
                    Math.Max(72f, shortcutWidth + 18f));
                shortcutChipBounds = new RectangleF(
                    width - chipWidth - 16f,
                    13f,
                    chipWidth,
                    28f);
                RectangleF chipBounds = shortcutChipBounds;
                using (GraphicsPath chipPath = CreateRoundedRectangle(chipBounds, 8f))
                {
                    graphics.FillPath(chipBrush, chipPath);
                    graphics.DrawPath(chipBorder, chipPath);
                }

                if (shortcutWidth <= chipWidth - 12f)
                {
                    DrawCenteredString(
                        graphics,
                        chipText,
                        shortcutFont,
                        accentBrush,
                        chipBounds);
                }
                else
                {
                    using (var fittedFont = new Font(
                        shortcutFont.FontFamily,
                        shortcutFont.Size * (chipWidth - 12f) / shortcutWidth,
                        shortcutFont.Style,
                        GraphicsUnit.Pixel))
                    {
                        DrawCenteredString(
                            graphics,
                            chipText,
                            fittedFont,
                            accentBrush,
                            chipBounds);
                    }
                }

                graphics.DrawLine(dividerPen, 12f, HeaderHeight - 1f, width - 12f, HeaderHeight - 1f);
            }
        }

        private void DrawTabs(Graphics graphics, float width)
        {
            for (int index = 0; index < tabs.Length; index++)
            {
                bool selected = index == activeTab;
                RectangleF bounds = GetTabBounds(index, width);
                using (GraphicsPath path = CreateRoundedRectangle(bounds, 8f))
                using (var background = new SolidBrush(selected
                    ? theme.TabSelectedBackground
                    : theme.TabBackground))
                using (var foreground = new SolidBrush(selected
                    ? theme.TabSelectedForeground
                    : theme.TabForeground))
                using (var accent = new SolidBrush(selected && theme.IsHighContrast
                    ? theme.SelectedAccent
                    : theme.Accent))
                {
                    graphics.FillPath(background, path);
                    if (selected && !theme.IsHighContrast)
                    {
                        using (var selectedBorder = new Pen(theme.RowSelectedBorder, 1f))
                        {
                            graphics.DrawPath(selectedBorder, path);
                        }
                    }

                    DrawCenteredString(
                        graphics,
                        tabs[index].Title,
                        shortcutFont,
                        foreground,
                        new RectangleF(bounds.X, bounds.Y + 3f, bounds.Width, 17f));
                    DrawCenteredString(
                        graphics,
                        tabs[index].FilteredWindows.Count.ToString(),
                        detailFont,
                        foreground,
                        new RectangleF(bounds.X, bounds.Y + 19f, bounds.Width, 16f));
                    if (selected)
                    {
                        graphics.FillRectangle(
                            accent,
                            bounds.X + 10f,
                            bounds.Bottom - 2.5f,
                            bounds.Width - 20f,
                            2.5f);
                    }
                }
            }
        }

        private RectangleF GetTabBounds(int index, float width)
        {
            float tabWidth = (width - 24f - (tabs.Length - 1) * TabGap)
                / tabs.Length;
            return new RectangleF(
                12f + index * (tabWidth + TabGap),
                TabTop,
                tabWidth,
                TabHeight);
        }

        private static RectangleF GetSearchBounds(float width)
        {
            return new RectangleF(16f, 122f, width - 32f, 34f);
        }

        private void DrawSearch(Graphics graphics, float width)
        {
            if (!searchExpanded)
            {
                return;
            }

            using (var background = new SolidBrush(searchBox.BackColor))
            using (var border = new Pen(searchFocused
                ? theme.SearchFocusedBorder
                : theme.SearchBorder, searchFocused ? 2f : 1f))
            using (GraphicsPath path = CreateRoundedRectangle(GetSearchBounds(width), 7f))
            {
                graphics.FillPath(background, path);
                graphics.DrawPath(border, path);
            }
        }

        private void DrawFooter(Graphics graphics, float width, float height)
        {
            AppWindow selected = GetSelectedWindow();
            bool canCloseWindow = selected != null && selected.IsOpen && selected.Handle != IntPtr.Zero;
            bool canCloseTray = selected != null && selected.IsOpen && selected.Handle == IntPtr.Zero && selected.IsTray;
            bool canForceQuit = selected != null && selected.IsOpen;
            bool canRemove = selected != null && selected.IsRecent && !selected.IsOpen;
            float top = height - FooterHeight;
            using (var dividerPen = new Pen(theme.Divider, 1f))
            using (var textBrush = new SolidBrush(theme.FooterText))
            {
                graphics.DrawLine(dividerPen, 12f, top, width - 12f, top);
                if (gamepadInputMode)
                {
                    float hintWidth = (width - 24f) / 4f;
                    DrawGamepadButtonHint(
                        graphics, "A", L10n.Text("Open"), Color.FromArgb(100, 206, 126), textBrush,
                        new RectangleF(12f, top + 6f, hintWidth, 22f));
                    DrawGamepadButtonHint(
                        graphics, "B", L10n.Text("Dismiss"), Color.FromArgb(246, 117, 121), textBrush,
                        new RectangleF(12f + hintWidth, top + 6f, hintWidth, 22f));
                    // Show only the buttons that act on the selected row.
                    if (canCloseWindow || canCloseTray || canRemove)
                    {
                        DrawGamepadButtonHint(
                            graphics, "X", canRemove ? L10n.Text("Remove") : L10n.Text("Close"), Color.FromArgb(99, 175, 249), textBrush,
                            new RectangleF(12f + hintWidth * 2f, top + 6f, hintWidth, 22f));
                    }

                    if (selected != null)
                    {
                        DrawGamepadButtonHint(
                            graphics, "Y", selected.IsPinned ? L10n.Text("Unpin") : L10n.Text("Pin"), Color.FromArgb(246, 210, 98), textBrush,
                            new RectangleF(12f + hintWidth * 3f, top + 6f, hintWidth, 22f));
                    }
                }
                else
                {
                    DrawCenteredString(
                        graphics,
                        searchFocused
                            ? L10n.Text("SearchFooter")
                            : L10n.Text("KeyboardFooter"),
                        detailFont,
                        textBrush,
                        new RectangleF(12f, top + 6f, width - 24f, 22f));
                }

                string footerText = actionMessage?.Text
                    ?? (gamepadInputMode || searchFocused
                        ? null
                        : GetRowHints(selected, canCloseWindow, canCloseTray, canForceQuit, canRemove));
                if (!string.IsNullOrEmpty(footerText))
                {
                    using (var format = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center,
                        Trimming = StringTrimming.EllipsisCharacter
                    })
                    {
                        graphics.DrawString(
                            footerText,
                            detailFont,
                            textBrush,
                            new RectangleF(12f, top + 30f, width - 24f, 24f),
                            format);
                    }
                }
            }
        }

        private static string GetRowHints(
            AppWindow selected,
            bool canCloseWindow,
            bool canCloseTray,
            bool canForceQuit,
            bool canRemove)
        {
            if (selected == null)
            {
                return null;
            }

            string hints = selected.IsPinned ? L10n.Text("UnpinHint") : L10n.Text("PinHint");
            if (canCloseWindow || canCloseTray)
            {
                hints += L10n.Text("CloseAndForceQuitHint");
            }
            else if (canRemove)
            {
                hints += L10n.Text("RemoveRecentHint");
            }
            else if (canForceQuit)
            {
                hints += L10n.Text("ForceQuitHint");
            }

            return hints + L10n.Text("OpenNumberHint");
        }

        private void DrawGamepadButtonHint(
            Graphics graphics,
            string button,
            string label,
            Color color,
            Brush textBrush,
            RectangleF bounds)
        {
            const float buttonSize = 20f;
            float labelWidth = graphics.MeasureString(label, detailFont).Width;
            float left = bounds.X
                + (bounds.Width - buttonSize - 6f - labelWidth) / 2f;
            var buttonBounds = new RectangleF(
                left,
                bounds.Y + (bounds.Height - buttonSize) / 2f,
                buttonSize,
                buttonSize);
            using (var buttonBrush = new SolidBrush(color))
            using (var letterBrush = new SolidBrush(theme.GamepadLetter))
            {
                graphics.FillEllipse(buttonBrush, buttonBounds);
                DrawCenteredString(
                    graphics,
                    button,
                    shortcutFont,
                    letterBrush,
                    buttonBounds);
            }

            DrawCenteredString(
                graphics,
                label,
                detailFont,
                textBrush,
                new RectangleF(buttonBounds.Right + 6f, bounds.Y, labelWidth, bounds.Height));
        }

        private static StringFormat CreateEllipsisFormat()
        {
            return new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
        }

        private static void DrawCenteredString(
            Graphics graphics,
            string text,
            Font font,
            Brush brush,
            RectangleF bounds)
        {
            using (var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            })
            {
                graphics.DrawString(text, font, brush, bounds, format);
            }
        }

        private static GraphicsPath CreateRoundedRectangle(
            RectangleF bounds,
            float radius)
        {
            float diameter = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
            path.AddArc(
                bounds.Right - diameter,
                bounds.Top,
                diameter,
                diameter,
                270f,
                90f);
            path.AddArc(
                bounds.Right - diameter,
                bounds.Bottom - diameter,
                diameter,
                diameter,
                0f,
                90f);
            path.AddArc(
                bounds.Left,
                bounds.Bottom - diameter,
                diameter,
                diameter,
                90f,
                90f);
            path.CloseFigure();
            return path;
        }
    }
}
