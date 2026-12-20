using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherOverlay
    {
        public void RefreshTheme()
        {
            RefreshThemePalette();
            DisposeBitmaps(panelBackgrounds.Values);
            panelBackgrounds.Clear();
            panelBackgroundTheme = null;
            if (Visible)
            {
                Invalidate();
            }
        }

        private void RefreshThemePalette()
        {
            theme = OverlayThemePalette.Current();
            BackColor = theme.FormBackground;
            searchBox.BackColor = theme.SearchBackground;
            searchBox.ForeColor = theme.SearchForeground;
        }

        protected override void OnPaint(PaintEventArgs eventArgs)
        {
            base.OnPaint(eventArgs);
            long perfPaintStart = PerfTrace ? Stopwatch.GetTimestamp() : 0;
            OverlayThemePalette currentTheme = OverlayThemePalette.Current();
            if (!ReferenceEquals(theme, currentTheme)
                && (theme.IsHighContrast != currentTheme.IsHighContrast || !currentTheme.IsHighContrast))
            {
                RefreshThemePalette();
            }

            Graphics graphics = eventArgs.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.ScaleTransform(uiScale, uiScale);

            float logicalWidth = ClientSize.Width / uiScale;
            float logicalHeight = ClientSize.Height / uiScale;

            // The anti-aliased gradient panel is drawn once per size, not on every paint.
            // Filling it was about 30% of paint time (dotnet-trace).
            InterpolationMode panelInterpolation = graphics.InterpolationMode;
            graphics.ResetTransform();
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.DrawImage(GetPanelBackground(), new Rectangle(Point.Empty, ClientSize));
            graphics.InterpolationMode = panelInterpolation;
            graphics.ScaleTransform(uiScale, uiScale);

            DrawHeader(graphics, logicalWidth);
            DrawTabs(graphics, logicalWidth);
            DrawSearch(graphics, logicalWidth);
            DrawWindows(graphics, logicalWidth);
            DrawFooter(graphics, logicalWidth, logicalHeight);
            if (PerfTrace)
            {
                LogPaintTiming(perfPaintStart);
            }
        }

        private void LogPaintTiming(long paintStart)
        {
            long now = Stopwatch.GetTimestamp();
            string message = "perf paint=" + PerfMs(paintStart, now)
                + " rows=" + Math.Min(visibleCapacity, VisibleWindows.Count);
            if (perfKeyTimestamp != 0)
            {
                message += " key=" + perfKeyName + " keyToPaint=" + PerfMs(perfKeyTimestamp, now);
                perfKeyTimestamp = 0;
            }

            DiagnosticLog.Write(message);
        }

        private void DrawWindows(Graphics graphics, float width)
        {
            if (windows == null)
            {
                return;
            }

            if (VisibleWindows.Count == 0)
            {
                using (var titleBrush = new SolidBrush(theme.RowTitle))
                using (var detailBrush = new SolidBrush(theme.Subtitle))
                {
                    DrawCenteredString(
                        graphics,
                        string.IsNullOrEmpty(searchBox.Text)
                            ? tabs[activeTab].EmptyText
                            : L10n.Text("NoMatches"),
                        itemTitleFont,
                        titleBrush,
                        new RectangleF(16f, HeaderHeight + 10f, width - 32f, 24f));
                    DrawCenteredString(
                        graphics,
                        !string.IsNullOrEmpty(searchBox.Text)
                            ? L10n.Text("ChangeOrClearSearch")
                            : string.Empty,
                        detailFont,
                        detailBrush,
                        new RectangleF(16f, HeaderHeight + 36f, width - 32f, 20f));
                }

                return;
            }

            int lastIndex = Math.Min(
                VisibleWindows.Count,
                firstVisibleIndex + visibleCapacity);
            for (int index = firstVisibleIndex; index < lastIndex; index++)
            {
                int slot = index - firstVisibleIndex;
                float y = HeaderHeight + slot * ItemHeight;
                DrawWindow(graphics, VisibleWindows[index], index,
                    index == selectedIndex && !searchFocused, y, width);
            }

            if (VisibleWindows.Count > visibleCapacity)
            {
                DrawScrollIndicator(graphics, width);
            }
        }

        private void DrawWindow(
            Graphics graphics,
            AppWindow window,
            int index,
            bool selected,
            float y,
            float width)
        {
            var itemBounds = new RectangleF(10f, y + 5f, width - 20f, ItemHeight - 10f);

            if (selected)
            {
                using (GraphicsPath itemPath = CreateRoundedRectangle(itemBounds, 11f))
                using (var selectedBrush = new LinearGradientBrush(
                    itemBounds,
                    theme.RowSelectedLeft,
                    theme.RowSelectedRight,
                    LinearGradientMode.Horizontal))
                using (var selectedBorder = new Pen(theme.RowSelectedBorder, 1f))
                using (var accentBrush = new SolidBrush(theme.SelectedAccent))
                using (GraphicsPath accentPill = CreateRoundedRectangle(
                    new RectangleF(itemBounds.X + 3f, itemBounds.Y + 10f, 3f, itemBounds.Height - 20f),
                    1.5f))
                {
                    graphics.FillPath(selectedBrush, itemPath);
                    graphics.DrawPath(selectedBorder, itemPath);
                    graphics.FillPath(accentBrush, accentPill);
                }
            }

            var iconBounds = new RectangleF(25f, y + 16f, 36f, 36f);
            InterpolationMode interpolation = graphics.InterpolationMode;
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.DrawImage(GetIconBitmap(window), iconBounds);
            graphics.InterpolationMode = interpolation;

            string minimizedBadge = window.IsMinimized ? L10n.Text("MinimizedBadge") : null;
            string desktopBadge = window.IsOnAnotherDesktop ? L10n.Text("OtherDesktopBadge") : null;

            const float badgeRightInset = 24f;
            const float badgeGap = 6f;
            const float badgeHeight = 20f;
            const float badgePadding = 12f;
            float minimizedWidth = minimizedBadge == null
                ? 0f
                : Math.Max(68f, graphics.MeasureString(minimizedBadge, badgeFont).Width + badgePadding);
            float desktopWidth = desktopBadge == null
                ? 0f
                : Math.Max(56f, graphics.MeasureString(desktopBadge, badgeFont).Width + badgePadding);
            float totalBadgeWidth = (minimizedBadge != null ? minimizedWidth : 0f)
                + (desktopBadge != null ? desktopWidth : 0f)
                + (minimizedBadge != null && desktopBadge != null ? badgeGap : 0f);
            float textRight = totalBadgeWidth == 0f
                ? width - 22f
                : width - badgeRightInset - totalBadgeWidth - 8f;
            var titleBounds = new RectangleF(
                76f,
                y + 11f,
                Math.Max(20f, textRight - 76f),
                23f);
            const float modifiedBadgeWidth = 64f;
            const float numberRightInset = 24f;
            const float numberGap = 8f;
            float detailRight = index < 9
                ? width - numberRightInset - modifiedBadgeWidth - numberGap
                : width - 22f;
            var detailBounds = new RectangleF(76f, y + 36f, Math.Max(20f, detailRight - 76f), 18f);

            using (var titleBrush = new SolidBrush(
                selected
                    ? theme.RowSelectedTitle
                    : theme.RowTitle))
            using (var detailBrush = new SolidBrush(
                selected
                    ? theme.RowSelectedDetail
                    : theme.RowDetail))
            using (StringFormat titleFormat = CreateEllipsisFormat())
            using (StringFormat detailFormat = CreateEllipsisFormat())
            {
                graphics.DrawString(
                    window.Title,
                    itemTitleFont,
                    titleBrush,
                    titleBounds,
                    titleFormat);
                graphics.DrawString(
                    GetDetailText(window),
                    detailFont,
                    detailBrush,
                    detailBounds,
                    detailFormat);
            }

            if (index < 9)
            {
                float numberWidth = searchFocused ? modifiedBadgeWidth : 22f;
                var numberBounds = new RectangleF(width - numberRightInset - numberWidth, y + 35f, numberWidth, 20f);
                using (GraphicsPath numberPath = CreateRoundedRectangle(numberBounds, 4f))
                using (var numberBackground = new SolidBrush(theme.NumberBackground))
                using (var numberBrush = new SolidBrush(theme.NumberForeground))
                {
                    graphics.FillPath(numberBackground, numberPath);
                    if (selected)
                    {
                        using (var numberBorder = new Pen(theme.RowSelectedBorder, 1f))
                        {
                            graphics.DrawPath(numberBorder, numberPath);
                        }
                    }

                    DrawCenteredString(
                        graphics, GetNumberShortcutLabel(index), shortcutFont, numberBrush, numberBounds);
                }
            }

            if (totalBadgeWidth > 0f)
            {
                float badgeRight = width - badgeRightInset;
                using (var badgeBrush = new SolidBrush(theme.BadgeBackground))
                using (var badgeTextBrush = new SolidBrush(theme.BadgeForeground))
                {
                    if (minimizedBadge != null)
                    {
                        var badgeBounds = new RectangleF(badgeRight - minimizedWidth, y + 11f, minimizedWidth, badgeHeight);
                        using (GraphicsPath badgePath = CreateRoundedRectangle(badgeBounds, 7f))
                        {
                            graphics.FillPath(badgeBrush, badgePath);
                            DrawCenteredString(
                                graphics,
                                minimizedBadge,
                                badgeFont,
                                badgeTextBrush,
                                badgeBounds);
                        }

                        badgeRight -= minimizedWidth + badgeGap;
                    }

                    if (desktopBadge != null)
                    {
                        var badgeBounds = new RectangleF(badgeRight - desktopWidth, y + 11f, desktopWidth, badgeHeight);
                        using (GraphicsPath badgePath = CreateRoundedRectangle(badgeBounds, 7f))
                        {
                            graphics.FillPath(badgeBrush, badgePath);
                            DrawCenteredString(
                                graphics,
                                desktopBadge,
                                badgeFont,
                                badgeTextBrush,
                                badgeBounds);
                        }
                    }
                }
            }
        }

        private void DrawScrollIndicator(Graphics graphics, float width)
        {
            float trackTop = HeaderHeight + 10f;
            float trackHeight = visibleCapacity * ItemHeight - 20f;
            float thumbHeight = Math.Max(
                24f,
                trackHeight * visibleCapacity / VisibleWindows.Count);
            float progress = VisibleWindows.Count == visibleCapacity
                ? 0f
                : (float)firstVisibleIndex / (VisibleWindows.Count - visibleCapacity);
            float thumbTop = trackTop + (trackHeight - thumbHeight) * progress;

            using (var trackBrush = new SolidBrush(theme.ScrollTrack))
            using (var thumbBrush = new SolidBrush(theme.ScrollThumb))
            {
                graphics.FillRectangle(trackBrush, width - 6f, trackTop, 2f, trackHeight);
                graphics.FillRectangle(thumbBrush, width - 7f, thumbTop, 4f, thumbHeight);
            }
        }

        // Row icons are scaled once per executable and reused across opens; windows without
        // a path keep a per-open bitmap. Icon conversion was about 25% of paint time on each
        // open before this cache (dotnet-trace).
        private Bitmap GetIconBitmap(AppWindow window)
        {
            int size = Math.Max(1, (int)Math.Round(36f * uiScale));
            string path = window.ExecutablePath;
            bool shared = !string.IsNullOrEmpty(path);
            Bitmap bitmap;
            if (shared
                ? pathBitmaps.TryGetValue(path, out bitmap)
                : iconBitmaps.TryGetValue(window, out bitmap))
            {
                if (bitmap.Width == size)
                {
                    return bitmap;
                }

                bitmap.Dispose();
            }

            bitmap = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Bitmap source = window.Icon.ToBitmap())
            using (Graphics scaled = Graphics.FromImage(bitmap))
            {
                scaled.InterpolationMode = InterpolationMode.HighQualityBicubic;
                scaled.PixelOffsetMode = PixelOffsetMode.HighQuality;
                scaled.DrawImage(source, 0, 0, size, size);
            }

            if (shared)
            {
                if (pathBitmaps.Count >= 256)
                {
                    DisposeBitmaps(pathBitmaps.Values);
                    pathBitmaps.Clear();
                }

                pathBitmaps[path] = bitmap;
            }
            else
            {
                iconBitmaps[window] = bitmap;
            }

            return bitmap;
        }

        private static void DisposeBitmaps(IEnumerable<Bitmap> bitmaps)
        {
            foreach (Bitmap bitmap in bitmaps)
            {
                bitmap.Dispose();
            }
        }

        // The anti-aliased panel is drawn once per window size; opening search and a
        // different row count change the size, so a few sizes are kept.
        private Bitmap GetPanelBackground()
        {
            var size = new Size(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height));
            if (panelBackgroundScale != uiScale || !ReferenceEquals(panelBackgroundTheme, theme))
            {
                DisposeBitmaps(panelBackgrounds.Values);
                panelBackgrounds.Clear();
                panelBackgroundScale = uiScale;
                panelBackgroundTheme = theme;
            }

            Bitmap cached;
            if (panelBackgrounds.TryGetValue(size, out cached))
            {
                return cached;
            }

            if (panelBackgrounds.Count >= 8)
            {
                DisposeBitmaps(panelBackgrounds.Values);
                panelBackgrounds.Clear();
            }

            var background = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
            using (Graphics graphics = Graphics.FromImage(background))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.ScaleTransform(uiScale, uiScale);
                var bounds = new RectangleF(0f, 0f, size.Width / uiScale, size.Height / uiScale);
                using (GraphicsPath panelPath = CreateRoundedRectangle(bounds, 16f))
                using (var panelBrush = new LinearGradientBrush(
                    bounds,
                    theme.PanelTop,
                    theme.PanelBottom,
                    LinearGradientMode.Vertical))
                using (var borderPen = new Pen(theme.PanelBorder, 1f))
                {
                    graphics.FillPath(panelBrush, panelPath);
                    graphics.DrawPath(borderPen, panelPath);
                }
            }

            panelBackgrounds[size] = background;
            return background;
        }
    }
}
