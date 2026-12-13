using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using ShapePath = System.Windows.Shapes.Path;

[assembly: System.Reflection.AssemblyTitle("Veqlo Quick Setup")]
[assembly: System.Reflection.AssemblyDescription("Installs Veqlo Quick, the File Explorer image utility by Veqlo.")]
[assembly: System.Reflection.AssemblyCompany("Veqlo")]
[assembly: System.Reflection.AssemblyProduct("Veqlo Quick")]
[assembly: System.Reflection.AssemblyVersion("1.3.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.3.0.0")]

namespace VeqloQuickSetup
{

    // Minimal Apple-style spring motion for the installer (same physics
    // as src/app/Spring.cs; duplicated because setup is one file).
    // Press feedback on pointer-down, interruptible, velocity-carrying.
    public static class SetupMotion
    {
        private sealed class Spring
        {
            private double _v, _vel, _target, _damping = 1, _response = 0.35;
            private bool _running;
            private TimeSpan _last;
            private readonly Action<double> _apply;
            public Spring(double initial, Action<double> apply) { _v = _target = initial; _apply = apply; }
            public void To(double target, double damping, double response)
            {
                _target = target; _damping = damping; _response = response;
                try { if (!SystemParameters.ClientAreaAnimation) { _v = target; _vel = 0; _apply(_v); return; } }
                catch { }
                if (!_running) { _running = true; _last = TimeSpan.Zero; CompositionTarget.Rendering += Tick; }
            }
            private void Tick(object sender, EventArgs e)
            {
                TimeSpan now = ((RenderingEventArgs)e).RenderingTime;
                if (_last == TimeSpan.Zero) { _last = now; return; }
                double dt = Math.Min(0.064, (now - _last).TotalSeconds); _last = now;
                if (dt <= 0) return;
                double omega = 2 * Math.PI / _response;
                int steps = Math.Max(1, (int)Math.Ceiling(dt / (1.0 / 480)));
                double h = dt / steps;
                for (int i = 0; i < steps; i++)
                {
                    _vel += (-omega * omega * (_v - _target) - 2 * _damping * omega * _vel) * h;
                    _v += _vel * h;
                }
                if (Math.Abs(_v - _target) < 0.001 && Math.Abs(_vel) < 0.01)
                {
                    _v = _target; _vel = 0; _apply(_v);
                    _running = false; CompositionTarget.Rendering -= Tick; return;
                }
                _apply(_v);
            }
        }

        public static void Press(FrameworkElement el)
        {
            ScaleTransform scale = new ScaleTransform(1, 1);
            el.RenderTransform = scale;
            el.RenderTransformOrigin = new Point(0.5, 0.5);
            Spring spring = new Spring(1, delegate(double v) { scale.ScaleX = v; scale.ScaleY = v; });
            bool pressed = false;
            el.PreviewMouseLeftButtonDown += delegate { if (el.IsEnabled) { pressed = true; spring.To(0.97, 1.0, 0.18); } };
            el.PreviewMouseLeftButtonUp += delegate { if (pressed) { pressed = false; spring.To(1.0, 0.8, 0.32); } };
            el.MouseLeave += delegate { if (pressed) { pressed = false; spring.To(1.0, 1.0, 0.3); } };
        }

        public static void Materialize(FrameworkElement el)
        {
            ScaleTransform scale = new ScaleTransform(0.965, 0.965);
            el.RenderTransform = scale;
            el.RenderTransformOrigin = new Point(0.5, 0.5);
            el.Opacity = 0;
            Spring spring = new Spring(0, delegate(double t)
            {
                double sc = 0.965 + 0.035 * t;
                scale.ScaleX = sc; scale.ScaleY = sc;
                el.Opacity = Math.Max(0, Math.Min(1, t));
            });
            spring.To(1, 1.0, 0.42);
        }
    }

    public static class SetupTheme
    {
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        public static bool IsDarkMode = true;
        public static bool IsHighContrast = false;
        public static SolidColorBrush BrushOnAccent;

        public static Color ColorBackground;
        public static Color ColorSurface;
        public static Color ColorSurfaceHover;
        public static Color ColorSurfaceSelected;
        public static Color ColorBorder;
        public static Color ColorBorderHover;
        public static Color ColorBorderSelected;
        public static Color ColorTextPrimary;
        public static Color ColorTextSecondary;
        public static Color ColorTextMuted;
        public static Color ColorAccent;
        public static Color ColorAccentHover;
        public static Color ColorAccentPressed;
        public static Color ColorAccentMuted;
        public static Color ColorSuccess;
        public static Color ColorError;
        public static Color ColorErrorHover;

        public static SolidColorBrush BrushBackground;
        public static SolidColorBrush BrushSurface;
        public static SolidColorBrush BrushSurfaceHover;
        public static SolidColorBrush BrushSurfaceSelected;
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
        public static SolidColorBrush BrushError;
        public static SolidColorBrush BrushErrorHover;
        public static SolidColorBrush BrushSeparator;
        public static SolidColorBrush BrushFill;
        public static SolidColorBrush BrushFloating;
        public static SolidColorBrush BrushAccentFill;
        public static SolidColorBrush BrushGlassEdge;
        public static SolidColorBrush BrushGlassSpecular;

        public static FontFamily FontDisplay;
        public static FontFamily FontText;

        public static Style PrimaryButtonStyle;
        public static Style SecondaryButtonStyle;
        public static Style DangerButtonStyle;
        public static Style ModernCheckBoxStyle;
        public static Style ModernTextBoxStyle;

        static SetupTheme()
        {
            BrushBackground = new SolidColorBrush();
            BrushSurface = new SolidColorBrush();
            BrushSurfaceHover = new SolidColorBrush();
            BrushSurfaceSelected = new SolidColorBrush();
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
            BrushError = new SolidColorBrush();
            BrushErrorHover = new SolidColorBrush();
            BrushSeparator = new SolidColorBrush();
            BrushFill = new SolidColorBrush();
            BrushFloating = new SolidColorBrush();
            BrushAccentFill = new SolidColorBrush();
            BrushGlassEdge = new SolidColorBrush();
            BrushGlassSpecular = new SolidColorBrush();
            BrushOnAccent = new SolidColorBrush(Colors.White);

            FontDisplay = new FontFamily("Segoe UI Variable Display, Segoe UI");
            FontText = new FontFamily("Segoe UI Variable Text, Segoe UI");

            RefreshTheme();

            PrimaryButtonStyle = BuildPrimaryButtonStyle();
            SecondaryButtonStyle = BuildSecondaryButtonStyle();
            DangerButtonStyle = BuildDangerButtonStyle();
            ModernCheckBoxStyle = BuildModernCheckBoxStyle();
            ModernTextBoxStyle = BuildModernTextBoxStyle();
        }

        // Brushes are mutated in place, so flipping Windows
        // light/dark with setup open updates the whole window live.
        public static void RefreshTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int) IsDarkMode = ((int)val == 0);
                    }
                }
            }
            catch { }

            try { IsHighContrast = SystemParameters.HighContrast; }
            catch { IsHighContrast = false; }

            if (IsHighContrast)
            {
                // The person's own Windows palette, respected fully:
                // system colours, solid surfaces, no glass.
                ColorBackground = SystemColors.WindowColor;
                ColorSurface = SystemColors.WindowColor;
                ColorSurfaceHover = SystemColors.ControlColor;
                ColorSurfaceSelected = SystemColors.ControlColor;
                ColorBorder = SystemColors.WindowTextColor;
                ColorBorderHover = SystemColors.WindowTextColor;
                ColorBorderSelected = SystemColors.HighlightColor;
                ColorTextPrimary = SystemColors.WindowTextColor;
                ColorTextSecondary = SystemColors.WindowTextColor;
                ColorTextMuted = SystemColors.GrayTextColor;
                ColorAccent = SystemColors.HighlightColor;
                ColorAccentHover = SystemColors.HighlightColor;
                ColorAccentPressed = SystemColors.HighlightColor;
                ColorAccentMuted = SystemColors.ControlColor;
                ColorSuccess = SystemColors.WindowTextColor;
                ColorError = SystemColors.WindowTextColor;
                ColorErrorHover = SystemColors.WindowTextColor;
            }
            else if (IsDarkMode)
            {
                ColorBackground = Color.FromRgb(0, 0, 0);
                ColorSurface = Color.FromRgb(28, 28, 30);
                ColorSurfaceHover = Color.FromRgb(44, 44, 46);
                ColorSurfaceSelected = Color.FromRgb(58, 58, 60);
                ColorBorder = Color.FromArgb(41, 84, 84, 88);
                ColorBorderHover = Color.FromArgb(77, 84, 84, 88);
                ColorBorderSelected = Color.FromRgb(10, 132, 255);
                ColorTextPrimary = Color.FromRgb(255, 255, 255);
                ColorTextSecondary = Color.FromArgb(153, 235, 235, 245);
                ColorTextMuted = Color.FromArgb(115, 235, 235, 245);
                ColorAccent = Color.FromRgb(10, 132, 255);
                ColorAccentHover = Color.FromRgb(64, 156, 255);
                ColorAccentPressed = Color.FromRgb(0, 113, 227);
                ColorAccentMuted = Color.FromArgb(38, 10, 132, 255);
                ColorSuccess = Color.FromRgb(48, 209, 88);
                ColorError = Color.FromRgb(255, 69, 58);
                ColorErrorHover = Color.FromRgb(255, 105, 97);
            }
            else
            {
                ColorBackground = Color.FromRgb(242, 242, 247);
                ColorSurface = Color.FromRgb(255, 255, 255);
                ColorSurfaceHover = Color.FromRgb(242, 242, 247);
                ColorSurfaceSelected = Color.FromRgb(229, 229, 234);
                ColorBorder = Color.FromArgb(31, 60, 60, 67);
                ColorBorderHover = Color.FromArgb(51, 60, 60, 67);
                ColorBorderSelected = Color.FromRgb(0, 122, 255);
                ColorTextPrimary = Color.FromRgb(0, 0, 0);
                ColorTextSecondary = Color.FromArgb(153, 60, 60, 67);
                ColorTextMuted = Color.FromArgb(115, 60, 60, 67);
                ColorAccent = Color.FromRgb(0, 122, 255);
                ColorAccentHover = Color.FromRgb(0, 113, 235);
                ColorAccentPressed = Color.FromRgb(0, 100, 210);
                ColorAccentMuted = Color.FromArgb(26, 0, 122, 255);
                ColorSuccess = Color.FromRgb(52, 199, 89);
                ColorError = Color.FromRgb(255, 59, 48);
                ColorErrorHover = Color.FromRgb(215, 50, 40);
            }

            BrushBackground.Color = ColorBackground;
            BrushSurface.Color = ColorSurface;
            BrushSurfaceHover.Color = ColorSurfaceHover;
            BrushSurfaceSelected.Color = ColorSurfaceSelected;
            BrushBorder.Color = ColorBorder;
            BrushBorderHover.Color = ColorBorderHover;
            BrushBorderSelected.Color = ColorBorderSelected;
            BrushTextPrimary.Color = ColorTextPrimary;
            BrushTextSecondary.Color = ColorTextSecondary;
            BrushTextMuted.Color = ColorTextMuted;
            BrushAccent.Color = ColorAccent;
            BrushAccentHover.Color = ColorAccentHover;
            BrushAccentPressed.Color = ColorAccentPressed;
            BrushAccentMuted.Color = ColorAccentMuted;
            BrushSuccess.Color = ColorSuccess;
            BrushError.Color = ColorError;
            BrushErrorHover.Color = ColorErrorHover;
            if (IsHighContrast)
            {
                BrushSeparator.Color = SystemColors.WindowTextColor;
                BrushFill.Color = SystemColors.ControlColor;
                BrushFloating.Color = SystemColors.WindowColor;
                BrushAccentFill.Color = ColorAccent;
                BrushGlassEdge.Color = Colors.Transparent;
                BrushGlassSpecular.Color = Colors.Transparent;
                BrushOnAccent.Color = SystemColors.HighlightTextColor;
                return;
            }

            BrushOnAccent.Color = Colors.White;
            BrushSeparator.Color = IsDarkMode
                ? Color.FromArgb(41, 84, 84, 88) : Color.FromArgb(31, 60, 60, 67);
            BrushFill.Color = IsDarkMode
                ? Color.FromArgb(61, 118, 118, 128) : Color.FromArgb(31, 118, 118, 128);
            // Liquid glass fill: translucent, specular edge on top.
            // Solid instead when Windows transparency effects are off.
            bool transparency = true;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("EnableTransparency");
                        if (val is int) transparency = ((int)val != 0);
                    }
                }
            }
            catch { }
            BrushFloating.Color = !transparency
                ? (IsDarkMode ? Color.FromRgb(36, 36, 38) : Color.FromRgb(250, 250, 252))
                : IsDarkMode
                    ? Color.FromArgb(205, 36, 36, 38) : Color.FromArgb(198, 250, 250, 252);
            BrushAccentFill.Color = ColorAccent;
            BrushGlassEdge.Color = !transparency
                ? Colors.Transparent
                : IsDarkMode
                    ? Color.FromArgb(46, 255, 255, 255) : Color.FromArgb(140, 255, 255, 255);
            BrushGlassSpecular.Color = !transparency
                ? Colors.Transparent
                : IsDarkMode
                    ? Color.FromArgb(64, 255, 255, 255) : Color.FromArgb(235, 255, 255, 255);
        }

        private static Style BuildPrimaryButtonStyle()
        {
            Style style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Button.HeightProperty, 44.0));
            style.Setters.Add(new Setter(Button.FontSizeProperty, 15.0));
            style.Setters.Add(new Setter(Button.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(Button.FontWeightProperty, FontWeights.SemiBold));
            style.Setters.Add(new Setter(Button.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(Button.FocusVisualStyleProperty, null));

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "btnBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(22));
            border.SetValue(Border.BackgroundProperty, BrushAccentFill);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)));
            border.SetValue(Border.PaddingProperty, new Thickness(22, 0, 22, 0));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushOnAccent);
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushAccentHover, "btnBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger pressTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushAccentPressed, "btnBorder"));
            template.Triggers.Add(pressTrigger);

            Trigger disTrigger = new Trigger { Property = Button.IsEnabledProperty, Value = false };
            disTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.45, "btnBorder"));
            template.Triggers.Add(disTrigger);

            style.Setters.Add(new Setter(Button.TemplateProperty, template));
            return style;
        }

        private static Style BuildSecondaryButtonStyle()
        {
            Style style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Button.HeightProperty, 44.0));
            style.Setters.Add(new Setter(Button.FontSizeProperty, 15.0));
            style.Setters.Add(new Setter(Button.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(Button.FontWeightProperty, FontWeights.Medium));
            style.Setters.Add(new Setter(Button.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(Button.FocusVisualStyleProperty, null));

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "btnBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(22));
            border.SetValue(Border.BackgroundProperty, BrushFill);
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.PaddingProperty, new Thickness(22, 0, 22, 0));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushTextPrimary);
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceHover, "btnBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger pressTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushSurfaceSelected, "btnBorder"));
            template.Triggers.Add(pressTrigger);

            Trigger disTrigger = new Trigger { Property = Button.IsEnabledProperty, Value = false };
            disTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.45, "btnBorder"));
            template.Triggers.Add(disTrigger);

            style.Setters.Add(new Setter(Button.TemplateProperty, template));
            return style;
        }

        private static Style BuildDangerButtonStyle()
        {
            Style style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Button.HeightProperty, 44.0));
            style.Setters.Add(new Setter(Button.FontSizeProperty, 15.0));
            style.Setters.Add(new Setter(Button.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(Button.FontWeightProperty, FontWeights.SemiBold));
            style.Setters.Add(new Setter(Button.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(Button.FocusVisualStyleProperty, null));

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "btnBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(22));
            border.SetValue(Border.BackgroundProperty, BrushError);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(0));
            border.SetValue(Border.PaddingProperty, new Thickness(16, 0, 16, 0));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushOnAccent);
            border.AppendChild(content);
            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushErrorHover, "btnBorder"));
            template.Triggers.Add(hoverTrigger);

            Trigger pressTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(185, 28, 28)), "btnBorder"));
            template.Triggers.Add(pressTrigger);

            Trigger disTrigger = new Trigger { Property = Button.IsEnabledProperty, Value = false };
            disTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.45, "btnBorder"));
            template.Triggers.Add(disTrigger);

            style.Setters.Add(new Setter(Button.TemplateProperty, template));
            return style;
        }

        private static Style BuildModernCheckBoxStyle()
        {
            Style style = new Style(typeof(CheckBox));
            style.Setters.Add(new Setter(CheckBox.FontSizeProperty, 15.0));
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
            checkMark.SetValue(ShapePath.DataProperty, Geometry.Parse("M20 6 9 17l-5-5"));
            checkMark.SetValue(ShapePath.StrokeProperty, Brushes.White);
            checkMark.SetValue(ShapePath.StrokeThicknessProperty, 2.2);
            checkMark.SetValue(ShapePath.WidthProperty, 10.0);
            checkMark.SetValue(ShapePath.HeightProperty, 10.0);
            checkMark.SetValue(ShapePath.StretchProperty, Stretch.Uniform);
            checkMark.SetValue(ShapePath.VisibilityProperty, Visibility.Collapsed);
            boxBorder.AppendChild(checkMark);

            grid.AppendChild(boxBorder);

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.MarginProperty, new Thickness(32, 0, 0, 0));
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(TextElement.ForegroundProperty, BrushTextPrimary);
            grid.AppendChild(content);

            template.VisualTree = grid;

            Trigger chkTrigger = new Trigger { Property = CheckBox.IsCheckedProperty, Value = true };
            chkTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushAccentFill, "boxBorder"));
            chkTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "boxBorder"));
            chkTrigger.Setters.Add(new Setter(ShapePath.VisibilityProperty, Visibility.Visible, "checkMark"));
            template.Triggers.Add(chkTrigger);

            Trigger hovTrigger = new Trigger { Property = CheckBox.IsMouseOverProperty, Value = true };
            hovTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "boxBorder"));
            template.Triggers.Add(hovTrigger);

            style.Setters.Add(new Setter(CheckBox.TemplateProperty, template));
            return style;
        }

        private static Style BuildModernTextBoxStyle()
        {
            Style style = new Style(typeof(TextBox));
            style.Setters.Add(new Setter(TextBox.FontSizeProperty, 14.0));
            style.Setters.Add(new Setter(TextBox.FontFamilyProperty, FontText));
            style.Setters.Add(new Setter(TextBox.ForegroundProperty, BrushTextPrimary));
            style.Setters.Add(new Setter(TextBox.CaretBrushProperty, BrushAccent));
            style.Setters.Add(new Setter(TextBox.PaddingProperty, new Thickness(8, 5, 8, 5)));

            ControlTemplate template = new ControlTemplate(typeof(TextBox));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "txtBorder");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            border.SetValue(Border.BackgroundProperty, IsDarkMode ? BrushFill : BrushBackground);
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));

            FrameworkElementFactory scroll = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost");
            scroll.SetValue(ScrollViewer.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(scroll);

            template.VisualTree = border;

            Trigger focusTrigger = new Trigger { Property = TextBox.IsFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushAccent, "txtBorder"));
            template.Triggers.Add(focusTrigger);

            Trigger hoverTrigger = new Trigger { Property = TextBox.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushBorderHover, "txtBorder"));
            template.Triggers.Add(hoverTrigger);

            style.Setters.Add(new Setter(TextBox.TemplateProperty, template));
            return style;
        }

        public static Button CreatePrimaryButton(string text)
        {
            Button b = new Button { Content = text, Style = PrimaryButtonStyle }; SetupMotion.Press(b); return b;
        }

        public static Button CreateSecondaryButton(string text)
        {
            Button b = new Button { Content = text, Style = SecondaryButtonStyle }; SetupMotion.Press(b); return b;
        }

        public static Button CreateDangerButton(string text)
        {
            Button b = new Button { Content = text, Style = DangerButtonStyle }; SetupMotion.Press(b); return b;
        }

        public static CheckBox CreateCheckBox(string text, bool isChecked = false)
        {
            CheckBox b = new CheckBox { Content = text, IsChecked = isChecked, Style = ModernCheckBoxStyle }; SetupMotion.Press(b); return b;
        }

        public static TextBox CreateTextBox(string text = "")
        {
            return new TextBox { Text = text, Style = ModernTextBoxStyle };
        }

        public static Border CreateGroup()
        {
            // Inset grouped list surface, same as the app.
            return new Border
            {
                Background = BrushSurface,
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(0),
                ClipToBounds = true
            };
        }

        public static Border PadRow(UIElement row, double vertical)
        {
            return new Border
            {
                Padding = new Thickness(16, vertical, 16, vertical),
                Child = row
            };
        }

        public static Border CreateHairline()
        {
            return new Border
            {
                Height = 1,
                Background = BrushSeparator,
                Margin = new Thickness(16, 0, 0, 0)
            };
        }

        public static TextBlock CreateSectionLabel(string text)
        {
            return new TextBlock
            {
                Text = text.ToUpperInvariant(),
                FontSize = 13,
                FontWeight = FontWeights.Regular,
                Foreground = BrushTextSecondary,
                Margin = new Thickness(16, 0, 0, 7)
            };
        }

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

        public static Border CreateFloatingBar()
        {
            // Liquid glass, cheap: translucent fill, specular top
            // edge, layered static shadow. No backdrop blur, no
            // DropShadowEffect re-rendering on every press.
            return new LiquidGlassBorder
            {
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(10, 8, 10, 8)
            };
        }

        public static void ApplyToWindow(Window win)
        {
            win.Background = BrushBackground;
            win.Foreground = BrushTextPrimary;
            win.FontFamily = FontText;
            win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            win.ResizeMode = ResizeMode.NoResize;
            win.WindowStyle = WindowStyle.SingleBorderWindow;

            win.SourceInitialized += (s, e) => ApplyChrome(win);

            UserPreferenceChangedEventHandler onPref = delegate
            {
                win.Dispatcher.BeginInvoke((Action)delegate
                {
                    RefreshTheme();
                    ApplyChrome(win);
                });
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
            // Esc is handled by SetupWindow, which knows whether an
            // install is running and must not be interrupted.
        }

        private static void ApplyChrome(Window win)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(win).Handle;
                if (hwnd == IntPtr.Zero) return;
                int dark = IsDarkMode ? 1 : 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int round = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
                int caption = ColorBackground.R | (ColorBackground.G << 8) | (ColorBackground.B << 16);
                DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int));
                DwmSetWindowAttribute(hwnd, 34, ref caption, sizeof(int));
            }
            catch { }
        }
    }

    // Same cheap liquid glass as the app: translucent fill,
    // specular top edge, layered static shadow, plain rounded
    // rects in OnRender. No blur, no effects.
    public class LiquidGlassBorder : Border
    {
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 0 || h <= 0) return;
            double r = CornerRadius.TopLeft;
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(10, 0, 0, 0)),
                null, new Rect(0, 10, w, h), r, r);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(14, 0, 0, 0)),
                null, new Rect(0, 5, w, h), r, r);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(18, 0, 0, 0)),
                null, new Rect(0, 2, w, h), r, r);
            dc.DrawRoundedRectangle(SetupTheme.BrushFloating,
                null, new Rect(0, 0, w, h), r, r);
            dc.DrawRoundedRectangle(null, new Pen(SetupTheme.BrushGlassEdge, 1),
                new Rect(0.5, 0.5, w - 1, h - 1), r, r);
            double inset = Math.Min(r + 6, w / 3);
            dc.DrawLine(new Pen(SetupTheme.BrushGlassSpecular, 1),
                new Point(inset, 1), new Point(w - inset, 1));
        }
    }

    public class SetupWindow : Window
    {
        [DllImport("shell32.dll")]
        static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);
        private const int SHCNE_ASSOCCHANGED = 0x08000000;
        private const int SHCNF_IDLIST = 0;

        private const string AppName = "Veqlo Quick";
        private const string PackageName = "Veqlo.Quick";
        private const string Version = "1.3.0";
        private const string Publisher = "Veqlo";

        private bool isUninstall = false;
        private string targetInstallPath;
        private bool registerModern = true;
        private bool registerClassic = true;
        private string installWarning = null;
        private enum SetupState { Welcome, Working, Completed, Error }
        private SetupState state = SetupState.Welcome;

        private Grid rootGrid;
        private StackPanel contentStack;
        private Button btnPrimary;
        private Button btnSecondary;

        private TextBox txtInstallDir;
        private CheckBox chkWin11;
        private CheckBox chkClassic;

        private TextBlock statusBlock;
        private ProgressBar progressBar;

        public SetupWindow(bool uninstall)
        {
            this.isUninstall = uninstall;
            this.Title = (isUninstall ? "Uninstall " : "Install ") + AppName;
            this.Width = 500;
            this.Height = 560;
            SetupTheme.ApplyToWindow(this);

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            targetInstallPath = System.IO.Path.Combine(localAppData, @"Programs\Veqlo Quick");
            if (isUninstall)
            {
                targetInstallPath = DetectInstalledPath(targetInstallPath);
            }

            BuildLayout();
            if (isUninstall) ShowUninstallWelcome();
            else ShowInstallWelcome();
            Loaded += delegate { SetupMotion.Materialize((FrameworkElement)Content); };
            Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                // Closing mid-install kills the background thread
                // halfway through copying files and writing the
                // registry. Refuse until it finishes.
                if (state == SetupState.Working) e.Cancel = true;
            };
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape && state != SetupState.Working) Close();
            };
        }

        private string DetectInstalledPath(string fallback)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall\VeqloQuick"))
                {
                    if (key != null)
                    {
                        string location = key.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(location) &&
                            System.IO.Directory.Exists(location))
                            return location;
                    }
                }
            }
            catch { }

            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                if (System.IO.File.Exists(System.IO.Path.Combine(exeDir, "VeqloQuick.exe")))
                    return exeDir;
            }
            catch { }

            return fallback;
        }

        private void BuildLayout()
        {
            rootGrid = new Grid { Margin = new Thickness(20, 22, 20, 16) };
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Content
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer buttons

            // --- HEADER ---
            Grid headerGrid = new Grid { Margin = new Thickness(4, 0, 4, 20) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };

            TextBlock title = new TextBlock
            {
                Text = isUninstall ? "Uninstall Veqlo Quick" : "Install Veqlo Quick",
                FontSize = 28,
                FontWeight = FontWeights.SemiBold,
                FontFamily = SetupTheme.FontDisplay,
                Foreground = SetupTheme.BrushTextPrimary,
                Margin = new Thickness(0, 0, 10, 0)
            };
            titleRow.Children.Add(title);

            titleStack.Children.Add(titleRow);

            TextBlock sub = new TextBlock
            {
                Text = isUninstall
                    ? "Remove the Explorer menu and the app files."
                    : "Right-click an image to convert, compress, resize or inspect it.",
                FontSize = 15,
                Foreground = SetupTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 16, 0)
            };
            titleStack.Children.Add(sub);
            Grid.SetColumn(titleStack, 0);
            headerGrid.Children.Add(titleStack);


            Grid.SetRow(headerGrid, 0);
            rootGrid.Children.Add(headerGrid);

            // --- CONTENT AREA ---
            contentStack = new StackPanel();
            Grid.SetRow(contentStack, 1);
            rootGrid.Children.Add(contentStack);

            // --- FOOTER: floating capsule bar ---
            Border floatingBar = SetupTheme.CreateFloatingBar();
            floatingBar.Margin = new Thickness(0, 16, 0, 0);
            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel brandStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            brandStack.Children.Add(new TextBlock
            {
                Text = "Veqlo · ",
                FontSize = 12,
                Foreground = SetupTheme.BrushTextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            });
            Button brandLink = SetupTheme.CreateSecondaryButton("veqlo.me");
            brandLink.FontSize = 12;
            brandLink.FontWeight = FontWeights.Medium;
            brandLink.Foreground = SetupTheme.BrushAccent;
            brandLink.MinWidth = 0;
            brandLink.Height = 32;
            brandLink.Padding = new Thickness(8, 0, 8, 0);
            brandLink.ToolTip = "Open veqlo.me in your browser";
            brandLink.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(
                brandLink, "Open veqlo.me in your browser");
            brandLink.Click += delegate
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://veqlo.me")
                    { UseShellExecute = true });
                }
                catch { }
            };
            brandStack.Children.Add(brandLink);
            Grid.SetColumn(brandStack, 0);
            footerGrid.Children.Add(brandStack);

            StackPanel footerRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            btnSecondary = SetupTheme.CreateSecondaryButton("Cancel");
            btnSecondary.Margin = new Thickness(0, 0, 8, 0);
            btnSecondary.Click += (s, e) => this.Close();
            footerRow.Children.Add(btnSecondary);

            btnPrimary = isUninstall ? SetupTheme.CreateDangerButton("Uninstall") : SetupTheme.CreatePrimaryButton("Install");
            btnPrimary.MinWidth = 112;
            btnPrimary.Click += (s, e) => OnPrimaryClick();
            footerRow.Children.Add(btnPrimary);

            Grid.SetColumn(footerRow, 2);
            footerGrid.Children.Add(footerRow);
            floatingBar.Child = footerGrid;
            Grid.SetRow(floatingBar, 2);
            rootGrid.Children.Add(floatingBar);

            this.Content = rootGrid;
        }

        private void ShowInstallWelcome()
        {
            contentStack.Children.Clear();

            TextBlock intro = new TextBlock
            {
                Text = "Veqlo Quick adds a small menu to File Explorer. No account, no ads, " +
                       "no tracking, no background process — your images never leave this " +
                       "computer. Simple software is a right.",
                FontSize = 15,
                Foreground = SetupTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(16, 0, 16, 22)
            };
            contentStack.Children.Add(intro);

            contentStack.Children.Add(SetupTheme.CreateSectionLabel("Location"));
            Border locationGroup = SetupTheme.CreateGroup();
            Grid pathGrid = new Grid();
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            txtInstallDir = SetupTheme.CreateTextBox(targetInstallPath);
            txtInstallDir.Height = 36;
            txtInstallDir.VerticalContentAlignment = VerticalAlignment.Center;
            Grid.SetColumn(txtInstallDir, 0);
            pathGrid.Children.Add(txtInstallDir);

            Button btnBrowse = SetupTheme.CreateSecondaryButton("Change…");
            btnBrowse.Margin = new Thickness(10, 0, 0, 0);
            btnBrowse.Click += (s, e) =>
            {
                string picked = SetupFolderPicker.PickFolder(this, "Choose where to install Veqlo Quick");
                if (!string.IsNullOrEmpty(picked))
                {
                    txtInstallDir.Text = System.IO.Path.GetFileName(picked.TrimEnd('\\'))
                        .Equals("Veqlo Quick", StringComparison.OrdinalIgnoreCase)
                        ? picked
                        : System.IO.Path.Combine(picked, "Veqlo Quick");
                }
            };
            Grid.SetColumn(btnBrowse, 1);
            pathGrid.Children.Add(btnBrowse);
            locationGroup.Child = SetupTheme.PadRow(pathGrid, 12);
            contentStack.Children.Add(locationGroup);

            StackPanel optionsSection = new StackPanel { Margin = new Thickness(0, 22, 0, 0) };
            optionsSection.Children.Add(SetupTheme.CreateSectionLabel("Explorer menu"));
            Border optionsGroup = SetupTheme.CreateGroup();
            StackPanel optionRows = new StackPanel();

            chkWin11 = SetupTheme.CreateCheckBox("Modern Windows 11 menu", true);
            optionRows.Children.Add(SetupTheme.PadRow(chkWin11, 12));
            optionRows.Children.Add(SetupTheme.CreateHairline());

            chkClassic = SetupTheme.CreateCheckBox("Classic menu (Windows 10 and “Show more options”)", true);
            optionRows.Children.Add(SetupTheme.PadRow(chkClassic, 12));

            optionsGroup.Child = optionRows;
            optionsSection.Children.Add(optionsGroup);
            contentStack.Children.Add(optionsSection);

            TextBlock note = new TextBlock
            {
                Text = "Both can stay on. The modern menu appears at the top level on Windows 11; " +
                       "the classic one is the fallback.",
                FontSize = 12,
                Foreground = SetupTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(16, 8, 16, 0)
            };
            contentStack.Children.Add(note);

            btnPrimary.Content = "Install";
            btnPrimary.IsEnabled = true;
            btnSecondary.Content = "Cancel";
            btnSecondary.IsEnabled = true;
            btnSecondary.Visibility = Visibility.Visible;
        }

        private void ShowUninstallWelcome()
        {
            contentStack.Children.Clear();

            Border warnGroup = SetupTheme.CreateGroup();
            StackPanel warnStack = new StackPanel();
            warnStack.Children.Add(new TextBlock
            {
                Text = "This removes the Explorer menu entries and the app files from this computer.",
                FontSize = 14,
                Foreground = SetupTheme.BrushTextPrimary,
                TextWrapping = TextWrapping.Wrap
            });
            warnStack.Children.Add(new TextBlock
            {
                Text = "Your image files will not be modified or deleted.",
                FontSize = 15,
                Foreground = SetupTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            });
            warnGroup.Child = SetupTheme.PadRow(warnStack, 16);
            contentStack.Children.Add(warnGroup);

            btnPrimary.Content = "Uninstall";
            btnPrimary.IsEnabled = true;
            btnSecondary.Content = "Cancel";
            btnSecondary.IsEnabled = true;
            btnSecondary.Visibility = Visibility.Visible;
        }

        private void ShowProgressState(string initialMsg)
        {
            contentStack.Children.Clear();

            StackPanel procStack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 40, 0, 0)
            };

            statusBlock = new TextBlock
            {
                Text = initialMsg,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = SetupTheme.BrushTextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 18)
            };
            procStack.Children.Add(statusBlock);

            progressBar = new ProgressBar
            {
                IsIndeterminate = true,
                Width = 340,
                Height = 6,
                BorderThickness = new Thickness(0),
                Background = SetupTheme.BrushFill,
                Foreground = SetupTheme.BrushAccentFill,
                Margin = new Thickness(0, 0, 0, 12)
            };
            procStack.Children.Add(progressBar);

            TextBlock sub = new TextBlock
            {
                Text = "Please wait while Windows updates shell associations...",
                FontSize = 11,
                Foreground = SetupTheme.BrushTextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            procStack.Children.Add(sub);

            contentStack.Children.Add(procStack);

            btnPrimary.IsEnabled = false;
            btnSecondary.IsEnabled = false;
        }

        private void ShowCompletedState()
        {
            contentStack.Children.Clear();

            StackPanel compStack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 20, 0, 0)
            };

            Border iconCircle = new Border
            {
                Width = 64,
                Height = 64,
                CornerRadius = new CornerRadius(32),
                Background = new SolidColorBrush(Color.FromArgb(35, 16, 185, 129)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14)
            };
            ShapePath checkPath = new ShapePath
            {
                Data = Geometry.Parse("M20 6 9 17l-5-5"),
                Stroke = SetupTheme.BrushSuccess,
                StrokeThickness = 2.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 26,
                Height = 26,
                Stretch = Stretch.Uniform
            };
            iconCircle.Child = checkPath;
            compStack.Children.Add(iconCircle);

            TextBlock title = new TextBlock
            {
                Text = isUninstall ? "Veqlo Quick uninstalled" : "You are all set",
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                FontFamily = SetupTheme.FontDisplay,
                Foreground = SetupTheme.BrushTextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };
            compStack.Children.Add(title);

            TextBlock desc = new TextBlock
            {
                Text = isUninstall ?
                    "All context-menu associations and application files have been safely removed." :
                    "Right-click any image file in File Explorer and choose Veqlo Quick to Convert, Compress, Resize or Inspect details." +
                    (string.IsNullOrEmpty(installWarning) ? "" : "\n\nNote: " + installWarning),
                FontSize = 15,
                Foreground = SetupTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                MaxWidth = 400
            };
            compStack.Children.Add(desc);

            contentStack.Children.Add(compStack);

            state = SetupState.Completed;
            btnPrimary.Content = "Finish";
            btnPrimary.IsEnabled = true;

            btnSecondary.Visibility = Visibility.Collapsed;
        }

        private void ShowErrorState(string msg)
        {
            contentStack.Children.Clear();

            StackPanel errStack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 20, 0, 0)
            };

            Border iconCircle = new Border
            {
                Width = 64,
                Height = 64,
                CornerRadius = new CornerRadius(32),
                Background = new SolidColorBrush(Color.FromArgb(35, 239, 68, 68)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14)
            };
            ShapePath xPath = new ShapePath
            {
                Data = Geometry.Parse("M18 6 6 18M6 6l12 12"),
                Stroke = SetupTheme.BrushError,
                StrokeThickness = 2.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 24,
                Height = 24,
                Stretch = Stretch.Uniform
            };
            iconCircle.Child = xPath;
            errStack.Children.Add(iconCircle);

            TextBlock title = new TextBlock
            {
                Text = isUninstall ? "Uninstallation Failed" : "Installation Failed",
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Foreground = SetupTheme.BrushTextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };
            errStack.Children.Add(title);

            TextBlock desc = new TextBlock
            {
                Text = msg,
                FontSize = 12,
                Foreground = SetupTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                MaxWidth = 440
            };
            errStack.Children.Add(desc);

            contentStack.Children.Add(errStack);

            state = SetupState.Error;
            btnPrimary.Content = "Close";
            btnPrimary.IsEnabled = true;

            btnSecondary.Visibility = Visibility.Collapsed;
        }

        private void OnPrimaryClick()
        {
            if (state == SetupState.Completed || state == SetupState.Error)
            {
                this.Close();
                return;
            }
            if (state == SetupState.Working) return;

            if (!isUninstall)
            {
                if (txtInstallDir != null)
                    targetInstallPath = Environment.ExpandEnvironmentVariables(txtInstallDir.Text.Trim());

                if (string.IsNullOrEmpty(targetInstallPath) ||
                    System.IO.Path.GetPathRoot(targetInstallPath) == targetInstallPath)
                {
                    MessageBox.Show(this,
                        "Choose a folder to install Veqlo Quick into.",
                        "Veqlo Quick Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                registerModern = chkWin11 == null || chkWin11.IsChecked == true;
                registerClassic = chkClassic == null || chkClassic.IsChecked == true;
                if (!registerModern && !registerClassic)
                {
                    MessageBox.Show(this,
                        "Choose at least one Explorer integration, otherwise Veqlo Quick will not appear in the right-click menu.",
                        "Veqlo Quick Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            state = SetupState.Working;
            installWarning = null;
            ShowProgressState(isUninstall ? "Removing Veqlo Quick..." : "Installing Veqlo Quick...");

            ThreadPool.QueueUserWorkItem((stateObj) =>
            {
                try
                {
                    if (isUninstall) ExecuteUninstall();
                    else ExecuteInstall();

                    this.Dispatcher.Invoke((Action)delegate { ShowCompletedState(); });
                }
                catch (Exception ex)
                {
                    this.Dispatcher.Invoke((Action)delegate { ShowErrorState(ex.Message); });
                }
            });
        }

        public bool ExecuteSilentUninstall()
        {
            try { ExecuteUninstall(); return true; }
            catch { return false; }
        }

        public bool ExecuteSilentInstall()
        {
            try { ExecuteInstall(); return true; }
            catch { return false; }
        }

        private void UpdateStatus(string msg)
        {
            try
            {
                if (this.Dispatcher != null && !this.Dispatcher.HasShutdownStarted)
                {
                    this.Dispatcher.Invoke((Action)delegate
                    {
                        if (statusBlock != null) statusBlock.Text = msg;
                    });
                }
            }
            catch { }
        }

        private void ExecuteInstall()
        {
            StopRunningInstances();

            UpdateStatus("Creating installation directory...");
            Directory.CreateDirectory(targetInstallPath);
            string assetsDir = System.IO.Path.Combine(targetInstallPath, "Assets");
            Directory.CreateDirectory(assetsDir);

            UpdateStatus("Extracting binaries and tools...");
            DeployPayload(targetInstallPath);

            if (!File.Exists(System.IO.Path.Combine(targetInstallPath, "VeqloQuick.exe")))
                throw new InvalidOperationException(
                    "The installation package is incomplete (VeqloQuick.exe is missing). Download Veqlo Quick again from veqlo.me.");

            // Copy self as uninstaller
            string currentExe = Process.GetCurrentProcess().MainModule.FileName;
            string uninstaller = System.IO.Path.Combine(targetInstallPath, "VeqloQuickSetup.exe");
            if (!currentExe.Equals(uninstaller, StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(currentExe, uninstaller, true);
            }

            if (registerModern)
            {
                UpdateStatus("Registering Windows 11 context menu...");
                string manifestPath = System.IO.Path.Combine(targetInstallPath, "AppxManifest.xml");
                string sparseError = null;
                if (File.Exists(manifestPath))
                {
                    string script = string.Format(
                        "$ErrorActionPreference = 'Stop'; " +
                        "$pkg = Get-AppxPackage -Name '{0}' -ErrorAction SilentlyContinue; " +
                        "if ($pkg) {{ Remove-AppxPackage -Package $pkg.PackageFullName }}; " +
                        "Add-AppxPackage -Register '{1}' -ExternalLocation '{2}'",
                        PackageName,
                        manifestPath.Replace("'", "''"),
                        targetInstallPath.Replace("'", "''"));
                    RunPowerShell(script, out sparseError);
                }
                else
                {
                    sparseError = "AppxManifest.xml is missing from the package.";
                }

                if (!string.IsNullOrEmpty(sparseError))
                {
                    if (!registerClassic)
                    {
                        throw new InvalidOperationException(
                            "Windows could not register the modern context menu. " +
                            "This usually needs Developer Mode or sideloading enabled in Windows Settings. " +
                            "Details: " + sparseError);
                    }
                    installWarning = "The modern Windows 11 menu could not be registered " +
                        "(it may need Developer Mode enabled), so Veqlo Quick was added to the classic " +
                        "right-click menu instead: right-click an image and choose \"Show more options\".";
                }
            }

            if (registerClassic)
            {
                UpdateStatus("Registering classic Explorer context menu...");
                string appExe = System.IO.Path.Combine(targetInstallPath, "VeqloQuick.exe");
                RegisterClassicMenu(targetInstallPath, appExe);
            }

            UpdateStatus("Registering Windows Uninstaller...");
            RegisterUninstallKey(targetInstallPath, uninstaller);

            UpdateStatus("Refreshing Windows Shell...");
            SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            Thread.Sleep(400);
        }

        private void StopRunningInstances()
        {
            UpdateStatus("Stopping running instances...");
            foreach (Process proc in Process.GetProcessesByName("VeqloQuick"))
            {
                try
                {
                    proc.Kill();
                    proc.WaitForExit(1500);
                }
                catch { }
                finally { proc.Dispose(); }
            }
        }

        // Runs a PowerShell script via -EncodedCommand so paths with spaces or
        // quotes cannot break (or inject into) the command. Returns false and
        // a short error message when PowerShell reports failure.
        private bool RunPowerShell(string script, out string error)
        {
            error = null;
            try
            {
                string encoded = Convert.ToBase64String(
                    System.Text.Encoding.Unicode.GetBytes(script));
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (Process proc = Process.Start(psi))
                {
                    string stderr = proc.StandardError.ReadToEnd();
                    proc.StandardOutput.ReadToEnd();
                    if (!proc.WaitForExit(60000))
                    {
                        try { proc.Kill(); } catch { }
                        error = "PowerShell timed out.";
                        return false;
                    }
                    if (proc.ExitCode != 0)
                    {
                        error = string.IsNullOrEmpty(stderr)
                            ? "PowerShell exited with code " + proc.ExitCode + "."
                            : TrimError(stderr);
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string TrimError(string text)
        {
            string trimmed = text.Trim();
            if (trimmed.Length > 300) trimmed = trimmed.Substring(0, 300) + "…";
            return trimmed;
        }

        private void ExecuteUninstall()
        {
            // Safety: never recursively delete a drive root or a folder that
            // does not look like a Veqlo Quick installation.
            string root = System.IO.Path.GetPathRoot(targetInstallPath);
            bool looksLikeInstall =
                File.Exists(System.IO.Path.Combine(targetInstallPath, "VeqloQuick.exe")) ||
                File.Exists(System.IO.Path.Combine(targetInstallPath, "VeqloQuickSetup.exe")) ||
                !Directory.Exists(targetInstallPath);
            if (string.IsNullOrEmpty(targetInstallPath) ||
                targetInstallPath.TrimEnd('\\').Equals(root.TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase) ||
                !looksLikeInstall)
            {
                throw new InvalidOperationException(
                    "Could not find the Veqlo Quick installation folder, so nothing was deleted. " +
                    "Looked in: " + targetInstallPath);
            }

            StopRunningInstances();

            UpdateStatus("Unregistering modern package...");
            string script = string.Format(
                "$pkg = Get-AppxPackage -Name '{0}' -ErrorAction SilentlyContinue; " +
                "if ($pkg) {{ Remove-AppxPackage -Package $pkg.PackageFullName }}",
                PackageName);
            string psError;
            RunPowerShell(script, out psError);

            UpdateStatus("Removing registry keys...");
            UnregisterClassicMenu();

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall", true))
            {
                if (key != null) key.DeleteSubKeyTree("VeqloQuick", false);
            }

            UpdateStatus("Cleaning up files...");
            if (Directory.Exists(targetInstallPath))
            {
                try
                {
                    Directory.Delete(targetInstallPath, true);
                }
                catch
                {
                    // The uninstaller itself lives in that folder, so a small
                    // helper finishes the job after we exit. Bounded retries.
                    string cleanupBat = System.IO.Path.Combine(
                        System.IO.Path.GetTempPath(),
                        "veqlo_cleanup_" + Guid.NewGuid().ToString("N") + ".bat");
                    string escapedPath = targetInstallPath.Replace("%", "%%");
                    string batContent = string.Format(
                        "@echo off\r\n" +
                        "set /a tries=0\r\n" +
                        ":retry\r\n" +
                        "timeout /t 2 /nobreak > nul\r\n" +
                        "rd /s /q \"{0}\" 2>nul\r\n" +
                        "if not exist \"{0}\" goto done\r\n" +
                        "set /a tries+=1\r\n" +
                        "if %tries% LSS 30 goto retry\r\n" +
                        ":done\r\n" +
                        "del \"%~f0\"\r\n", escapedPath);
                    File.WriteAllText(cleanupBat, batContent);
                    Process.Start(new ProcessStartInfo("cmd.exe",
                        string.Format("/c \"{0}\"", cleanupBat))
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false
                    });
                }
            }

            UpdateStatus("Refreshing Windows Shell...");
            SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            Thread.Sleep(300);
        }

        private void DeployPayload(string destDir)
        {
            // 1. Embedded payload (the normal case for the standalone setup).
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream resStream = asm.GetManifestResourceStream("VeqloQuickPayload"))
            {
                if (resStream != null)
                {
                    string destFull = System.IO.Path.GetFullPath(destDir)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar) +
                        System.IO.Path.DirectorySeparatorChar;
                    using (ZipArchive zip = new ZipArchive(resStream))
                    {
                        foreach (ZipArchiveEntry entry in zip.Entries)
                        {
                            if (string.IsNullOrEmpty(entry.Name)) continue; // folder
                            string destPath = System.IO.Path.GetFullPath(
                                System.IO.Path.Combine(destDir, entry.FullName));
                            // Never write outside the install folder.
                            if (!destPath.StartsWith(destFull, StringComparison.OrdinalIgnoreCase))
                                continue;
                            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destPath));
                            // Overwrite: reinstalling/upgrading must work.
                            entry.ExtractToFile(destPath, true);
                        }
                    }
                    return;
                }
            }

            // 2. Fallback: adjacent package folder (developer builds).
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string pkgDir = System.IO.Path.Combine(baseDir, "package");
            if (!Directory.Exists(pkgDir))
            {
                DirectoryInfo parent = Directory.GetParent(baseDir.TrimEnd('\\'));
                if (parent != null)
                    pkgDir = System.IO.Path.Combine(parent.FullName, "package");
            }
            if (!Directory.Exists(pkgDir))
                throw new InvalidOperationException(
                    "Could not find the Veqlo Quick package files to install.");

            string[] files = new string[]
            {
                "VeqloQuick.exe", "VeqloQuickShell.dll", "AppxManifest.xml",
                "cwebp.exe", "dwebp.exe"
            };
            foreach (string f in files)
            {
                string source = System.IO.Path.Combine(pkgDir, f);
                if (File.Exists(source))
                    File.Copy(source, System.IO.Path.Combine(destDir, f), true);
            }

            string srcAssets = System.IO.Path.Combine(pkgDir, "Assets");
            string dstAssets = System.IO.Path.Combine(destDir, "Assets");
            if (Directory.Exists(srcAssets))
            {
                Directory.CreateDirectory(dstAssets);
                foreach (string f in Directory.GetFiles(srcAssets))
                {
                    File.Copy(f, System.IO.Path.Combine(dstAssets,
                        System.IO.Path.GetFileName(f)), true);
                }
            }
        }

        private void RegisterClassicMenu(string targetDir, string appExe)
        {
            try
            {
                string[] assocs = new string[]
                {
                    // "image" covers jpg/png/bmp/tiff via PerceivedType;
                    // registering every extension too duplicates the entry.
                    @"Software\Classes\SystemFileAssociations\image\shell\VeqloQuick",
                    @"Software\Classes\SystemFileAssociations\.webp\shell\VeqloQuick",
                    @"Software\Classes\SystemFileAssociations\.ico\shell\VeqloQuick",
                    @"Software\Classes\SystemFileAssociations\.gif\shell\VeqloQuick",
                    @"Software\Classes\SystemFileAssociations\.jfif\shell\VeqloQuick",
                    @"Software\Classes\SystemFileAssociations\.heic\shell\VeqloQuick",
                    @"Software\Classes\SystemFileAssociations\.heif\shell\VeqloQuick",
                    @"Software\Classes\SystemFileAssociations\.avif\shell\VeqloQuick"
                };

                foreach (string assoc in assocs)
                {
                    using (RegistryKey root = Registry.CurrentUser.CreateSubKey(assoc))
                    {
                        if (root == null) continue;
                        root.SetValue("MUIVerb", "Veqlo Quick");
                        root.SetValue("SubCommands", "");
                        root.SetValue("Icon", string.Format("\"{0}\",0", appExe));

                        using (RegistryKey shell = root.CreateSubKey("Shell"))
                        {
                            using (RegistryKey k1 = shell.CreateSubKey("1_Convert"))
                            {
                                k1.SetValue("MUIVerb", "Convert");
                                using (RegistryKey c = k1.CreateSubKey("command"))
                                {
                                    k1.SetValue("MultiSelectModel", "Player");
                                    c.SetValue("", string.Format("\"{0}\" convert %*", appExe));
                                }
                            }
                            using (RegistryKey k2 = shell.CreateSubKey("2_Compress"))
                            {
                                k2.SetValue("MUIVerb", "Compress");
                                using (RegistryKey c = k2.CreateSubKey("command"))
                                {
                                    k2.SetValue("MultiSelectModel", "Player");
                                    c.SetValue("", string.Format("\"{0}\" compress %*", appExe));
                                }
                            }
                            using (RegistryKey k3 = shell.CreateSubKey("3_Resize"))
                            {
                                k3.SetValue("MUIVerb", "Resize");
                                using (RegistryKey c = k3.CreateSubKey("command"))
                                {
                                    k3.SetValue("MultiSelectModel", "Player");
                                    c.SetValue("", string.Format("\"{0}\" resize %*", appExe));
                                }
                            }
                            using (RegistryKey k4 = shell.CreateSubKey("4_Inspect"))
                            {
                                k4.SetValue("MUIVerb", "Inspect details");
                                using (RegistryKey c = k4.CreateSubKey("command"))
                                {
                                    k4.SetValue("MultiSelectModel", "Player");
                                    c.SetValue("", string.Format("\"{0}\" inspect %*", appExe));
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void UnregisterClassicMenu()
        {
            try
            {
                string[] assocs = new string[]
                {
                    @"Software\Classes\SystemFileAssociations\image\shell",
                    @"Software\Classes\SystemFileAssociations\.jpg\shell",
                    @"Software\Classes\SystemFileAssociations\.jpeg\shell",
                    @"Software\Classes\SystemFileAssociations\.png\shell",
                    @"Software\Classes\SystemFileAssociations\.webp\shell",
                    @"Software\Classes\SystemFileAssociations\.bmp\shell",
                    @"Software\Classes\SystemFileAssociations\.tif\shell",
                    @"Software\Classes\SystemFileAssociations\.tiff\shell",
                    @"Software\Classes\SystemFileAssociations\.ico\shell",
                    @"Software\Classes\SystemFileAssociations\.gif\shell",
                    @"Software\Classes\SystemFileAssociations\.jfif\shell",
                    @"Software\Classes\SystemFileAssociations\.heic\shell",
                    @"Software\Classes\SystemFileAssociations\.heif\shell",
                    @"Software\Classes\SystemFileAssociations\.avif\shell"
                };

                foreach (string assoc in assocs)
                {
                    using (RegistryKey shell = Registry.CurrentUser.OpenSubKey(assoc, true))
                    {
                        if (shell != null) shell.DeleteSubKeyTree("VeqloQuick", false);
                    }
                }
            }
            catch { }
        }

        private void RegisterUninstallKey(string installDir, string uninstallerPath)
        {
            using (RegistryKey uninstallRoot = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\VeqloQuick"))
            {
                if (uninstallRoot != null)
                {
                    uninstallRoot.SetValue("DisplayName", AppName);
                    uninstallRoot.SetValue("DisplayVersion", Version);
                    uninstallRoot.SetValue("Publisher", Publisher);
                    uninstallRoot.SetValue("InstallLocation", installDir);
                    uninstallRoot.SetValue("UninstallString", string.Format("\"{0}\" --uninstall", uninstallerPath));
                    uninstallRoot.SetValue("DisplayIcon", string.Format("\"{0}\",0", System.IO.Path.Combine(installDir, "VeqloQuick.exe")));
                    uninstallRoot.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    uninstallRoot.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    uninstallRoot.SetValue("URLInfoAbout", "https://veqlo.me");
                    uninstallRoot.SetValue("HelpLink", "https://veqlo.me");
                    uninstallRoot.SetValue("EstimatedSize",
                        EstimateInstalledSizeKb(installDir), RegistryValueKind.DWord);
                }
            }
        }

        private static int EstimateInstalledSizeKb(string installDir)
        {
            try
            {
                long total = 0;
                foreach (string file in Directory.GetFiles(installDir, "*",
                    SearchOption.AllDirectories))
                {
                    total += new FileInfo(file).Length;
                }
                return (int)Math.Max(1, total / 1024);
            }
            catch { return 2500; }
        }

    }


    // Modern Windows folder picker (IFileOpenDialog + FOS_PICKFOLDERS).
    public static class SetupFolderPicker
    {
        [ComImport]
        [Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
        private class FileOpenDialogClass { }

        [ComImport]
        [Guid("42F85136-DB7E-439C-85F1-E4075D135FC8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr hwndOwner);
            void SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);
            void SetFileTypeIndex(uint iFileType);
            void GetFileTypeIndex(out uint piFileType);
            void Advise(IntPtr pfde, out uint pdwCookie);
            void Unadvise(uint dwCookie);
            void SetOptions(uint fos);
            void GetOptions(out uint pfos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult(out IShellItem ppsi);
            void AddPlace(IShellItem psi, int fdap);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr pFilter);
            void GetResults(out IntPtr ppenum);
            void GetSelectedItems(out IntPtr ppsai);
        }

        [ComImport]
        [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }

        public static string PickFolder(Window owner, string title)
        {
            IFileOpenDialog dialog = null;
            IShellItem result = null;
            try
            {
                dialog = (IFileOpenDialog)new FileOpenDialogClass();
                dialog.SetOptions(0x00000020 | 0x00000040 | 0x00000800);
                if (!string.IsNullOrEmpty(title)) dialog.SetTitle(title);
                dialog.SetOkButtonLabel("Select folder");
                IntPtr hwnd = owner != null
                    ? new WindowInteropHelper(owner).Handle : IntPtr.Zero;
                if (dialog.Show(hwnd) != 0) return null;
                dialog.GetResult(out result);
                if (result == null) return null;
                string path;
                result.GetDisplayName(0x80058000, out path);
                return path;
            }
            catch { return null; }
            finally
            {
                if (result != null) Marshal.ReleaseComObject(result);
                if (dialog != null) Marshal.ReleaseComObject(dialog);
            }
        }
    }

    public class App : Application
    {
        [STAThread]
        public static int Main(string[] args)
        {
            App app = new App();

            bool isUninstall = false;
            bool isSilent = false;

            foreach (string arg in args)
            {
                if (arg.Equals("--uninstall", StringComparison.OrdinalIgnoreCase) || arg.Equals("-u", StringComparison.OrdinalIgnoreCase))
                {
                    isUninstall = true;
                }
                else if (arg.Equals("--silent", StringComparison.OrdinalIgnoreCase) || arg.Equals("-s", StringComparison.OrdinalIgnoreCase))
                {
                    isSilent = true;
                }
            }

            SetupWindow win;
            try
            {
                win = new SetupWindow(isUninstall);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Veqlo Quick Setup could not start.\n\n" + ex.Message,
                    "Veqlo Quick Setup",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return 1;
            }
            if (isSilent)
            {
                bool ok = isUninstall
                    ? win.ExecuteSilentUninstall()
                    : win.ExecuteSilentInstall();
                return ok ? 0 : 1;
            }

            return app.Run(win);
        }
    }
}
