using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace VeqloQuick
{
    public class ConvertWindow : QuickWindow
    {
        private ImageFormatType _selectedTarget;
        private int _selectedQuality;
        private bool _preserveAlpha;

        // Snapshot read by the background thread.
        private ImageFormatType _batchTarget;
        private int _batchQuality;
        private bool _batchPreserveAlpha;
        private string _batchOutputDir;

        private readonly ImageFormatType[] _formats = new ImageFormatType[]
        {
            ImageFormatType.Png,
            ImageFormatType.Jpeg,
            ImageFormatType.WebP,
            ImageFormatType.Bmp,
            ImageFormatType.Tiff,
            ImageFormatType.Ico
        };

        private List<ToggleButton> _formatCards = new List<ToggleButton>();
        private ModernSliderControl _qualitySlider;
        private TextBlock _qualityLabel;
        private TextBlock _qualityCaption;
        private ToggleButton _alphaSwitch;
        private TextBlock _estimateLabel;

        public ConvertWindow(List<string> files)
            : base(files, "Convert", "Pick a format. The original stays untouched.",
                LucideIcons.Image, "Convert", "Converting")
        {
        }

        protected override void BuildOptions(StackPanel stack)
        {
            // Restore last choices (first build only; drop keeps current ones).
            if (_formatCards.Count == 0 && _qualitySlider == null)
            {
                string savedFormat = UserSettings.GetString("ConvertFormat", "");
                ImageFormatType parsed;
                if (Enum.TryParse(savedFormat, out parsed) && parsed != ImageFormatType.Unknown)
                    _selectedTarget = parsed;
                else if (PrimaryInfo != null && PrimaryInfo.Format == ImageFormatType.Png)
                    _selectedTarget = ImageFormatType.WebP;
                else
                    _selectedTarget = ImageFormatType.Png;

                _selectedQuality = UserSettings.GetInt("ConvertQuality", 90, 30, 100);
                _preserveAlpha = UserSettings.GetBool("ConvertPreserveAlpha", true);
            }

            stack.Children.Add(WpfTheme.CreateSectionLabel("Format"));

            _formatCards.Clear();
            Grid grid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            for (int i = 0; i < 3; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 2) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            }
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int i = 0; i < _formats.Length; i++)
            {
                ToggleButton card = CreateFormatCard(_formats[i]);
                Grid.SetColumn(card, (i % 3) * 2);
                Grid.SetRow(card, (i / 3) * 2);
                grid.Children.Add(card);
                _formatCards.Add(card);
            }
            stack.Children.Add(grid);

            Border optionsCard = WpfTheme.CreateCard();
            StackPanel options = new StackPanel();

            // Quality
            Grid qualityRow = new Grid();
            qualityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            qualityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock qualityTitle = new TextBlock
            {
                Text = "Quality",
                FontSize = WpfTheme.FontSizeBody,
                Foreground = WpfTheme.BrushTextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(qualityTitle, 0);
            qualityRow.Children.Add(qualityTitle);

            _qualityLabel = new TextBlock
            {
                Text = _selectedQuality + "%",
                FontSize = WpfTheme.FontSizeBody,
                FontWeight = FontWeights.SemiBold,
                Foreground = WpfTheme.BrushTextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_qualityLabel, 1);
            qualityRow.Children.Add(_qualityLabel);
            options.Children.Add(qualityRow);

            _qualitySlider = new ModernSliderControl
            {
                Minimum = 30,
                Maximum = 100,
                Value = _selectedQuality,
                Margin = new Thickness(0, 4, 0, 0)
            };
            AutomationProperties.SetName(_qualitySlider, "Quality");
            _qualitySlider.ValueChanged += delegate(object sender, double value)
            {
                _selectedQuality = (int)Math.Round(value);
                _qualityLabel.Text = _selectedQuality + "%";
                RequestSizeEstimate();
            };
            options.Children.Add(_qualitySlider);

            _qualityCaption = WpfTheme.CreateCaption("");
            options.Children.Add(_qualityCaption);

            options.Children.Add(Divider());

            ToggleButton alphaSwitch;
            Grid alphaRow = WpfTheme.CreateSwitchRow(
                "Keep transparency",
                "For formats that support it. Otherwise transparent areas become white.",
                _preserveAlpha, out alphaSwitch);
            _alphaSwitch = alphaSwitch;
            _alphaSwitch.Click += delegate
            {
                _preserveAlpha = _alphaSwitch.IsChecked == true;
                RequestSizeEstimate();
            };
            options.Children.Add(alphaRow);

            options.Children.Add(Divider());
            options.Children.Add(CreateDestinationRow());

            optionsCard.Child = options;
            stack.Children.Add(optionsCard);

            _estimateLabel = new TextBlock
            {
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                Margin = new Thickness(2, 12, 0, 0)
            };
            stack.Children.Add(_estimateLabel);

            UpdateFormatVisuals();
            RequestSizeEstimate();
        }

        private ToggleButton CreateFormatCard(ImageFormatType format)
        {
            StackPanel content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = ImageEngine.GetFormatDisplayName(format),
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = WpfTheme.BrushTextPrimary
            });
            content.Children.Add(new TextBlock
            {
                Text = FormatDescription(format),
                FontSize = WpfTheme.FontSizeSmall,
                Foreground = WpfTheme.BrushTextSecondary,
                Margin = new Thickness(0, 2, 0, 0)
            });

            ToggleButton card = new ToggleButton
            {
                Content = content,
                Style = WpfTheme.SelectableCardStyle,
                Tag = format,
                IsChecked = format == _selectedTarget
            };
            AutomationProperties.SetName(card,
                "Convert to " + ImageEngine.GetFormatDisplayName(format));
            card.Click += delegate
            {
                _selectedTarget = (ImageFormatType)card.Tag;
                UpdateFormatVisuals();
                RequestSizeEstimate();
            };
            return card;
        }

        private static string FormatDescription(ImageFormatType format)
        {
            switch (format)
            {
                case ImageFormatType.Png: return "Lossless · transparency";
                case ImageFormatType.Jpeg: return "Photos · smallest";
                case ImageFormatType.WebP: return "Modern · web-ready";
                case ImageFormatType.Bmp: return "Raw bitmap";
                case ImageFormatType.Tiff: return "Print · archive";
                case ImageFormatType.Ico: return "Windows icon";
                default: return "";
            }
        }

        private void UpdateFormatVisuals()
        {
            foreach (ToggleButton card in _formatCards)
            {
                card.IsChecked = (ImageFormatType)card.Tag == _selectedTarget;
            }

            bool lossy = _selectedTarget == ImageFormatType.Jpeg ||
                         _selectedTarget == ImageFormatType.WebP;
            if (_qualitySlider != null) _qualitySlider.IsEnabled = lossy;
            if (_qualityLabel != null) _qualityLabel.Opacity = lossy ? 1.0 : 0.4;
            if (_qualityCaption != null)
            {
                _qualityCaption.Text = lossy
                    ? "Higher quality means a larger file."
                    : ImageEngine.GetFormatDisplayName(_selectedTarget) +
                      " is lossless, so quality does not apply.";
            }

            bool alphaSupported = _selectedTarget != ImageFormatType.Jpeg &&
                                  _selectedTarget != ImageFormatType.Bmp;
            if (_alphaSwitch != null) _alphaSwitch.IsEnabled = alphaSupported;
        }

        private void RequestSizeEstimate()
        {
            if (PrimaryInfo == null || _estimateLabel == null) return;
            ImageFormatType target = _selectedTarget;
            int quality = _selectedQuality;
            bool alpha = _preserveAlpha;
            string firstFile = InputFiles[0];
            long originalSize = PrimaryInfo.FileSizeBytes;

            RequestEstimate(_estimateLabel,
                delegate
                {
                    return ImageEngine.EstimateEncodedSize(firstFile, target, quality, alpha);
                },
                delegate(long size)
                {
                    string name = InputFiles.Count > 1 ? "First image" : "Estimated size";
                    return string.Format("{0}: about {1} as {2} (original {3})",
                        name, ImageEngine.FormatBytes(size),
                        ImageEngine.GetFormatDisplayName(target),
                        ImageEngine.FormatBytes(originalSize));
                });
        }

        protected override void PrepareForBatch()
        {
            _batchTarget = _selectedTarget;
            _batchQuality = _selectedQuality;
            _batchPreserveAlpha = _preserveAlpha;
            _batchOutputDir = CustomOutputDir;

            UserSettings.SetString("ConvertFormat", _selectedTarget.ToString());
            UserSettings.SetInt("ConvertQuality", _selectedQuality);
            UserSettings.SetBool("ConvertPreserveAlpha", _preserveAlpha);
        }

        protected override string ProcessOne(string file, out string detail)
        {
            string output = ImageEngine.Convert(file, _batchTarget, _batchQuality,
                _batchPreserveAlpha, _batchOutputDir);
            detail = ImageEngine.FormatBytes(new FileInfo(output).Length);
            return output;
        }

        protected override string CompletedTitle(int succeeded, int failed)
        {
            if (failed == 0)
                return succeeded == 1
                    ? "Converted to " + ImageEngine.GetFormatDisplayName(_batchTarget)
                    : succeeded + " images converted to " +
                      ImageEngine.GetFormatDisplayName(_batchTarget);
            return base.CompletedTitle(succeeded, failed);
        }
    }
}
