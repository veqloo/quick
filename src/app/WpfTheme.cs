using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Microsoft.Win32;
using ShapePath = System.Windows.Shapes.Path;

namespace VeqloQuick
{
    // Veqlo Quick design system (1.3, Apple sheet): an iOS/macOS
    // grouped sheet translated to WPF — system-grey grouped
    // background, white inset groups with hairlines, native
    // segmented control and switch, pill buttons, one sober accent
    // (system blue) and no decorative colour or gradients, per
    // Noel. Behaviour follows the apple-design skill (Emil
    // Kowalski, MIT): springs, press feedback, interruptibility.
    // See docs/design-system.md.
    public static class WpfTheme
    {
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;
        public const int DWMWA_BORDER_COLOR = 34;
        public const int DWMWA_CAPTION_COLOR = 35;

        public static bool IsDarkMode = false;
        public static bool IsHighContrast = false;

        // Shape tokens. Concentric: window > group (12) > control (10).
        public const double RadiusCard = 14;
        public const double RadiusControl = 10;
        public const double RadiusSmall = 8;
        public const double RadiusFloatingBar = 18;

        // Spacing tokens (4pt scale).
        public const double SpaceWindow = 20;
        public const double SpaceGroupGap = 24;
        public const double SpaceRowInset = 16;
        public const double RowMinHeight = 50;

        // Type tokens (Segoe UI Variable, the native Windows face).
        public const double FontSizeTitle = 28;
        public const double FontSizeSubtitle = 15;
        public const double FontSizeBody = 15;
        public const double FontSizeCaption = 13;
        public const double FontSizeSmall = 12;
        public const double FontSizeSection = 13;

        public static SolidColorBrush BrushBackground;
        public static SolidColorBrush BrushSurface;
        public static SolidColorBrush BrushSurfaceHover;
        public static SolidColorBrush BrushSurfaceSelected;
        public static SolidColorBrush BrushControlFill;
        public static SolidColorBrush BrushBorder;
        public static SolidColorBrush BrushBorderHover;
        public static SolidColorBrush BrushBorderSelected;
        public static SolidColorBrush BrushTextPrimary;
        public static SolidColorBrush BrushTextSecondary;
        public static SolidColorBrush BrushTextMuted;
        public static SolidColorBrush BrushAccent;
        public static SolidColorBrush BrushAccentHover;
        public static SolidColorBrush BrushAccentPressed;
        public static SolidColorBrush BrushAccentMuted;
        public static SolidColorBrush BrushSuccess;
        public static SolidColorBrush BrushSuccessMuted;
        public static SolidColorBrush BrushWarning;
        public static SolidColorBrush BrushWarningMuted;
        public static SolidColorBrush BrushError;
        public static SolidColorBrush BrushErrorHover;
        public static SolidColorBrush BrushErrorMuted;
        // 1.3 grouped-list tokens.
        public static SolidColorBrush BrushSeparator;
        public static SolidColorBrush BrushSegmentTrack;
        public static SolidColorBrush BrushSegmentSelected;
        public static SolidColorBrush BrushFieldFill;
        public static SolidColorBrush BrushFloating;
        public static SolidColorBrush BrushAccentFill;
        public static SolidColorBrush BrushSwitchOn;
        public static SolidColorBrush BrushGlassEdge;
        public static SolidColorBrush BrushGlassSpecular;
        public static SolidColorBrush BrushOnAccent;

        public static FontFamily FontDisplay;
        public static FontFamily FontText;
        public static FontFamily FontSmall;
        public static FontFamily FontMono;

        public static Style PrimaryButtonStyle;
        public static Style SecondaryButtonStyle;
        public static Style GhostButtonStyle;
        public static Style DangerButtonStyle;
        public static Style ModernCheckBoxStyle;
        public static Style ModernTextBoxStyle;
        public static Style SelectableCardStyle;
        public static Style SegmentStyle;
        public static Style SwitchStyle;
        public static Style ListRowButtonStyle;
        public static Style IconToggleStyle;

        static WpfTheme()
        {
            BrushBackground = new SolidColorBrush();
            BrushSurface = new SolidColorBrush();
            BrushSurfaceHover = new SolidColorBrush();
            BrushSurfaceSelected = new SolidColorBrush();
            BrushControlFill = new SolidColorBrush();
            BrushBorder = new SolidColorBrush();
            BrushBorderHover = new SolidColorBrush();
            BrushBorderSelected = new SolidColorBrush();
            BrushTextPrimary = new SolidColorBrush();
            BrushTextSecondary = new SolidColorBrush();
            BrushTextMuted = new SolidColorBrush();
            BrushAccent = new SolidColorBrush();
            BrushAccentHover = new SolidColorBrush();
            BrushAccentPressed = new SolidColorBrush();
            BrushAccentMuted = new SolidColorBrush();
            BrushSuccess = new SolidColorBrush();
            BrushSuccessMuted = new SolidColorBrush();
            BrushWarning = new SolidColorBrush();
            BrushWarningMuted = new SolidColorBrush();
            BrushError = new SolidColorBrush();
            BrushErrorHover = new SolidColorBrush();
            BrushErrorMuted = new SolidColorBrush();
            BrushSeparator = new SolidColorBrush();
            BrushSegmentTrack = new SolidColorBrush();
            BrushSegmentSelected = new SolidColorBrush();
            BrushFieldFill = new SolidColorBrush();
            BrushFloating = new SolidColorBrush();
            BrushAccentFill = new SolidColorBrush();
            BrushSwitchOn = new SolidColorBrush();
            BrushGlassEdge = new SolidColorBrush();
            BrushGlassSpecular = new SolidColorBrush();
            BrushOnAccent = new SolidColorBrush(Colors.White);

            FontDisplay = new FontFamily("Segoe UI Variable Display, Segoe UI");
            FontText = new FontFamily("Segoe UI Variable Text, Segoe UI");
            FontSmall = new FontFamily("Segoe UI Variable Small, Segoe UI");
            FontMono = new FontFamily("Cascadia Code, Consolas");

            RefreshTheme();

            PrimaryButtonStyle = BuildButtonStyle(true, false, false);
            SecondaryButtonStyle = BuildButtonStyle(false, false, false);
            GhostButtonStyle = BuildButtonStyle(false, true, false);
            DangerButtonStyle = BuildButtonStyle(false, false, true);
            ModernCheckBoxStyle = BuildCheckBoxStyle();
            ModernTextBoxStyle = BuildTextBoxStyle();
            SelectableCardStyle = BuildSelectableCardStyle();
            SegmentStyle = BuildSegmentStyle();
            SwitchStyle = BuildSwitchStyle();
            ListRowButtonStyle = BuildListRowButtonStyle();
            IconToggleStyle = BuildIconToggleStyle();

            // Follow Windows light/dark changes while a window is open.
            // Brushes are mutated in place, so existing UI updates live.
            try
            {
                SystemEvents.UserPreferenceChanged += delegate(object sender, UserPreferenceChangedEventArgs e)
                {
                    RefreshTheme();
                };
            }
            catch { }
        }

        public static void RefreshTheme()
        {
            IsDarkMode = ReadWindowsDarkMode();
            try { IsHighContrast = SystemParameters.HighContrast; }
            catch { IsHighContrast = false; }

            if (IsHighContrast)
            {
                RefreshHighContrastTheme();
                return;
            }

            // Apple system palette, neutral: grouped grey background,
            // white groups, black/white text, one sober accent
            // (system blue) for the primary action, switch and links.
            // No decorative colour, no gradients (Noel).
            if (IsDarkMode)
            {
                BrushBackground.Color = Rgb(0, 0, 0);            // system black
                BrushSurface.Color = Rgb(28, 28, 30);           // #1C1C1E
                BrushSurfaceHover.Color = Rgb(44, 44, 46);      // #2C2C2E
                BrushSurfaceSelected.Color = Rgb(58, 58, 60);   // #3A3A3C
                BrushControlFill.Color = Color.FromArgb(61, 118, 118, 128);
                BrushBorder.Color = Color.FromArgb(41, 84, 84, 88);
                BrushBorderHover.Color = Color.FromArgb(77, 84, 84, 88);
                BrushBorderSelected.Color = Rgb(10, 132, 255);
                BrushTextPrimary.Color = Rgb(255, 255, 255);
                BrushTextSecondary.Color = Color.FromArgb(153, 235, 235, 245);
                BrushTextMuted.Color = Color.FromArgb(115, 235, 235, 245);
                BrushAccent.Color = Rgb(10, 132, 255);          // system blue, dark
                BrushAccentHover.Color = Rgb(64, 156, 255);
                BrushAccentPressed.Color = Rgb(0, 113, 227);
                BrushAccentMuted.Color = Color.FromArgb(38, 10, 132, 255);
                BrushSuccess.Color = Rgb(48, 209, 88);
                BrushSuccessMuted.Color = Color.FromArgb(38, 48, 209, 88);
                BrushWarning.Color = Rgb(255, 159, 10);
                BrushWarningMuted.Color = Color.FromArgb(38, 255, 159, 10);
                BrushError.Color = Rgb(255, 69, 58);
                BrushErrorHover.Color = Rgb(255, 105, 97);
                BrushErrorMuted.Color = Color.FromArgb(38, 255, 69, 58);
                BrushSeparator.Color = Color.FromArgb(41, 84, 84, 88);
                BrushSegmentTrack.Color = Color.FromArgb(61, 118, 118, 128);
                BrushSegmentSelected.Color = Rgb(99, 99, 102);  // #636366
                BrushFieldFill.Color = Color.FromArgb(61, 118, 118, 128);
                BrushFloating.Color = Color.FromArgb(205, 36, 36, 38);
                BrushGlassEdge.Color = Color.FromArgb(46, 255, 255, 255);
                BrushGlassSpecular.Color = Color.FromArgb(64, 255, 255, 255);
                BrushAccentFill.Color = Rgb(10, 132, 255);
                BrushSwitchOn.Color = Rgb(10, 132, 255);
            }
            else
            {
                BrushBackground.Color = Rgb(242, 242, 247);     // #F2F2F7 grouped bg
                BrushSurface.Color = Rgb(255, 255, 255);
                BrushSurfaceHover.Color = Rgb(242, 242, 247);
                BrushSurfaceSelected.Color = Rgb(229, 229, 234);
                BrushControlFill.Color = Color.FromArgb(31, 118, 118, 128);
                BrushBorder.Color = Color.FromArgb(31, 60, 60, 67);
                BrushBorderHover.Color = Color.FromArgb(51, 60, 60, 67);
                BrushBorderSelected.Color = Rgb(0, 122, 255);
                BrushTextPrimary.Color = Rgb(0, 0, 0);
                BrushTextSecondary.Color = Color.FromArgb(153, 60, 60, 67);
                BrushTextMuted.Color = Color.FromArgb(115, 60, 60, 67);
                BrushAccent.Color = Rgb(0, 122, 255);           // system blue
                BrushAccentHover.Color = Rgb(0, 113, 235);
                BrushAccentPressed.Color = Rgb(0, 100, 210);
                BrushAccentMuted.Color = Color.FromArgb(26, 0, 122, 255);
                BrushSuccess.Color = Rgb(52, 199, 89);
                BrushSuccessMuted.Color = Color.FromArgb(26, 52, 199, 89);
                BrushWarning.Color = Rgb(255, 149, 0);
                BrushWarningMuted.Color = Color.FromArgb(26, 255, 149, 0);
                BrushError.Color = Rgb(255, 59, 48);
                BrushErrorHover.Color = Rgb(215, 50, 40);
                BrushErrorMuted.Color = Color.FromArgb(26, 255, 59, 48);
                BrushSeparator.Color = Color.FromArgb(31, 60, 60, 67);
                BrushSegmentTrack.Color = Color.FromArgb(31, 118, 118, 128);
                BrushSegmentSelected.Color = Rgb(255, 255, 255);
                BrushFieldFill.Color = Color.FromArgb(31, 118, 118, 128);
                BrushFloating.Color = Color.FromArgb(198, 250, 250, 252);
                BrushGlassEdge.Color = Color.FromArgb(140, 255, 255, 255);
                BrushGlassSpecular.Color = Color.FromArgb(235, 255, 255, 255);
                BrushAccentFill.Color = Rgb(0, 122, 255);
                BrushSwitchOn.Color = Rgb(0, 122, 255);
            }

            BrushOnAccent.Color = Colors.White;

            // Windows "Transparency effects" off means the person
            // asked for solid surfaces: the glass bar goes opaque
            // and its specular edge disappears.
            if (!ReadWindowsTransparency())
            {
                Color floating = BrushFloating.Color;
                BrushFloating.Color = Color.FromRgb(floating.R, floating.G, floating.B);
                BrushGlassEdge.Color = Colors.Transparent;
                BrushGlassSpecular.Color = Colors.Transparent;
            }
        }

        // High contrast is the person's own palette, chosen in
        // Windows. Respect it completely: system colours only, no
        // translucency, no glass, visible borders everywhere.
        private static void RefreshHighContrastTheme()
        {
            Color window = SystemColors.WindowColor;
            Color windowText = SystemColors.WindowTextColor;
            Color highlight = SystemColors.HighlightColor;
            Color highlightText = SystemColors.HighlightTextColor;
            Color grayText = SystemColors.GrayTextColor;
            Color buttonFace = SystemColors.ControlColor;
            Color buttonText = SystemColors.ControlTextColor;

            BrushBackground.Color = window;
            BrushSurface.Color = window;
            BrushSurfaceHover.Color = buttonFace;
            // Not Highlight: label text sits on these surfaces, and
            // WindowText on Highlight is unreadable in some themes.
            BrushSurfaceSelected.Color = buttonFace;
            BrushControlFill.Color = buttonFace;
            BrushBorder.Color = windowText;
            BrushBorderHover.Color = windowText;
            BrushBorderSelected.Color = highlight;
            BrushTextPrimary.Color = windowText;
            BrushTextSecondary.Color = windowText;
            BrushTextMuted.Color = grayText;
            BrushAccent.Color = highlight;
            BrushAccentHover.Color = highlight;
            BrushAccentPressed.Color = highlight;
            BrushAccentMuted.Color = buttonFace;
            BrushSuccess.Color = windowText;
            BrushSuccessMuted.Color = buttonFace;
            BrushWarning.Color = windowText;
            BrushWarningMuted.Color = buttonFace;
            BrushError.Color = windowText;
            BrushErrorHover.Color = windowText;
            BrushErrorMuted.Color = buttonFace;
            BrushSeparator.Color = windowText;
            BrushSegmentTrack.Color = buttonFace;
            BrushSegmentSelected.Color = window;
            BrushFieldFill.Color = window;
            BrushFloating.Color = window;
            BrushGlassEdge.Color = Colors.Transparent;
            BrushGlassSpecular.Color = Colors.Transparent;
            BrushAccentFill.Color = highlight;
            BrushSwitchOn.Color = highlight;
            // Text on the accent fill: Windows pairs Highlight with
            // HighlightText in every high-contrast theme.
            BrushOnAccent.Color = highlightText;
        }

        private static bool ReadWindowsTransparency()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("EnableTransparency");
                        if (val is int) return ((int)val != 0);
                    }
                }
            }
            catch { }
            return true;
        }

        private static Color Rgb(byte r, byte g, byte b)
        {
            return Color.FromRgb(r, g, b);
        }

        private static bool ReadWindowsDarkMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int) return ((int)val == 0);
                    }
                }
            }
            catch { }
            return false;
        }

        // Soft shadow used on cards and the selected segment (light mode only
        // really shows it; in dark mode it is nearly invisible, as it should be).
        public static DropShadowEffect CardShadow()
        {
            // Grouped surfaces sit flat on the grouped background (HIG:
            // content layer is quiet). Kept for the selected segment only.
            return new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 8,
                Opacity = IsDarkMode ? 0.35 : 0.10,
                ShadowDepth = 2,
                Direction = 270
            };
        }

        // The floating action bar is the one element allowed to float
        // above the content (the Tahoe control layer, translated to WPF).
        public static DropShadowEffect FloatingShadow()
        {
            return new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 28,
                Opacity = IsDarkMode ? 0.45 : 0.14,
                ShadowDepth = 6,
                Direction = 270
            };
        }

        // Focus is a 1.5px accent border (see templates). No blur
        // effect: cheaper, and the shared accent brush follows the
        // Windows theme live instead of a captured colour.

        private static Style BuildButtonStyle(bool primary, bool ghost, bool danger)
        {
            Style style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Button.HeightProperty, 44.0));
            style.Setters.Add(new Setter(Button.MinWidthProperty, primary ? 128.0 : 96.0));
            style.Setters.Add(new Setter(Button.FontSizeProperty, FontSizeBody));
            style.Setters.Add(new Setter(Button.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(Button.FontWeightProperty,
                primary || danger ? FontWeights.SemiBold : FontWeights.Medium));
            style.Setters.Add(new Setter(Button.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(Button.FocusVisualStyleProperty, null));
            style.Setters.Add(new Setter(Button.PaddingProperty, new Thickness(22, 0, 22, 0)));

            Brush normal = primary ? (Brush)BrushAccentFill : danger ? (Brush)BrushError
                : ghost ? (Brush)Brushes.Transparent : (Brush)BrushControlFill;
            Brush hover = primary ? (Brush)BrushAccentHover : danger ? (Brush)BrushErrorHover
                : (Brush)BrushSurfaceHover;
            Brush pressed = primary ? (Brush)BrushAccentPressed : danger ? (Brush)BrushErrorHover
                : (Brush)BrushSurfaceSelected;
            Brush text = primary || danger ? (Brush)BrushOnAccent
                : ghost ? (Brush)BrushAccent : (Brush)BrushTextPrimary;

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "btnBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(22)); // pill, like iOS
            border.SetValue(Border.BackgroundProperty, normal);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            // Padding comes from the button itself, so small icon
            // buttons (Inspect pager) are not squeezed by 22px insets.
            border.SetBinding(Border.PaddingProperty,
                new System.Windows.Data.Binding("Padding")
                {
                    RelativeSource = new System.Windows.Data.RelativeSource(
                        System.Windows.Data.RelativeSourceMode.TemplatedParent)
                });

            FrameworkElementFactory contentGrid = new FrameworkElementFactory(typeof(Grid));
            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, text);
            contentGrid.AppendChild(content);
            if (primary)
            {
                // Liquid-glass specular: a static 1px highlight along
                // the top edge. Painted once, never animated.
                FrameworkElementFactory spec = new FrameworkElementFactory(typeof(Border));
                spec.SetValue(Border.HeightProperty, 1.0);
                spec.SetValue(Border.MarginProperty, new Thickness(14, -9, 14, 0));
                spec.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Top);
                spec.SetValue(Border.BackgroundProperty,
                    new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)));
                spec.SetValue(Border.IsHitTestVisibleProperty, false);
                contentGrid.AppendChild(spec);
            }
            border.AppendChild(contentGrid);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hover, "btnBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger pressTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, pressed, "btnBorder"));
            template.Triggers.Add(pressTrigger);

            Trigger focusTrigger = new Trigger { Property = Button.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "btnBorder"));
            template.Triggers.Add(focusTrigger);

            Trigger disabledTrigger = new Trigger { Property = Button.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.4, "btnBorder"));
            template.Triggers.Add(disabledTrigger);

            style.Setters.Add(new Setter(Button.TemplateProperty, template));
            return style;
        }

        private static Style BuildCheckBoxStyle()
        {
            Style style = new Style(typeof(CheckBox));
            style.Setters.Add(new Setter(CheckBox.FontSizeProperty, FontSizeBody));
            style.Setters.Add(new Setter(CheckBox.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(CheckBox.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(CheckBox.FocusVisualStyleProperty, null));

            ControlTemplate template = new ControlTemplate(typeof(CheckBox));
            FrameworkElementFactory grid = new FrameworkElementFactory(typeof(Grid));

            FrameworkElementFactory boxBorder = new FrameworkElementFactory(typeof(Border), "boxBorder");
            boxBorder.SetValue(Border.WidthProperty, 22.0);
            boxBorder.SetValue(Border.HeightProperty, 22.0);
            boxBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            boxBorder.SetValue(Border.BorderBrushProperty, BrushBorderHover);
            boxBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1.2));
            boxBorder.SetValue(Border.BackgroundProperty, BrushSurface);
            boxBorder.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            boxBorder.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Center);

            FrameworkElementFactory checkMark = new FrameworkElementFactory(typeof(ShapePath), "checkMark");
            checkMark.SetValue(ShapePath.DataProperty, Geometry.Parse(LucideIcons.Check));
            checkMark.SetValue(ShapePath.StrokeProperty, Brushes.White);
            checkMark.SetValue(ShapePath.StrokeThicknessProperty, 2.4);
            checkMark.SetValue(ShapePath.WidthProperty, 11.0);
            checkMark.SetValue(ShapePath.HeightProperty, 11.0);
            checkMark.SetValue(ShapePath.StretchProperty, Stretch.Uniform);
            checkMark.SetValue(ShapePath.VisibilityProperty, Visibility.Collapsed);
            checkMark.SetValue(ShapePath.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            checkMark.SetValue(ShapePath.VerticalAlignmentProperty, VerticalAlignment.Center);
            boxBorder.AppendChild(checkMark);
            grid.AppendChild(boxBorder);

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.MarginProperty, new Thickness(32, 0, 0, 0));
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushTextPrimary);
            grid.AppendChild(content);
            template.VisualTree = grid;

            Trigger checkedTrigger = new Trigger { Property = CheckBox.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushAccentFill, "boxBorder"));
            checkedTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "boxBorder"));
            checkedTrigger.Setters.Add(new Setter(ShapePath.VisibilityProperty, Visibility.Visible, "checkMark"));
            template.Triggers.Add(checkedTrigger);

            Trigger hoverTrigger = new Trigger { Property = CheckBox.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "boxBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger focusTrigger = new Trigger { Property = CheckBox.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "boxBorder"));
            template.Triggers.Add(focusTrigger);

            Trigger disabledTrigger = new Trigger { Property = CheckBox.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Grid.OpacityProperty, 0.4));
            template.Triggers.Add(disabledTrigger);

            style.Setters.Add(new Setter(CheckBox.TemplateProperty, template));
            return style;
        }

        private static Style BuildTextBoxStyle()
        {
            Style style = new Style(typeof(TextBox));
            style.Setters.Add(new Setter(TextBox.FontSizeProperty, FontSizeBody));
            style.Setters.Add(new Setter(TextBox.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(TextBox.ForegroundProperty, BrushTextPrimary));
            style.Setters.Add(new Setter(TextBox.CaretBrushProperty, BrushAccent));
            style.Setters.Add(new Setter(TextBox.PaddingProperty, new Thickness(12, 0, 12, 0)));
            style.Setters.Add(new Setter(TextBox.HeightProperty, 40.0));
            style.Setters.Add(new Setter(TextBox.VerticalContentAlignmentProperty, VerticalAlignment.Center));
            style.Setters.Add(new Setter(TextBox.FocusVisualStyleProperty, null));

            ControlTemplate template = new ControlTemplate(typeof(TextBox));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "txtBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(RadiusControl));
            border.SetValue(Border.BackgroundProperty, BrushFieldFill);
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));

            FrameworkElementFactory scroll = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost");
            scroll.SetValue(ScrollViewer.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(scroll);
            template.VisualTree = border;

            Trigger focusTrigger = new Trigger { Property = TextBox.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "txtBorder"));
            focusTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurface, "txtBorder"));
            template.Triggers.Add(focusTrigger);

            Trigger disabledTrigger = new Trigger { Property = TextBox.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.45, "txtBorder"));
            template.Triggers.Add(disabledTrigger);

            style.Setters.Add(new Setter(TextBox.TemplateProperty, template));
            return style;
        }

        // Radio-style selectable card: real ToggleButton, so keyboard, focus
        // and screen readers work without any mouse-only hacks.
        private static Style BuildSelectableCardStyle()
        {
            Style style = new Style(typeof(ToggleButton));
            style.Setters.Add(new Setter(ToggleButton.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(ToggleButton.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(ToggleButton.FocusVisualStyleProperty, null));
            style.Setters.Add(new Setter(ToggleButton.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));

            ControlTemplate template = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "cardBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(RadiusCard));
            border.SetValue(Border.BackgroundProperty, BrushSurface);
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
            border.SetValue(Border.PaddingProperty, new Thickness(16, 13, 16, 13));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = ToggleButton.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceHover, "cardBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceSelected, "cardBorder"));
            checkedTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushBorderSelected, "cardBorder"));
            checkedTrigger.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1.5), "cardBorder"));
            template.Triggers.Add(checkedTrigger);

            Trigger focusTrigger = new Trigger { Property = ToggleButton.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "cardBorder"));
            template.Triggers.Add(focusTrigger);

            Trigger disabledTrigger = new Trigger { Property = ToggleButton.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.45, "cardBorder"));
            template.Triggers.Add(disabledTrigger);

            style.Setters.Add(new Setter(ToggleButton.TemplateProperty, template));
            return style;
        }

        private static Style BuildSegmentStyle()
        {
            Style style = new Style(typeof(ToggleButton));
            style.Setters.Add(new Setter(ToggleButton.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(ToggleButton.FontSizeProperty, 14.0));
            style.Setters.Add(new Setter(ToggleButton.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(ToggleButton.FocusVisualStyleProperty, null));
            style.Setters.Add(new Setter(ToggleButton.HeightProperty, 34.0));

            ControlTemplate template = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "segBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            border.SetValue(Border.PaddingProperty, new Thickness(10, 0, 10, 0));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushTextSecondary);
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = ToggleButton.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(TextElement.ForegroundProperty, BrushTextPrimary, "segBorder"));
            template.Triggers.Add(hoverTrigger);

            // The selected pill is a separate indicator that springs
            // between segments (see CreateSegmentedControl); the segment
            // itself only changes its label weight/color.
            Trigger checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(TextElement.FontWeightProperty, FontWeights.SemiBold, "segBorder"));
            checkedTrigger.Setters.Add(new Setter(TextElement.ForegroundProperty, BrushTextPrimary, "segBorder"));
            template.Triggers.Add(checkedTrigger);

            Trigger focusTrigger = new Trigger { Property = ToggleButton.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "segBorder"));
            template.Triggers.Add(focusTrigger);

            style.Setters.Add(new Setter(ToggleButton.TemplateProperty, template));
            return style;
        }

        // iOS-style switch.
        private static Style BuildSwitchStyle()
        {
            Style style = new Style(typeof(ToggleButton));
            style.Setters.Add(new Setter(ToggleButton.WidthProperty, 51.0));
            style.Setters.Add(new Setter(ToggleButton.HeightProperty, 31.0));
            style.Setters.Add(new Setter(ToggleButton.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(ToggleButton.FocusVisualStyleProperty, null));

            ControlTemplate template = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory track = new FrameworkElementFactory(typeof(Border), "track");
            track.SetValue(Border.CornerRadiusProperty, new CornerRadius(16));
            track.SetValue(Border.BackgroundProperty, BrushSegmentTrack);
            track.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            track.SetValue(Border.BorderBrushProperty, Brushes.Transparent);

            FrameworkElementFactory knob = new FrameworkElementFactory(typeof(Border), "knob");
            knob.SetValue(Border.WidthProperty, 27.0);
            knob.SetValue(Border.HeightProperty, 27.0);
            knob.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
            knob.SetValue(Border.BackgroundProperty, Brushes.White);
            knob.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            knob.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Center);
            knob.SetValue(Border.MarginProperty, new Thickness(2, 0, 0, 0));
            knob.SetValue(Border.EffectProperty, new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 5,
                Opacity = 0.16,
                ShadowDepth = 1,
                Direction = 270
            });
            track.AppendChild(knob);
            template.VisualTree = track;

            Trigger checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSwitchOn, "track"));
            checkedTrigger.Setters.Add(new Setter(Border.HorizontalAlignmentProperty, HorizontalAlignment.Right, "knob"));
            checkedTrigger.Setters.Add(new Setter(Border.MarginProperty, new Thickness(0, 0, 2, 0), "knob"));
            template.Triggers.Add(checkedTrigger);

            Trigger focusTrigger = new Trigger { Property = ToggleButton.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "track"));
            template.Triggers.Add(focusTrigger);

            Trigger disabledTrigger = new Trigger { Property = ToggleButton.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.45, "track"));
            template.Triggers.Add(disabledTrigger);

            style.Setters.Add(new Setter(ToggleButton.TemplateProperty, template));
            return style;
        }

        // Full-width grouped-list action row (Settings style): label left,
        // chevron right, hairline handled by the caller. Real Button, so
        // keyboard/focus/screen readers keep working.
        private static Style BuildListRowButtonStyle()
        {
            Style style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Button.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(Button.FontSizeProperty, FontSizeBody));
            style.Setters.Add(new Setter(Button.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(Button.FocusVisualStyleProperty, null));
            style.Setters.Add(new Setter(Button.MinHeightProperty, RowMinHeight));
            style.Setters.Add(new Setter(Button.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "rowBorder");
            border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            border.SetValue(Border.PaddingProperty, new Thickness(SpaceRowInset, 10, SpaceRowInset, 10));

            FrameworkElementFactory grid = new FrameworkElementFactory(typeof(Grid));
            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushTextPrimary);
            grid.AppendChild(content);

            FrameworkElementFactory chevron = new FrameworkElementFactory(typeof(ShapePath), "chevron");
            chevron.SetValue(ShapePath.DataProperty, Geometry.Parse(LucideIcons.ChevronRight));
            chevron.SetValue(ShapePath.StrokeProperty, BrushTextMuted);
            chevron.SetValue(ShapePath.StrokeThicknessProperty, 2.0);
            chevron.SetValue(ShapePath.StrokeStartLineCapProperty, PenLineCap.Round);
            chevron.SetValue(ShapePath.StrokeEndLineCapProperty, PenLineCap.Round);
            chevron.SetValue(ShapePath.WidthProperty, 16.0);
            chevron.SetValue(ShapePath.HeightProperty, 16.0);
            chevron.SetValue(ShapePath.StretchProperty, Stretch.Uniform);
            chevron.SetValue(ShapePath.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            chevron.SetValue(ShapePath.VerticalAlignmentProperty, VerticalAlignment.Center);
            grid.AppendChild(chevron);

            border.AppendChild(grid);
            template.VisualTree = border;

            Trigger hover = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceHover, "rowBorder"));
            template.Triggers.Add(hover);

            Trigger pressed = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressed.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceSelected, "rowBorder"));
            template.Triggers.Add(pressed);

            Trigger focus = new Trigger { Property = Button.IsKeyboardFocusedProperty, Value = true };
            focus.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceSelected, "rowBorder"));
            template.Triggers.Add(focus);

            Trigger disabled = new Trigger { Property = Button.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(Border.OpacityProperty, 0.4, "rowBorder"));
            template.Triggers.Add(disabled);

            style.Setters.Add(new Setter(Button.TemplateProperty, template));
            return style;
        }

        // Circular icon toggle (aspect-ratio lock): quiet fill, accent when on.
        private static Style BuildIconToggleStyle()
        {
            Style style = new Style(typeof(ToggleButton));
            style.Setters.Add(new Setter(ToggleButton.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(ToggleButton.FocusVisualStyleProperty, null));
            style.Setters.Add(new Setter(ToggleButton.WidthProperty, 40.0));
            style.Setters.Add(new Setter(ToggleButton.HeightProperty, 40.0));

            ControlTemplate template = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "iconBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(20));
            border.SetValue(Border.BackgroundProperty, BrushSegmentTrack);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hover = new Trigger { Property = ToggleButton.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceHover, "iconBorder"));
            template.Triggers.Add(hover);

            Trigger checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushAccentMuted, "iconBorder"));
            template.Triggers.Add(checkedTrigger);

            Trigger focus = new Trigger { Property = ToggleButton.IsKeyboardFocusedProperty, Value = true };
            focus.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "iconBorder"));
            template.Triggers.Add(focus);

            Trigger disabled = new Trigger { Property = ToggleButton.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(Border.OpacityProperty, 0.4, "iconBorder"));
            template.Triggers.Add(disabled);

            style.Setters.Add(new Setter(ToggleButton.TemplateProperty, template));
            return style;
        }

        // --- Factories ---

        public static Button CreatePrimaryButton(string text)
        {
            Button btn = new Button { Content = text, Style = PrimaryButtonStyle };
            Motion.AttachPressFeedback(btn);
            return btn;
        }

        public static Button CreateSecondaryButton(string text)
        {
            Button btn = new Button { Content = text, Style = SecondaryButtonStyle };
            Motion.AttachPressFeedback(btn);
            return btn;
        }

        public static Button CreateGhostButton(string text)
        {
            Button btn = new Button { Content = text, Style = GhostButtonStyle };
            Motion.AttachPressFeedback(btn, 0.95);
            btn.MinWidth = 0;
            btn.Height = 44;
            return btn;
        }

        public static Button CreateDangerButton(string text)
        {
            Button btn = new Button { Content = text, Style = DangerButtonStyle };
            Motion.AttachPressFeedback(btn);
            return btn;
        }

        public static CheckBox CreateCheckBox(string text, bool isChecked)
        {
            CheckBox box = new CheckBox { Content = text, IsChecked = isChecked, Style = ModernCheckBoxStyle };
            Motion.AttachPressFeedback(box, 0.98);
            return box;
        }

        public static TextBox CreateTextBox(string text)
        {
            TextBox box = new TextBox { Text = text, Style = ModernTextBoxStyle };
            // Enter confirms the field, Esc leaves it. Neither may
            // fall through to the window default/cancel buttons and
            // start (or abort) the operation by accident.
            box.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    box.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                }
                else if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    Keyboard.ClearFocus();
                }
            };
            return box;
        }

        // A grouped inset list surface: flat, borderless, no shadow.
        // Rows inside carry their own inset padding and hairlines.
        public static Border CreateCard()
        {
            return CreateGroup();
        }

        public static Border CreateGroup()
        {
            // Inset grouped list surface (iOS Settings): white group
            // on the system-grey background, continuous corners,
            // hairlines between rows, no border, no shadow.
            return new Border
            {
                Background = BrushSurface,
                CornerRadius = new CornerRadius(RadiusCard),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                ClipToBounds = true
            };
        }

        // Wrap a row with the standard grouped-list inset.
        public static Border PadRow(UIElement row)
        {
            return PadRow(row, 11);
        }

        public static Border PadRow(UIElement row, double vertical)
        {
            return new Border
            {
                Padding = new Thickness(SpaceRowInset, vertical, SpaceRowInset, vertical),
                Child = row
            };
        }

        // Hairline separator, inset from the left like Settings lists.
        public static Border CreateHairline()
        {
            return new Border
            {
                Height = 1,
                Background = BrushSeparator,
                Margin = new Thickness(SpaceRowInset, 0, 0, 0)
            };
        }

        // Plain footer bar: flat surface, hairline border, small radius.
        // It stays put like a normal window footer; the springs in the
        // buttons are where the life is.
        public static Border CreateFloatingBar()
        {
            // Liquid glass, cheap: translucent fill, bright specular
            // top edge, layered static shadow drawn as plain rounded
            // rects (LiquidGlassBorder). No backdrop blur and no
            // DropShadowEffect, so pressing a button inside never
            // re-renders a blurred subtree. See docs/design-system.md.
            return new LiquidGlassBorder
            {
                CornerRadius = new CornerRadius(RadiusFloatingBar),
                Padding = new Thickness(10, 8, 10, 8)
            };
        }

        // Small monochrome V mark. No colour, no dot: just a letter in a
        // rounded square, black on light and white on dark.
        public static Border CreateAppMark(double size)
        {
            Grid grid = new Grid { Width = size, Height = size };
            grid.Children.Add(new Border
            {
                Background = BrushAccentFill,
                CornerRadius = new CornerRadius(size * 0.24)
            });
            grid.Children.Add(new TextBlock
            {
                Text = "V",
                FontSize = size * 0.56,
                FontWeight = FontWeights.SemiBold,
                FontFamily = FontDisplay,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, -size * 0.04, 0, 0)
            });
            return new Border { Child = grid, Width = size, Height = size };
        }

        // Grouped-list section header: small, uppercase, secondary,
        // aligned with the row text inside the group below it.
        public static TextBlock CreateSectionLabel(string text)
        {
            return new TextBlock
            {
                Text = text.ToUpperInvariant(),
                FontSize = FontSizeSection,
                FontWeight = FontWeights.Regular,
                Foreground = BrushTextSecondary,
                Margin = new Thickness(SpaceRowInset, 0, 0, 7)
            };
        }

        // Explanatory note under a group (section footer).
        public static TextBlock CreateSectionFooter(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = FontSizeCaption,
                Foreground = BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(SpaceRowInset, 8, SpaceRowInset, 0)
            };
        }

        public static TextBlock CreateCaption(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = FontSizeCaption,
                Foreground = BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap
            };
        }

        // Tabular figures for values that change (quality %, sizes,
        // counts) so digits do not jitter. better-typography.
        public static TextBlock Tabular(TextBlock text)
        {
            Typography.SetNumeralAlignment(text, FontNumeralAlignment.Tabular);
            return text;
        }

        private static bool IsDescendantOf(DependencyObject node, DependencyObject ancestor)
        {
            while (node != null)
            {
                if (node == ancestor) return true;
                node = VisualTreeHelper.GetParent(node);
            }
            return false;
        }

        // Label + switch row. Returns the row; the toggle is given back via out.
        public static Grid CreateSwitchRow(string label, string caption, bool isChecked,
            out ToggleButton toggle)
        {
            Grid grid = new Grid { MinHeight = RowMinHeight - 24 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textStack.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = FontSizeBody,
                Foreground = BrushTextPrimary,
                TextWrapping = TextWrapping.Wrap
            });
            if (!string.IsNullOrEmpty(caption))
            {
                textStack.Children.Add(new TextBlock
                {
                    Text = caption,
                    FontSize = FontSizeCaption,
                    Foreground = BrushTextSecondary,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 16, 0)
                });
            }
            Grid.SetColumn(textStack, 0);
            grid.Children.Add(textStack);

            toggle = new AppleSwitch
            {
                IsChecked = isChecked,
                VerticalAlignment = VerticalAlignment.Center
            };
            AutomationProperties.SetName(toggle, label);
            Grid.SetColumn(toggle, 1);
            grid.Children.Add(toggle);

            // The whole row toggles, not just the 51px switch.
            ToggleButton rowToggle = toggle;
            grid.Cursor = Cursors.Hand;
            grid.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (!rowToggle.IsEnabled) return;
                if (e.OriginalSource is DependencyObject &&
                    IsDescendantOf((DependencyObject)e.OriginalSource, rowToggle))
                    return;
                rowToggle.IsChecked = rowToggle.IsChecked != true;
                rowToggle.RaiseEvent(new RoutedEventArgs(
                    System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            };

            return grid;
        }

        // Segmented control: pill track, mutually exclusive segments,
        // and a selected indicator that springs between them from its
        // current position (interruptible, velocity-carrying). Press
        // feedback fires on pointer-down, selection commits on click.
        public static Border CreateSegmentedControl(string[] options, int selectedIndex,
            Action<int> onSelected)
        {
            Border track = new Border
            {
                Background = BrushSegmentTrack,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(2),
                ClipToBounds = true
            };

            Grid grid = new Grid();
            for (int i = 0; i < options.Length; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            // Sliding indicator behind the labels.
            Border indicator = new Border
            {
                Background = BrushSegmentSelected,
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(0.5),
                BorderBrush = BrushBorder,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Stretch,
                IsHitTestVisible = false
            };
            TranslateTransform indicatorShift = new TranslateTransform(0, 0);
            indicator.RenderTransform = indicatorShift;
            Grid.SetColumnSpan(indicator, options.Length);
            grid.Children.Add(indicator);

            ToggleButton[] segments = new ToggleButton[options.Length];
            int[] current = new int[] { selectedIndex };
            SpringValue indicatorSpring = new SpringValue(0, delegate(double x)
            {
                indicatorShift.X = x;
            });

            Action<bool> placeIndicator = delegate(bool animate)
            {
                double segW = grid.ActualWidth / Math.Max(1, options.Length);
                if (segW <= 0) return;
                indicator.Width = segW;
                if (current[0] < 0 || current[0] >= options.Length)
                {
                    // No selection (custom value): hide the pill
                    // instead of parking it outside the track.
                    indicator.Visibility = Visibility.Collapsed;
                    indicatorSpring.Stop();
                    return;
                }
                indicator.Visibility = Visibility.Visible;
                double targetX = current[0] * segW;
                if (animate)
                    indicatorSpring.AnimateTo(targetX, 0.82, 0.34);
                else if (!indicatorSpring.IsRunning)
                    indicatorSpring.Set(targetX);
                // If a spring is already carrying the pill there, a
                // same-index re-place must not snap it (that killed
                // the animation in Convert/Compress).
            };
            grid.SizeChanged += delegate { placeIndicator(false); };

            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                ToggleButton segment = new ToggleButton
                {
                    Content = options[i],
                    Style = SegmentStyle,
                    IsChecked = (i == selectedIndex),
                    Tag = index
                };
                AutomationProperties.SetName(segment, options[i]);
                Motion.AttachPressFeedback(segment, 0.96);
                // One tab stop for the whole control, arrows move
                // the selection like a radio group.
                segment.Focusable = index == Math.Max(0, selectedIndex);
                segment.Click += delegate
                {
                    current[0] = index;
                    for (int j = 0; j < segments.Length; j++)
                    {
                        segments[j].IsChecked = (j == index);
                        segments[j].Focusable = (j == index);
                    }
                    placeIndicator(true);
                    if (onSelected != null) onSelected(index);
                };
                segment.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
                {
                    int next = -1;
                    if (e.Key == Key.Right) next = Math.Min(segments.Length - 1, index + 1);
                    else if (e.Key == Key.Left) next = Math.Max(0, index - 1);
                    else if (e.Key == Key.Home) next = 0;
                    else if (e.Key == Key.End) next = segments.Length - 1;
                    if (next < 0 || next == index) return;
                    e.Handled = true;
                    segments[next].Focus();
                    segments[next].IsChecked = true;
                    current[0] = next;
                    for (int j = 0; j < segments.Length; j++)
                    {
                        segments[j].IsChecked = (j == next);
                        segments[j].Focusable = (j == next);
                    }
                    placeIndicator(true);
                    if (onSelected != null) onSelected(next);
                };
                segments[i] = segment;
                Grid.SetColumn(segment, i);
                grid.Children.Add(segment);
            }

            track.Child = grid;
            track.Tag = new object[] { segments, current, placeIndicator };
            return track;
        }

        public static void SetSegmentedIndex(Border track, int selectedIndex)
        {
            object[] state = track.Tag as object[];
            if (state == null) return;
            ToggleButton[] segments = (ToggleButton[])state[0];
            int[] current = (int[])state[1];
            Action<bool> placeIndicator = (Action<bool>)state[2];
            bool changed = current[0] != selectedIndex;
            current[0] = selectedIndex;
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i].IsChecked = (i == selectedIndex);
                segments[i].Focusable = selectedIndex >= 0
                    ? i == selectedIndex : i == 0;
            }
            // Same index: do not snap a pill that is already
            // springing there; placeIndicator guards that itself.
            placeIndicator(changed);
        }

        public static void ApplyToWindow(Window win)
        {
            win.Background = BrushBackground;
            win.Foreground = BrushTextPrimary;
            win.FontFamily = FontText;
            win.FontSize = FontSizeBody;
            win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            win.ResizeMode = ResizeMode.NoResize;
            win.WindowStyle = WindowStyle.SingleBorderWindow;
            win.UseLayoutRounding = true;
            win.SnapsToDevicePixels = true;
            win.SizeToContent = SizeToContent.Height;
            // Fit the work area at any display scaling (100-200%):
            // content scrolls instead of the window running off
            // the bottom of a small or heavily scaled screen.
            try
            {
                double workHeight = SystemParameters.WorkArea.Height;
                win.MaxHeight = Math.Max(420, Math.Min(760, workHeight - 32));
                double workWidth = SystemParameters.WorkArea.Width;
                if (win.Width > workWidth - 32)
                    win.Width = Math.Max(360, workWidth - 32);
            }
            catch { win.MaxHeight = 760; }

            TextOptions.SetTextFormattingMode(win, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(win, TextRenderingMode.ClearType);
            RenderOptions.SetClearTypeHint(win, ClearTypeHint.Enabled);

            win.SourceInitialized += delegate
            {
                ApplyDwmChrome(win);
            };

            // Keep the title bar in sync when Windows flips light/dark,
            // and unhook on close so the window is not captured forever.
            UserPreferenceChangedEventHandler onPref = delegate
            {
                win.Dispatcher.BeginInvoke((Action)delegate { ApplyDwmChrome(win); });
            };
            try
            {
                SystemEvents.UserPreferenceChanged += onPref;
                win.Closed += delegate
                {
                    try { SystemEvents.UserPreferenceChanged -= onPref; }
                    catch { }
                };
            }
            catch { }
        }

        private static void ApplyDwmChrome(Window win)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(win).Handle;
                if (hwnd == IntPtr.Zero) return;
                int dark = IsDarkMode ? 1 : 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int round = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
                // Blend the title bar into the grouped background so the
                // sheet reads as one surface. COLORREF is 0x00BBGGRR.
                // In high contrast, leave the title bar to Windows.
                if (IsHighContrast) return;
                Color bg = BrushBackground.Color;
                int caption = bg.R | (bg.G << 8) | (bg.B << 16);
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref caption, sizeof(int));
            }
            catch { }
        }
    }

    // Slider with keyboard, wheel, focus ring and a proper disabled look.

    // iOS switch with physical motion: the knob springs between ends
    // (damping 0.8, response 0.3 — momentum earns a hint of bounce),
    // stretches while pressed, and the track color cross-fades with
    // the same spring so cause and feedback share a frame.
    public class AppleSwitch : ToggleButton
    {
        private readonly Border _track;
        private readonly Border _knob;
        private readonly SolidColorBrush _trackBrush;
        private readonly TranslateTransform _knobShift;
        private readonly SpringValue _spring;
        private bool _pressed;

        public AppleSwitch()
        {
            Width = 51;
            Height = 31;
            Cursor = Cursors.Hand;
            Focusable = true;
            FocusVisualStyle = null;
            Background = Brushes.Transparent;
            BorderThickness = new Thickness(0);
            _trackBrush = new SolidColorBrush(WpfTheme.BrushSegmentTrack.Color);
            _track = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = _trackBrush,
                BorderThickness = new Thickness(1.5),
                BorderBrush = Brushes.Transparent
            };
            _knob = new Border
            {
                Width = 27,
                Height = 27,
                CornerRadius = new CornerRadius(14),
                Background = Brushes.White,
                BorderThickness = new Thickness(0.5),
                BorderBrush = WpfTheme.BrushBorder,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            _knobShift = new TranslateTransform(2, 0);
            _knob.RenderTransform = _knobShift;
            _track.Child = _knob;
            Content = _track;
            // Bare template: just the content, no chrome of its own.
            ControlTemplate template = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory presenter =
                new FrameworkElementFactory(typeof(ContentPresenter));
            template.VisualTree = presenter;
            Template = template;

            _spring = new SpringValue(0, delegate(double t)
            {
                double clamped = Math.Max(0, Math.Min(1, t));
                double travel = 20;
                double stretch = _pressed ? 5 : 0;
                _knob.Width = 27 + stretch;
                _knobShift.X = 2 + clamped * (travel - stretch * clamped);
                // Mutate one brush: no allocation per frame, and the
                // endpoints read the shared theme brushes live, so a
                // Windows theme flip is picked up on the next frame.
                _trackBrush.Color = LerpColor(
                    WpfTheme.BrushSegmentTrack.Color,
                    WpfTheme.BrushSwitchOn.Color, clamped);
            });

            Checked += delegate { _spring.AnimateTo(1, 0.8, 0.3); };
            Unchecked += delegate { _spring.AnimateTo(0, 0.8, 0.3); };
            PreviewMouseLeftButtonDown += delegate
            {
                if (!IsEnabled) return;
                _pressed = true;
                _spring.AnimateTo(IsChecked == true ? 1 : 0, 1.0, 0.2);
            };
            PreviewMouseLeftButtonUp += delegate { ReleasePress(); };
            MouseLeave += delegate { ReleasePress(); };
            LostMouseCapture += delegate { ReleasePress(); };
            GotKeyboardFocus += delegate { _track.BorderBrush = WpfTheme.BrushAccent; };
            LostKeyboardFocus += delegate { _track.BorderBrush = Brushes.Transparent; };
            IsEnabledChanged += delegate { Opacity = IsEnabled ? 1.0 : 0.45; };
            Loaded += delegate { _spring.Set(IsChecked == true ? 1 : 0); };
        }

        private void ReleasePress()
        {
            if (!_pressed) return;
            _pressed = false;
            // Re-apply so the knob unstretches even when the press
            // ends outside the switch without toggling it.
            _spring.AnimateTo(IsChecked == true ? 1 : 0, 1.0, 0.2);
        }

        private static Color LerpColor(Color a, Color b, double t)
        {
            return Color.FromArgb(
                (byte)(a.A + (b.A - a.A) * t),
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }
    }

    public class ModernSliderControl : UserControl
    {
        public event EventHandler<double> ValueChanged;

        private double _minimum = 0;
        private double _maximum = 100;
        private double _value = 50;
        private bool _isDragging = false;

        private Border _trackBg;
        private Border _trackFill;
        private Border _thumb;
        private Canvas _canvas;
        private ScaleTransform _thumbScale;
        private SpringValue _thumbSpring;
        private double _rubberOffset;

        public double Minimum
        {
            get { return _minimum; }
            set { _minimum = value; UpdateLayoutPositions(); }
        }

        public double Maximum
        {
            get { return _maximum; }
            set { _maximum = value; UpdateLayoutPositions(); }
        }

        public double Value
        {
            get { return _value; }
            set
            {
                double clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                if (Math.Abs(_value - clamped) > 0.001)
                {
                    _value = clamped;
                    UpdateLayoutPositions();
                    if (ValueChanged != null) ValueChanged(this, _value);
                }
            }
        }

        public ModernSliderControl()
        {
            Height = 30;
            Cursor = Cursors.Hand;
            Focusable = true;
            FocusVisualStyle = null;
            AutomationProperties.SetName(this, "Slider");

            Grid root = new Grid { VerticalAlignment = VerticalAlignment.Center, Height = 24 };
            _canvas = new Canvas { Height = 24 };

            _trackBg = new Border
            {
                Height = 5,
                CornerRadius = new CornerRadius(2.5),
                Background = WpfTheme.BrushSegmentTrack,
                VerticalAlignment = VerticalAlignment.Center
            };
            root.Children.Add(_trackBg);

            _trackFill = new Border
            {
                Height = 5,
                CornerRadius = new CornerRadius(2.5),
                Background = WpfTheme.BrushAccentFill,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            root.Children.Add(_trackFill);

            _thumb = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                Background = Brushes.White,
                BorderBrush = WpfTheme.BrushBorder,
                BorderThickness = new Thickness(1)
            };
            _thumbScale = new ScaleTransform(1, 1);
            _thumb.RenderTransform = _thumbScale;
            _thumb.RenderTransformOrigin = new Point(0.5, 0.5);
            _thumbSpring = new SpringValue(1, delegate(double v)
            {
                _thumbScale.ScaleX = v;
                _thumbScale.ScaleY = v;
            });
            _canvas.Children.Add(_thumb);
            root.Children.Add(_canvas);
            Content = root;

            SizeChanged += delegate { UpdateLayoutPositions(); };
            IsEnabledChanged += delegate { Opacity = IsEnabled ? 1.0 : 0.4; };
            GotKeyboardFocus += delegate { _thumb.BorderBrush = WpfTheme.BrushAccent; };
            LostKeyboardFocus += delegate { _thumb.BorderBrush = WpfTheme.BrushBorder; };
            LostMouseCapture += delegate
            {
                if (!_isDragging) return;
                _isDragging = false;
                _rubberOffset = 0;
                _thumbSpring.AnimateTo(1.0, 0.8, 0.32);
                UpdateLayoutPositions();
            };

            MouseDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (!IsEnabled) return;
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    _isDragging = true;
                    CaptureMouse();
                    Focus();
                    // Thumb grows on pointer-down: feedback before motion.
                    _thumbSpring.AnimateTo(1.18, 0.8, 0.28);
                    UpdateFromMouse(e.GetPosition(this).X);
                }
            };
            MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (_isDragging) UpdateFromMouse(e.GetPosition(this).X);
            };
            MouseUp += delegate
            {
                if (_isDragging)
                {
                    _isDragging = false;
                    _rubberOffset = 0;
                    _thumbSpring.AnimateTo(1.0, 0.8, 0.32);
                    UpdateLayoutPositions();
                    ReleaseMouseCapture();
                }
            };
            MouseWheel += delegate(object sender, MouseWheelEventArgs e)
            {
                // Only when focused: hovering must not eat page scroll.
                if (!IsEnabled || !IsKeyboardFocused) return;
                Value = _value + (e.Delta > 0 ? 1 : -1);
                e.Handled = true;
            };
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (!IsEnabled) return;
                double step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 1;
                switch (e.Key)
                {
                    case Key.Left:
                    case Key.Down:
                        Value = _value - step;
                        e.Handled = true;
                        break;
                    case Key.Right:
                    case Key.Up:
                        Value = _value + step;
                        e.Handled = true;
                        break;
                    case Key.PageUp:
                        Value = _value + 10;
                        e.Handled = true;
                        break;
                    case Key.PageDown:
                        Value = _value - 10;
                        e.Handled = true;
                        break;
                    case Key.Home:
                        Value = _minimum;
                        e.Handled = true;
                        break;
                    case Key.End:
                        Value = _maximum;
                        e.Handled = true;
                        break;
                }
            };
        }

        private void UpdateFromMouse(double mouseX)
        {
            double width = ActualWidth;
            if (width <= 24) return;
            double usable = width - 24;
            double raw = mouseX - 12;
            double rel = Math.Max(0, Math.Min(usable, raw));
            // Rubber-band past the ends: progressive resistance, never
            // a hard stop (skill §9). Value stays clamped; only the
            // thumb leans into the boundary.
            double overshoot = raw - rel;
            _rubberOffset = overshoot == 0 ? 0
                : (overshoot * usable * 0.55) / (usable + 0.55 * Math.Abs(overshoot)) * 0.35;
            double frac = rel / usable;
            Value = _minimum + frac * (_maximum - _minimum);
            UpdateLayoutPositions();
        }

        private void UpdateLayoutPositions()
        {
            double width = ActualWidth;
            if (width <= 24) return;
            double usable = width - 24;
            double frac = (_maximum > _minimum) ? (_value - _minimum) / (_maximum - _minimum) : 0;
            frac = Math.Max(0, Math.Min(1, frac));

            double thumbX = frac * usable + _rubberOffset;
            Canvas.SetLeft(_thumb, thumbX);
            Canvas.SetTop(_thumb, 1);
            _trackFill.Width = thumbX + 12;
        }
    }

    public class ModernProgressBarControl : UserControl
    {
        private double _minimum = 0;
        private double _maximum = 100;
        private double _value = 0;
        private Border _track;
        private Border _indicator;
        private SpringValue _spring;
        private double _displayFrac;

        public double Minimum
        {
            get { return _minimum; }
            set { _minimum = value; UpdateIndicator(); }
        }

        public double Maximum
        {
            get { return _maximum; }
            set { _maximum = value; UpdateIndicator(); }
        }

        public double Value
        {
            get { return _value; }
            set { _value = Math.Max(_minimum, Math.Min(_maximum, value)); UpdateIndicator(); }
        }

        public ModernProgressBarControl()
        {
            Height = 6;
            Grid grid = new Grid();

            _track = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = WpfTheme.BrushSegmentTrack,
                ClipToBounds = true
            };

            _indicator = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = WpfTheme.BrushAccentFill,
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };

            _track.Child = _indicator;
            grid.Children.Add(_track);
            Content = grid;
            // The bar springs to each new value from where it is, so
            // per-file progress feels continuous, not stepped.
            _spring = new SpringValue(0, delegate(double frac)
            {
                _displayFrac = Math.Max(0, Math.Min(1, frac));
                _indicator.Width = _displayFrac * Math.Max(0, ActualWidth);
            });
            SizeChanged += delegate { UpdateIndicator(); };
        }

        private void UpdateIndicator()
        {
            if (_spring == null) return;
            double frac = (_maximum > _minimum) ? (_value - _minimum) / (_maximum - _minimum) : 0;
            frac = Math.Max(0, Math.Min(1, frac));
            _spring.AnimateTo(frac, 1.0, 0.45);
        }
    }

    // Liquid glass without the cost: translucent fill, a bright
    // specular top edge and a layered static shadow, all drawn as
    // plain rounded rects in OnRender. No backdrop blur (WPF has
    // none worth using: AllowsTransparency kills ClearType and
    // acrylic burns GPU) and no DropShadowEffect (which re-renders
    // the whole subtree to a blurred surface on every press).
    // Brushes are the shared theme brushes, mutated in place on a
    // Windows theme flip, so the glass follows light/dark live.
    public class LiquidGlassBorder : Border
    {
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 0 || h <= 0) return;
            double r = CornerRadius.TopLeft;

            // Layered shadow: three offset rounded rects, alpha
            // falling off. Static geometry, composited by WPF.
            DrawRound(dc, new SolidColorBrush(Color.FromArgb(10, 0, 0, 0)),
                new Rect(0, 10, w, h), r);
            DrawRound(dc, new SolidColorBrush(Color.FromArgb(14, 0, 0, 0)),
                new Rect(0, 5, w, h), r);
            DrawRound(dc, new SolidColorBrush(Color.FromArgb(18, 0, 0, 0)),
                new Rect(0, 2, w, h), r);

            // Glass body.
            DrawRound(dc, WpfTheme.BrushFloating, new Rect(0, 0, w, h), r);

            // Edge + specular top highlight.
            Pen edge = new Pen(WpfTheme.BrushGlassEdge, 1);
            dc.DrawRoundedRectangle(null, edge,
                new Rect(0.5, 0.5, w - 1, h - 1), r, r);
            Pen spec = new Pen(WpfTheme.BrushGlassSpecular, 1);
            double inset = Math.Min(r + 6, w / 3);
            dc.DrawLine(spec, new Point(inset, 1), new Point(w - inset, 1));
        }

        private static void DrawRound(DrawingContext dc, Brush brush, Rect rect, double r)
        {
            dc.DrawRoundedRectangle(brush, null, rect, r, r);
        }
    }

    public static class LucideIcons
    {
        public const string Image = "M3 3h18a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zm6 8a2 2 0 1 0 0-4 2 2 0 0 0 0 4zm12 4-3.086-3.086a2 2 0 0 0-2.828 0L6 21";
        public const string Check = "M20 6 9 17l-5-5";
        public const string X = "M18 6 6 18M6 6l12 12";
        public const string ArrowRight = "M5 12h14M12 5l7 7-7 7";
        public const string Folder = "M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.93a2 2 0 0 1-1.66-.9l-.82-1.2A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13c0 1.1.9 2 2 2Z";
        public const string Eye = "M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7Z M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6Z";
        public const string Lock = "M19 11H5a2 2 0 0 0-2 2v7a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7a2 2 0 0 0-2-2ZM7 11V7a5 5 0 0 1 10 0v4";
        public const string Unlock = "M19 11H5a2 2 0 0 0-2 2v7a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7a2 2 0 0 0-2-2ZM7 11V7a5 5 0 0 1 9.9-1";
        public const string Compress = "M4 14h6v6M20 10h-6V4M14 10l7-7M3 21l7-7";
        public const string Resize = "M15 3h6v6M9 21H3v-6M21 3l-7 7M3 21l7-7";
        public const string Sparkles = "m12 3-1.912 5.813a2 2 0 0 1-1.275 1.275L3 12l5.813 1.912a2 2 0 0 1 1.275 1.275L12 21l1.912-5.813a2 2 0 0 1 1.275-1.275L21 12l-5.813-1.912a2 2 0 0 1-1.275-1.275L12 3Z";
        public const string Sliders = "M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3M1 14h6M9 8h6M17 16h6";
        public const string Info = "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20zM12 16v-4M12 8h.01";
        public const string ChevronLeft = "m15 18-6-6 6-6";
        public const string ChevronRight = "m9 18 6-6-6-6";
        public const string Shield = "M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z";

        public static ShapePath CreatePath(string geometryData, Brush stroke, double size, double strokeThickness)
        {
            return new ShapePath
            {
                Data = Geometry.Parse(geometryData),
                Stroke = stroke,
                StrokeThickness = strokeThickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform
            };
        }

        public static ShapePath CreatePath(string geometryData, Brush stroke, double size)
        {
            return CreatePath(geometryData, stroke, size, 1.7);
        }
    }
}
