using System.Drawing;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed class OverlayThemePalette
    {
        public static readonly OverlayThemePalette Dark = new OverlayThemePalette(
            isHighContrast: false,
            formBackground: Color.FromArgb(11, 15, 23),
            panelTop: Color.FromArgb(22, 29, 42),
            panelBottom: Color.FromArgb(13, 18, 27),
            panelBorder: Color.FromArgb(44, 56, 78),
            divider: Color.FromArgb(35, 45, 63),
            headerTitle: Color.FromArgb(241, 245, 249),
            subtitle: Color.FromArgb(148, 163, 184),
            accent: Color.FromArgb(96, 165, 250),
            selectedAccent: Color.FromArgb(96, 165, 250),
            chipBackground: Color.FromArgb(27, 36, 52),
            chipHoverBackground: Color.FromArgb(36, 51, 75),
            chipBorder: Color.FromArgb(51, 67, 94),
            chipHoverBorder: Color.FromArgb(96, 165, 250),
            tabTrackBackground: Color.FromArgb(13, 19, 29),
            tabTrackBorder: Color.FromArgb(35, 45, 63),
            tabBackground: Color.FromArgb(26, 35, 50),
            tabSelectedBackground: Color.FromArgb(38, 66, 102),
            tabForeground: Color.FromArgb(164, 178, 198),
            tabSelectedForeground: Color.FromArgb(255, 255, 255),
            searchBackground: Color.FromArgb(19, 26, 38),
            searchForeground: Color.FromArgb(248, 250, 252),
            searchBorder: Color.FromArgb(51, 67, 94),
            searchFocusedBorder: Color.FromArgb(96, 165, 250),
            rowSelectedLeft: Color.FromArgb(30, 44, 68),
            rowSelectedRight: Color.FromArgb(25, 36, 56),
            rowSelectedBorder: Color.FromArgb(59, 91, 140),
            rowTitle: Color.FromArgb(226, 232, 240),
            rowSelectedTitle: Color.FromArgb(255, 255, 255),
            rowDetail: Color.FromArgb(139, 155, 180),
            rowSelectedDetail: Color.FromArgb(184, 200, 224),
            numberBackground: Color.FromArgb(29, 39, 56),
            numberForeground: Color.FromArgb(147, 197, 253),
            badgeBackground: Color.FromArgb(30, 41, 59),
            badgeForeground: Color.FromArgb(203, 213, 225),
            scrollTrack: Color.FromArgb(26, 34, 50),
            scrollThumb: Color.FromArgb(71, 91, 122),
            footerText: Color.FromArgb(148, 163, 184),
            gamepadLetter: Color.FromArgb(11, 15, 23));

        public static readonly OverlayThemePalette Light = new OverlayThemePalette(
            isHighContrast: false,
            formBackground: Color.FromArgb(244, 246, 250),
            panelTop: Color.FromArgb(255, 255, 255),
            panelBottom: Color.FromArgb(241, 245, 249),
            panelBorder: Color.FromArgb(203, 213, 225),
            divider: Color.FromArgb(226, 232, 240),
            headerTitle: Color.FromArgb(15, 23, 42),
            subtitle: Color.FromArgb(71, 85, 105),
            accent: Color.FromArgb(37, 99, 235),
            selectedAccent: Color.FromArgb(37, 99, 235),
            chipBackground: Color.FromArgb(239, 246, 255),
            chipHoverBackground: Color.FromArgb(219, 234, 254),
            chipBorder: Color.FromArgb(191, 219, 254),
            chipHoverBorder: Color.FromArgb(37, 99, 235),
            tabTrackBackground: Color.FromArgb(232, 238, 245),
            tabTrackBorder: Color.FromArgb(203, 213, 225),
            tabBackground: Color.FromArgb(232, 238, 245),
            tabSelectedBackground: Color.FromArgb(219, 234, 254),
            tabForeground: Color.FromArgb(71, 85, 105),
            tabSelectedForeground: Color.FromArgb(30, 58, 138),
            searchBackground: Color.FromArgb(255, 255, 255),
            searchForeground: Color.FromArgb(15, 23, 42),
            searchBorder: Color.FromArgb(203, 213, 225),
            searchFocusedBorder: Color.FromArgb(37, 99, 235),
            rowSelectedLeft: Color.FromArgb(219, 234, 254),
            rowSelectedRight: Color.FromArgb(239, 246, 255),
            rowSelectedBorder: Color.FromArgb(96, 165, 250),
            rowTitle: Color.FromArgb(15, 23, 42),
            rowSelectedTitle: Color.FromArgb(15, 23, 42),
            rowDetail: Color.FromArgb(71, 85, 105),
            rowSelectedDetail: Color.FromArgb(30, 58, 138),
            numberBackground: Color.FromArgb(226, 232, 240),
            numberForeground: Color.FromArgb(30, 64, 175),
            badgeBackground: Color.FromArgb(226, 232, 240),
            badgeForeground: Color.FromArgb(51, 65, 85),
            scrollTrack: Color.FromArgb(226, 232, 240),
            scrollThumb: Color.FromArgb(148, 163, 184),
            footerText: Color.FromArgb(71, 85, 105),
            gamepadLetter: Color.FromArgb(255, 255, 255));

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
            Color tabTrackBackground,
            Color tabTrackBorder,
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
            TabTrackBackground = tabTrackBackground;
            TabTrackBorder = tabTrackBorder;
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
        public Color TabTrackBackground { get; }
        public Color TabTrackBorder { get; }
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
            if (SystemInformation.HighContrast)
            {
                return ForHighContrast(true);
            }

            return DarkHudTheme.IsDark ? Dark : Light;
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
                tabTrackBackground: SystemColors.Window,
                tabTrackBorder: SystemColors.WindowFrame,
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
