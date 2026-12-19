using System.Drawing;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed class OverlayThemePalette
    {
        public static readonly OverlayThemePalette Dark = new OverlayThemePalette(
            isHighContrast: false,
            formBackground: Color.FromArgb(15, 18, 25),
            panelTop: Color.FromArgb(28, 33, 44),
            panelBottom: Color.FromArgb(13, 16, 23),
            panelBorder: Color.FromArgb(78, 91, 112),
            divider: Color.FromArgb(48, 57, 72),
            headerTitle: Color.FromArgb(244, 247, 252),
            subtitle: Color.FromArgb(151, 162, 181),
            accent: Color.FromArgb(103, 213, 255),
            selectedAccent: Color.FromArgb(89, 211, 255),
            chipBackground: Color.FromArgb(47, 59, 78),
            chipHoverBackground: Color.FromArgb(57, 83, 105),
            chipBorder: Color.FromArgb(83, 103, 133),
            chipHoverBorder: Color.FromArgb(103, 213, 255),
            tabBackground: Color.FromArgb(32, 39, 52),
            tabSelectedBackground: Color.FromArgb(42, 68, 89),
            tabForeground: Color.FromArgb(180, 191, 210),
            tabSelectedForeground: Color.FromArgb(240, 249, 255),
            searchBackground: Color.FromArgb(32, 39, 52),
            searchForeground: Color.FromArgb(240, 249, 255),
            searchBorder: Color.FromArgb(83, 103, 133),
            searchFocusedBorder: Color.FromArgb(103, 213, 255),
            rowSelectedLeft: Color.FromArgb(60, 78, 103),
            rowSelectedRight: Color.FromArgb(39, 50, 69),
            rowSelectedBorder: Color.FromArgb(92, 127, 166),
            rowTitle: Color.FromArgb(218, 224, 234),
            rowSelectedTitle: Color.FromArgb(250, 252, 255),
            rowDetail: Color.FromArgb(142, 153, 172),
            rowSelectedDetail: Color.FromArgb(184, 198, 220),
            numberBackground: Color.FromArgb(47, 59, 78),
            numberForeground: Color.FromArgb(184, 231, 255),
            badgeBackground: Color.FromArgb(45, 52, 67),
            badgeForeground: Color.FromArgb(160, 171, 190),
            scrollTrack: Color.FromArgb(38, 45, 57),
            scrollThumb: Color.FromArgb(88, 108, 136),
            footerText: Color.FromArgb(163, 175, 194),
            gamepadLetter: Color.FromArgb(13, 16, 23));

        private OverlayThemePalette(
            bool isHighContrast,
            Color formBackground,
            Color panelTop,
            Color panelBottom,
            Color panelBorder,
            Color divider,
            Color headerTitle,
            Color subtitle,
            Color accent,
            Color selectedAccent,
            Color chipBackground,
            Color chipHoverBackground,
            Color chipBorder,
            Color chipHoverBorder,
            Color tabBackground,
            Color tabSelectedBackground,
            Color tabForeground,
            Color tabSelectedForeground,
            Color searchBackground,
            Color searchForeground,
            Color searchBorder,
            Color searchFocusedBorder,
            Color rowSelectedLeft,
            Color rowSelectedRight,
            Color rowSelectedBorder,
            Color rowTitle,
            Color rowSelectedTitle,
            Color rowDetail,
            Color rowSelectedDetail,
            Color numberBackground,
            Color numberForeground,
            Color badgeBackground,
            Color badgeForeground,
            Color scrollTrack,
            Color scrollThumb,
            Color footerText,
            Color gamepadLetter)
        {
            IsHighContrast = isHighContrast;
            FormBackground = formBackground;
            PanelTop = panelTop;
            PanelBottom = panelBottom;
            PanelBorder = panelBorder;
            Divider = divider;
            HeaderTitle = headerTitle;
            Subtitle = subtitle;
            Accent = accent;
            SelectedAccent = selectedAccent;
            ChipBackground = chipBackground;
            ChipHoverBackground = chipHoverBackground;
            ChipBorder = chipBorder;
            ChipHoverBorder = chipHoverBorder;
            TabBackground = tabBackground;
            TabSelectedBackground = tabSelectedBackground;
            TabForeground = tabForeground;
            TabSelectedForeground = tabSelectedForeground;
            SearchBackground = searchBackground;
            SearchForeground = searchForeground;
            SearchBorder = searchBorder;
            SearchFocusedBorder = searchFocusedBorder;
            RowSelectedLeft = rowSelectedLeft;
            RowSelectedRight = rowSelectedRight;
            RowSelectedBorder = rowSelectedBorder;
            RowTitle = rowTitle;
            RowSelectedTitle = rowSelectedTitle;
            RowDetail = rowDetail;
            RowSelectedDetail = rowSelectedDetail;
            NumberBackground = numberBackground;
            NumberForeground = numberForeground;
            BadgeBackground = badgeBackground;
            BadgeForeground = badgeForeground;
            ScrollTrack = scrollTrack;
            ScrollThumb = scrollThumb;
            FooterText = footerText;
            GamepadLetter = gamepadLetter;
        }

        public bool IsHighContrast { get; }
        public Color FormBackground { get; }
        public Color PanelTop { get; }
        public Color PanelBottom { get; }
        public Color PanelBorder { get; }
        public Color Divider { get; }
        public Color HeaderTitle { get; }
        public Color Subtitle { get; }
        public Color Accent { get; }
        public Color SelectedAccent { get; }
        public Color ChipBackground { get; }
        public Color ChipHoverBackground { get; }
        public Color ChipBorder { get; }
        public Color ChipHoverBorder { get; }
        public Color TabBackground { get; }
        public Color TabSelectedBackground { get; }
        public Color TabForeground { get; }
        public Color TabSelectedForeground { get; }
        public Color SearchBackground { get; }
        public Color SearchForeground { get; }
        public Color SearchBorder { get; }
        public Color SearchFocusedBorder { get; }
        public Color RowSelectedLeft { get; }
        public Color RowSelectedRight { get; }
        public Color RowSelectedBorder { get; }
        public Color RowTitle { get; }
        public Color RowSelectedTitle { get; }
        public Color RowDetail { get; }
        public Color RowSelectedDetail { get; }
        public Color NumberBackground { get; }
        public Color NumberForeground { get; }
        public Color BadgeBackground { get; }
        public Color BadgeForeground { get; }
        public Color ScrollTrack { get; }
        public Color ScrollThumb { get; }
        public Color FooterText { get; }
        public Color GamepadLetter { get; }

        public static OverlayThemePalette Current()
        {
            return ForHighContrast(SystemInformation.HighContrast);
        }

        internal static OverlayThemePalette ForHighContrast(bool highContrast)
        {
            if (!highContrast)
            {
                return Dark;
            }

            return new OverlayThemePalette(
                isHighContrast: true,
                formBackground: SystemColors.Window,
                panelTop: SystemColors.Window,
                panelBottom: SystemColors.Window,
                panelBorder: SystemColors.WindowFrame,
                divider: SystemColors.WindowFrame,
                headerTitle: SystemColors.WindowText,
                subtitle: SystemColors.GrayText,
                accent: SystemColors.Highlight,
                selectedAccent: SystemColors.HighlightText,
                chipBackground: SystemColors.Control,
                chipHoverBackground: SystemColors.Highlight,
                chipBorder: SystemColors.WindowFrame,
                chipHoverBorder: SystemColors.HighlightText,
                tabBackground: SystemColors.Window,
                tabSelectedBackground: SystemColors.Highlight,
                tabForeground: SystemColors.WindowText,
                tabSelectedForeground: SystemColors.HighlightText,
                searchBackground: SystemColors.Window,
                searchForeground: SystemColors.WindowText,
                searchBorder: SystemColors.WindowFrame,
                searchFocusedBorder: SystemColors.Highlight,
                rowSelectedLeft: SystemColors.Highlight,
                rowSelectedRight: SystemColors.Highlight,
                rowSelectedBorder: SystemColors.HighlightText,
                rowTitle: SystemColors.WindowText,
                rowSelectedTitle: SystemColors.HighlightText,
                rowDetail: SystemColors.WindowText,
                rowSelectedDetail: SystemColors.HighlightText,
                numberBackground: SystemColors.Control,
                numberForeground: SystemColors.ControlText,
                badgeBackground: SystemColors.Control,
                badgeForeground: SystemColors.ControlText,
                scrollTrack: SystemColors.Control,
                scrollThumb: SystemColors.Highlight,
                footerText: SystemColors.WindowText,
                gamepadLetter: SystemColors.Window);
        }
    }
}
