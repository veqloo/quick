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
    // Apple-inspired design system for Veqlo Quick: quiet neutrals, one blue
    // accent, pill buttons, soft cards, generous spacing. Original design,
    // built with Segoe UI Variable (the closest native font on Windows).
    // Every window and control takes its look from here.
    public static class WpfTheme
    {
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        public static bool IsDarkMode = false;

        // Shape tokens
        public const double RadiusCard = 16;
        public const double RadiusControl = 12;
        public const double RadiusSmall = 10;

        // Type tokens
        public const double FontSizeTitle = 20;
        public const double FontSizeSubtitle = 13;
        public const double FontSizeBody = 13;
        public const double FontSizeCaption = 12;
        public const double FontSizeSmall = 11;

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

            if (IsDarkMode)
            {
                BrushBackground.Color = Rgb(28, 28, 30);        // #1C1C1E
                BrushSurface.Color = Rgb(44, 44, 46);           // #2C2C2E
                BrushSurfaceHover.Color = Rgb(58, 58, 60);      // #3A3A3C
                BrushSurfaceSelected.Color = Rgb(10, 42, 74);   // deep blue tint
                BrushControlFill.Color = Rgb(58, 58, 60);       // #3A3A3C
                BrushBorder.Color = Rgb(56, 56, 58);            // #38383A
                BrushBorderHover.Color = Rgb(72, 72, 74);       // #48484A
                BrushBorderSelected.Color = Rgb(41, 151, 255);  // #2997FF
                BrushTextPrimary.Color = Rgb(245, 245, 247);    // #F5F5F7
                BrushTextSecondary.Color = Rgb(161, 161, 166);  // #A1A1A6
                BrushTextMuted.Color = Rgb(142, 142, 147);      // #8E8E93
                BrushAccent.Color = Rgb(41, 151, 255);          // #2997FF
                BrushAccentHover.Color = Rgb(64, 156, 255);     // #409CFF
                BrushAccentPressed.Color = Rgb(0, 113, 227);    // #0071E3
                BrushAccentMuted.Color = Color.FromArgb(46, 41, 151, 255);
                BrushSuccess.Color = Rgb(48, 209, 88);          // #30D158
                BrushSuccessMuted.Color = Color.FromArgb(36, 48, 209, 88);
                BrushWarning.Color = Rgb(255, 159, 10);         // #FF9F0A
                BrushWarningMuted.Color = Color.FromArgb(36, 255, 159, 10);
                BrushError.Color = Rgb(255, 69, 58);            // #FF453A
                BrushErrorHover.Color = Rgb(255, 105, 97);
                BrushErrorMuted.Color = Color.FromArgb(36, 255, 69, 58);
            }
            else
            {
                BrushBackground.Color = Rgb(245, 245, 247);     // #F5F5F7
                BrushSurface.Color = Rgb(255, 255, 255);        // #FFFFFF
                BrushSurfaceHover.Color = Rgb(251, 251, 253);   // #FBFBFD
                BrushSurfaceSelected.Color = Rgb(232, 242, 254);
                BrushControlFill.Color = Rgb(232, 232, 237);    // #E8E8ED
                BrushBorder.Color = Rgb(227, 227, 232);
                BrushBorderHover.Color = Rgb(210, 210, 215);    // #D2D2D7
                BrushBorderSelected.Color = Rgb(0, 113, 227);   // #0071E3
                BrushTextPrimary.Color = Rgb(29, 29, 31);       // #1D1D1F
                BrushTextSecondary.Color = Rgb(110, 110, 115);  // #6E6E73
                BrushTextMuted.Color = Rgb(134, 134, 139);      // #86868B
                BrushAccent.Color = Rgb(0, 113, 227);           // #0071E3
                BrushAccentHover.Color = Rgb(0, 119, 237);      // #0077ED
                BrushAccentPressed.Color = Rgb(0, 96, 201);     // #0060C9
                BrushAccentMuted.Color = Color.FromArgb(28, 0, 113, 227);
                BrushSuccess.Color = Rgb(36, 138, 61);          // #248A3D
                BrushSuccessMuted.Color = Color.FromArgb(28, 36, 138, 61);
                BrushWarning.Color = Rgb(178, 80, 0);
                BrushWarningMuted.Color = Color.FromArgb(28, 255, 159, 10);
                BrushError.Color = Rgb(215, 0, 21);             // #D70015
                BrushErrorHover.Color = Rgb(183, 0, 18);
                BrushErrorMuted.Color = Color.FromArgb(24, 215, 0, 21);
            }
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
            return new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 18,
                Opacity = IsDarkMode ? 0.0 : 0.07,
                ShadowDepth = 3,
                Direction = 270
            };
        }

        private static DropShadowEffect FocusRing()
        {
            return new DropShadowEffect
            {
                Color = BrushAccent.Color,
                BlurRadius = 8,
                Opacity = 0.55,
                ShadowDepth = 0
            };
        }

        private static Style BuildButtonStyle(bool primary, bool ghost, bool danger)
        {
            Style style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Button.HeightProperty, 36.0));
            style.Setters.Add(new Setter(Button.MinWidthProperty, 92.0));
            style.Setters.Add(new Setter(Button.FontSizeProperty, FontSizeBody));
            style.Setters.Add(new Setter(Button.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(Button.FontWeightProperty,
                primary || danger ? FontWeights.SemiBold : FontWeights.Medium));
            style.Setters.Add(new Setter(Button.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(Button.FocusVisualStyleProperty, null));

            Brush normal = primary ? (Brush)BrushAccent : danger ? (Brush)BrushError
                : ghost ? (Brush)Brushes.Transparent : (Brush)BrushControlFill;
            Brush hover = primary ? (Brush)BrushAccentHover : danger ? (Brush)BrushErrorHover
                : (Brush)BrushSurfaceHover;
            Brush pressed = primary ? (Brush)BrushAccentPressed : danger ? (Brush)BrushErrorHover
                : (Brush)BrushSurfaceSelected;
            Brush text = primary || danger ? (Brush)Brushes.White
                : ghost ? (Brush)BrushAccent : (Brush)BrushTextPrimary;

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "btnBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(18)); // pill
            border.SetValue(Border.BackgroundProperty, normal);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            border.SetValue(Border.PaddingProperty, new Thickness(20, 0, 20, 0));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, text);
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hover, "btnBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger pressTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, pressed, "btnBorder"));
            template.Triggers.Add(pressTrigger);

            Trigger focusTrigger = new Trigger { Property = Button.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "btnBorder"));
            focusTrigger.Setters.Add(new Setter(Border.EffectProperty, FocusRing(), "btnBorder"));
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
            boxBorder.SetValue(Border.WidthProperty, 20.0);
            boxBorder.SetValue(Border.HeightProperty, 20.0);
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
            content.SetValue(ContentPresenter.MarginProperty, new Thickness(28, 0, 0, 0));
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushTextPrimary);
            grid.AppendChild(content);
            template.VisualTree = grid;

            Trigger checkedTrigger = new Trigger { Property = CheckBox.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushAccent, "boxBorder"));
            checkedTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "boxBorder"));
            checkedTrigger.Setters.Add(new Setter(ShapePath.VisibilityProperty, Visibility.Visible, "checkMark"));
            template.Triggers.Add(checkedTrigger);

            Trigger hoverTrigger = new Trigger { Property = CheckBox.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "boxBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger focusTrigger = new Trigger { Property = CheckBox.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "boxBorder"));
            focusTrigger.Setters.Add(new Setter(Border.EffectProperty, FocusRing(), "boxBorder"));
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
            style.Setters.Add(new Setter(TextBox.PaddingProperty, new Thickness(12, 7, 12, 7)));
            style.Setters.Add(new Setter(TextBox.FocusVisualStyleProperty, null));

            ControlTemplate template = new ControlTemplate(typeof(TextBox));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "txtBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(RadiusControl));
            border.SetValue(Border.BackgroundProperty, BrushControlFill);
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
            border.SetValue(Border.BorderBrushProperty, BrushBorder);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.PaddingProperty, new Thickness(14, 11, 14, 11));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = ToggleButton.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceHover, "cardBorder"));
            hoverTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushBorderHover, "cardBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceSelected, "cardBorder"));
            checkedTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushBorderSelected, "cardBorder"));
            checkedTrigger.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1.5), "cardBorder"));
            template.Triggers.Add(checkedTrigger);

            Trigger focusTrigger = new Trigger { Property = ToggleButton.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "cardBorder"));
            focusTrigger.Setters.Add(new Setter(Border.EffectProperty, FocusRing(), "cardBorder"));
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
            style.Setters.Add(new Setter(ToggleButton.FontSizeProperty, FontSizeCaption));
            style.Setters.Add(new Setter(ToggleButton.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(ToggleButton.FocusVisualStyleProperty, null));
            style.Setters.Add(new Setter(ToggleButton.HeightProperty, 30.0));

            ControlTemplate template = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "segBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(15));
            border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            border.SetValue(Border.PaddingProperty, new Thickness(12, 0, 12, 0));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushTextSecondary);
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = ToggleButton.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(TextElement.ForegroundProperty, BrushTextPrimary, "segBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurface, "segBorder"));
            checkedTrigger.Setters.Add(new Setter(TextElement.ForegroundProperty, BrushTextPrimary, "segBorder"));
            checkedTrigger.Setters.Add(new Setter(Border.EffectProperty, CardShadow(), "segBorder"));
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
            style.Setters.Add(new Setter(ToggleButton.WidthProperty, 46.0));
            style.Setters.Add(new Setter(ToggleButton.HeightProperty, 28.0));
            style.Setters.Add(new Setter(ToggleButton.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(ToggleButton.FocusVisualStyleProperty, null));

            ControlTemplate template = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory track = new FrameworkElementFactory(typeof(Border), "track");
            track.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
            track.SetValue(Border.BackgroundProperty, BrushControlFill);
            track.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            track.SetValue(Border.BorderBrushProperty, Brushes.Transparent);

            FrameworkElementFactory knob = new FrameworkElementFactory(typeof(Border), "knob");
            knob.SetValue(Border.WidthProperty, 24.0);
            knob.SetValue(Border.HeightProperty, 24.0);
            knob.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            knob.SetValue(Border.BackgroundProperty, Brushes.White);
            knob.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            knob.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Center);
            knob.SetValue(Border.MarginProperty, new Thickness(2, 0, 0, 0));
            knob.SetValue(Border.EffectProperty, new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 5,
                Opacity = 0.25,
                ShadowDepth = 1,
                Direction = 270
            });
            track.AppendChild(knob);
            template.VisualTree = track;

            Trigger checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSuccess, "track"));
            checkedTrigger.Setters.Add(new Setter(Border.HorizontalAlignmentProperty, HorizontalAlignment.Right, "knob"));
            checkedTrigger.Setters.Add(new Setter(Border.MarginProperty, new Thickness(0, 0, 2, 0), "knob"));
            template.Triggers.Add(checkedTrigger);

            Trigger focusTrigger = new Trigger { Property = ToggleButton.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "track"));
            focusTrigger.Setters.Add(new Setter(Border.EffectProperty, FocusRing(), "track"));
            template.Triggers.Add(focusTrigger);

            Trigger disabledTrigger = new Trigger { Property = ToggleButton.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.45, "track"));
            template.Triggers.Add(disabledTrigger);

            style.Setters.Add(new Setter(ToggleButton.TemplateProperty, template));
            return style;
        }

        // --- Factories ---

        public static Button CreatePrimaryButton(string text)
        {
            return new Button { Content = text, Style = PrimaryButtonStyle };
        }

        public static Button CreateSecondaryButton(string text)
        {
            return new Button { Content = text, Style = SecondaryButtonStyle };
        }

        public static Button CreateGhostButton(string text)
        {
            Button btn = new Button { Content = text, Style = GhostButtonStyle };
            btn.MinWidth = 0;
            btn.Height = 32;
            return btn;
        }

        public static Button CreateDangerButton(string text)
        {
            return new Button { Content = text, Style = DangerButtonStyle };
        }

        public static CheckBox CreateCheckBox(string text, bool isChecked)
        {
            return new CheckBox { Content = text, IsChecked = isChecked, Style = ModernCheckBoxStyle };
        }

        public static TextBox CreateTextBox(string text)
        {
            return new TextBox { Text = text, Style = ModernTextBoxStyle };
        }

        public static Border CreateCard()
        {
            return new Border
            {
                Background = BrushSurface,
                BorderBrush = BrushBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(RadiusCard),
                Padding = new Thickness(16, 14, 16, 14),
                Effect = CardShadow()
            };
        }

        public static TextBlock CreateSectionLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = FontSizeCaption,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushTextSecondary,
                Margin = new Thickness(2, 0, 0, 8)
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

        // Label + switch row. Returns the row; the toggle is given back via out.
        public static Grid CreateSwitchRow(string label, string caption, bool isChecked,
            out ToggleButton toggle)
        {
            Grid grid = new Grid();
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
                    FontSize = FontSizeSmall,
                    Foreground = BrushTextSecondary,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 1, 12, 0)
                });
            }
            Grid.SetColumn(textStack, 0);
            grid.Children.Add(textStack);

            toggle = new ToggleButton
            {
                Style = SwitchStyle,
                IsChecked = isChecked,
                VerticalAlignment = VerticalAlignment.Center
            };
            AutomationProperties.SetName(toggle, label);
            Grid.SetColumn(toggle, 1);
            grid.Children.Add(toggle);

            return grid;
        }

        // Segmented control: a pill track with mutually exclusive segments.
        // onSelected receives the chosen index. Returns the track; call
        // SetSegmentedIndex to change selection from code.
        public static Border CreateSegmentedControl(string[] options, int selectedIndex,
            Action<int> onSelected)
        {
            Border track = new Border
            {
                Background = BrushControlFill,
                CornerRadius = new CornerRadius(17),
                Padding = new Thickness(3)
            };

            Grid grid = new Grid();
            for (int i = 0; i < options.Length; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            ToggleButton[] segments = new ToggleButton[options.Length];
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
                segment.Click += delegate
                {
                    for (int j = 0; j < segments.Length; j++)
                    {
                        segments[j].IsChecked = (j == index);
                    }
                    if (onSelected != null) onSelected(index);
                };
                segments[i] = segment;
                Grid.SetColumn(segment, i);
                grid.Children.Add(segment);
            }

            track.Child = grid;
            track.Tag = segments;
            return track;
        }

        public static void SetSegmentedIndex(Border track, int selectedIndex)
        {
            ToggleButton[] segments = track.Tag as ToggleButton[];
            if (segments == null) return;
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i].IsChecked = (i == selectedIndex);
            }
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
            win.MaxHeight = 760;

            TextOptions.SetTextFormattingMode(win, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(win, TextRenderingMode.ClearType);
            RenderOptions.SetClearTypeHint(win, ClearTypeHint.Enabled);

            win.SourceInitialized += delegate
            {
                ApplyDwmChrome(win);
            };

            // Keep the title bar in sync when Windows flips light/dark.
            try
            {
                SystemEvents.UserPreferenceChanged += delegate
                {
                    win.Dispatcher.BeginInvoke((Action)delegate { ApplyDwmChrome(win); });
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
            }
            catch { }
        }
    }

    // Slider with keyboard, wheel, focus ring and a proper disabled look.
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
            Height = 28;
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
                Background = WpfTheme.BrushControlFill,
                VerticalAlignment = VerticalAlignment.Center
            };
            root.Children.Add(_trackBg);

            _trackFill = new Border
            {
                Height = 5,
                CornerRadius = new CornerRadius(2.5),
                Background = WpfTheme.BrushAccent,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            root.Children.Add(_trackFill);

            _thumb = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(11),
                Background = Brushes.White,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(2),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 6,
                    Opacity = 0.28,
                    ShadowDepth = 1,
                    Direction = 270
                }
            };
            _canvas.Children.Add(_thumb);
            root.Children.Add(_canvas);
            Content = root;

            SizeChanged += delegate { UpdateLayoutPositions(); };
            IsEnabledChanged += delegate { Opacity = IsEnabled ? 1.0 : 0.4; };
            GotKeyboardFocus += delegate { _thumb.BorderBrush = WpfTheme.BrushAccent; };
            LostKeyboardFocus += delegate { _thumb.BorderBrush = Brushes.Transparent; };
            LostMouseCapture += delegate { _isDragging = false; };

            MouseDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (!IsEnabled) return;
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    _isDragging = true;
                    CaptureMouse();
                    Focus();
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
                    ReleaseMouseCapture();
                }
            };
            MouseWheel += delegate(object sender, MouseWheelEventArgs e)
            {
                if (!IsEnabled) return;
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
            if (width <= 22) return;
            double usable = width - 22;
            double rel = Math.Max(0, Math.Min(usable, mouseX - 11));
            double frac = rel / usable;
            Value = _minimum + frac * (_maximum - _minimum);
        }

        private void UpdateLayoutPositions()
        {
            double width = ActualWidth;
            if (width <= 22) return;
            double usable = width - 22;
            double frac = (_maximum > _minimum) ? (_value - _minimum) / (_maximum - _minimum) : 0;
            frac = Math.Max(0, Math.Min(1, frac));

            double thumbX = frac * usable;
            Canvas.SetLeft(_thumb, thumbX);
            Canvas.SetTop(_thumb, 1);
            _trackFill.Width = thumbX + 11;
        }
    }

    public class ModernProgressBarControl : UserControl
    {
        private double _minimum = 0;
        private double _maximum = 100;
        private double _value = 0;
        private Border _track;
        private Border _indicator;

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
                Background = WpfTheme.BrushControlFill,
                ClipToBounds = true
            };

            _indicator = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = WpfTheme.BrushAccent,
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };

            _track.Child = _indicator;
            grid.Children.Add(_track);
            Content = grid;
            SizeChanged += delegate { UpdateIndicator(); };
        }

        private void UpdateIndicator()
        {
            double width = ActualWidth;
            if (width <= 0) return;
            double frac = (_maximum > _minimum) ? (_value - _minimum) / (_maximum - _minimum) : 0;
            frac = Math.Max(0, Math.Min(1, frac));
            _indicator.Width = frac * width;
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
