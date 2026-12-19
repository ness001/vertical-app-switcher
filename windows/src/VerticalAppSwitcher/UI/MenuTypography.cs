using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal static class LocalizedUiFont
    {
        private static readonly Lazy<string> ChineseFamily = new(FindChineseFamily);

        internal static Font Create(string defaultFamily, float size, FontStyle style, GraphicsUnit unit = GraphicsUnit.Point) =>
            new Font(L10n.IsSimplifiedChinese ? ChineseFamily.Value ?? defaultFamily : defaultFamily, size, style, unit);

        private static string FindChineseFamily()
        {
            foreach (string family in new[] { "Microsoft YaHei UI", "Microsoft YaHei" })
            {
                // GDI+ silently substitutes a font when the requested family is not installed.
                using var font = new Font(family, 9f, FontStyle.Regular);
                if (string.Equals(font.Name, family, StringComparison.OrdinalIgnoreCase)) return font.Name;
            }

            return null;
        }
    }

    // Set the font on every owner strip; explicit item fonts would be independently scaled by WinForms.
    internal sealed class MenuTypography(ContextMenuStrip menu) : IDisposable
    {
        private static readonly Lazy<string> ChineseFamily = new(() =>
            SelectChineseFamily(IsInstalledRegular, null));
        private readonly ChineseMenuTextRenderer chineseRenderer = new();
        private Font font;
        private bool chinese;

        internal void Refresh(Point location) => Refresh(SwitcherOverlay.GetUiScale(Screen.FromPoint(location)));

        internal void Refresh(float dpiScale)
        {
            using Font systemFont = SystemFonts.MenuFont;
            float size = Math.Max(1f, (float)Math.Round(systemFont.SizeInPoints * (96f / 72f) * dpiScale));
            bool useChinese = L10n.IsSimplifiedChinese;
            string family = useChinese ? ChineseFamily.Value ?? systemFont.Name : systemFont.Name;
            if (font != null && font.Size == size && chinese == useChinese && font.Name == family) return;

            var next = new Font(family, size, FontStyle.Regular, GraphicsUnit.Pixel);
            if (useChinese) menu.Renderer = chineseRenderer;
            else menu.Renderer = null;
            Apply(menu, next);
            font?.Dispose();
            font = next;
            chinese = useChinese;
        }

        internal static string SelectChineseFamily(Func<string, bool> available, string fallback)
        {
            foreach (string family in new[] { "Noto Sans SC", "Microsoft YaHei UI", "Microsoft YaHei" })
            {
                if (available(family)) return family;
            }
            return fallback;
        }

        private static bool IsInstalledRegular(string family)
        {
            try
            {
                // Unlike Font(string, ...), FontFamily does not silently substitute.
                using var candidate = new FontFamily(family);
                return candidate.IsStyleAvailable(FontStyle.Regular);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static void Apply(ToolStripDropDownMenu menu, Font font)
        {
            menu.SuspendLayout();
            try
            {
                menu.ShowImageMargin = false;
                menu.ShowCheckMargin = true;
                menu.Font = font;
                foreach (ToolStripItem item in menu.Items)
                {
                    if (item is ToolStripMenuItem { HasDropDownItems: true } parent && parent.DropDown is ToolStripDropDownMenu child)
                    {
                        Apply(child, font);
                    }
                }
            }
            finally
            {
                menu.ResumeLayout(true);
            }
        }

        public void Dispose()
        {
            menu.Dispose();
            font?.Dispose();
        }

        // The tray uses WinForms' default professional renderer. Keep its non-text
        // painting and contrast-theme behavior, including the native menu gutters.
        private sealed class ChineseMenuTextRenderer : ToolStripProfessionalRenderer
        {
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (SystemInformation.HighContrast || e.Item is not ToolStripMenuItem ||
                    e.TextDirection != ToolStripTextDirection.Horizontal || e.TextFont is not Font font ||
                    string.IsNullOrEmpty(e.Text) || e.TextRectangle.Width <= 0 || e.TextRectangle.Height <= 0)
                {
                    base.OnRenderItemText(e);
                    return;
                }

                Rectangle bounds = e.TextRectangle;
                using StringFormat format = StringFormat.GenericTypographic;
                format.FormatFlags |= StringFormatFlags.NoWrap;
                if ((e.TextFormat & TextFormatFlags.RightToLeft) != 0)
                    format.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
                format.HotkeyPrefix = (e.TextFormat & TextFormatFlags.NoPrefix) != 0 ? HotkeyPrefix.None :
                    (e.TextFormat & TextFormatFlags.HidePrefix) != 0 ? HotkeyPrefix.Hide : HotkeyPrefix.Show;

                Graphics graphics = e.Graphics;
                GraphicsState state = graphics.Save();
                try
                {
                    graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    // WinForms reserves the text column using GDI. Verify the GDI+ run fits
                    // before painting, so a long or unusual fallback label keeps native layout.
                    float width = graphics.MeasureString(e.Text, font, PointF.Empty, format).Width;
                    if (width <= bounds.Width)
                    {
                        bool right = (e.TextFormat & TextFormatFlags.Right) != 0;
                        float x = right ? bounds.Right - width : bounds.Left;
                        if ((format.FormatFlags & StringFormatFlags.DirectionRightToLeft) != 0) x += width;
                        FontFamily family = font.FontFamily;
                        float cellHeight = (family.GetCellAscent(font.Style) + family.GetCellDescent(font.Style)) *
                            font.GetHeight(graphics) / family.GetLineSpacing(font.Style);
                        float y = (float)Math.Round(bounds.Top + (bounds.Height - cellHeight) / 2f);
                        Color color = !e.Item.Enabled ? SystemColors.GrayText :
                            e.Item.Selected || e.Item.Pressed ? e.Item.ForeColor : e.TextColor;
                        using var brush = new SolidBrush(color);
                        graphics.SetClip(bounds, CombineMode.Intersect);
                        // Paint Han and Latin together so they share a baseline.
                        graphics.DrawString(e.Text, font, brush, new PointF(x, y), format);
                        return;
                    }
                }
                finally
                {
                    graphics.Restore(state);
                }

                base.OnRenderItemText(e);
            }
        }
    }
}
