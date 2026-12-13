using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace VeqloQuick
{
    public class CompressWindow : QuickWindow
    {
        private int _selectedQuality;
        private bool _stripMetadata;
        private bool _targetSizeMode;
        private long _targetSizeBytes;
        private bool _settingsLoaded;

        private int _batchQuality;
        private bool _batchStripMetadata;
        private bool _batchTargetSizeMode;
        private long _batchTargetSizeBytes;
        private string _batchOutputDir;
        private long _batchOriginalTotal;
        private long _batchCompressedTotal;

        private Border _presetSegmented;
        private TextBlock _presetCaption;
        private ToggleButton _stripSwitch;
        private bool _forWeb;
        private bool _applyingPreset;
        private ModernSliderControl _qualitySlider;
        private TextBlock _qualityLabel;
        private ToggleButton _targetSwitch;
        private TextBox _targetKbBox;
        private TextBlock _estimateLabel;
        private TextBlock _targetError;

        private static readonly int[] PresetQualities = new int[] { 90, 75, 50 };

        public CompressWindow(List<string> files)
            : base(files, "Compress", "Same image, smaller file. The original stays untouched.",
                LucideIcons.Compress, "Compress", "Compressing")
        {
        }

        protected override void BuildOptions(StackPanel stack)
        {
            if (!_settingsLoaded)
            {
                _settingsLoaded = true;
                _selectedQuality = UserSettings.GetInt("CompressQuality", 75, 15, 95);
                _stripMetadata = UserSettings.GetBool("CompressStripMetadata", true);
                _targetSizeMode = UserSettings.GetBool("CompressTargetMode", false);
                _targetSizeBytes = UserSettings.GetInt("CompressTargetKb", 500, 1, 102400) * 1024L;
            }

            stack.Children.Add(WpfTheme.CreateSectionLabel("How small?"));

            _presetSegmented = WpfTheme.CreateSegmentedControl(
                new string[] { "Light", "Balanced", "Maximum", "For web" },
                _forWeb ? 3 : PresetIndexForQuality(_selectedQuality),
                delegate(int index)
                {
                    _applyingPreset = true;
                    if (index == 3)
                    {
                        // "For web" is not magic: quality 82 and
                        // camera/location data removed, both visible
                        // in the options below and changeable.
                        _forWeb = true;
                        _selectedQuality = 82;
                        _stripMetadata = true;
                        if (_stripSwitch != null) _stripSwitch.IsChecked = true;
                    }
                    else
                    {
                        _forWeb = false;
                        _selectedQuality = PresetQualities[index];
                    }
                    // Setting the slider fires ValueChanged, which
                    // updates the label, segmented index and estimate.
                    if (_qualitySlider != null) _qualitySlider.Value = _selectedQuality;
                    else RequestSizeEstimate();
                    _applyingPreset = false;
                    UpdatePresetCaption();
                });
            _presetSegmented.Margin = new Thickness(0, 0, 0, 8);
            stack.Children.Add(_presetSegmented);

            _presetCaption = WpfTheme.CreateSectionFooter("");
            _presetCaption.Margin = new Thickness(16, 0, 16, 20);
            stack.Children.Add(_presetCaption);
            UpdatePresetCaption();

            stack.Children.Add(WpfTheme.CreateSectionLabel("Options"));
            Border optionsCard = WpfTheme.CreateGroup();
            StackPanel options = new StackPanel();
            StackPanel qualityBlock = new StackPanel();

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
            qualityBlock.Children.Add(qualityRow);

            _qualitySlider = new ModernSliderControl
            {
                Minimum = 15,
                Maximum = 95,
                Value = _selectedQuality,
                Margin = new Thickness(0, 4, 0, 0)
            };
            AutomationProperties.SetName(_qualitySlider, "Quality");
            _qualitySlider.ValueChanged += delegate(object sender, double value)
            {
                _selectedQuality = (int)Math.Round(value);
                _qualityLabel.Text = _selectedQuality + "%";
                if (!_applyingPreset) _forWeb = false;
                WpfTheme.SetSegmentedIndex(_presetSegmented,
                    _forWeb ? 3 : PresetIndexForQuality(_selectedQuality));
                UpdatePresetCaption();
                RequestSizeEstimate();
            };
            qualityBlock.Children.Add(_qualitySlider);
            TextBlock qualityCaption = WpfTheme.CreateCaption(
                "Balanced is right for most photos.");
            qualityCaption.Margin = new Thickness(0, 2, 0, 0);
            qualityBlock.Children.Add(qualityCaption);
            options.Children.Add(WpfTheme.PadRow(qualityBlock, 14));

            options.Children.Add(Divider());

            ToggleButton stripSwitch;
            Grid stripRow = WpfTheme.CreateSwitchRow(
                "Remove camera & location data",
                "Worth doing before you share the photo.",
                _stripMetadata, out stripSwitch);
            _stripSwitch = stripSwitch;
            stripSwitch.Click += delegate
            {
                _stripMetadata = stripSwitch.IsChecked == true;
                if (!_stripMetadata && _forWeb)
                {
                    _forWeb = false;
                    WpfTheme.SetSegmentedIndex(_presetSegmented,
                        PresetIndexForQuality(_selectedQuality));
                    UpdatePresetCaption();
                }
            };
            options.Children.Add(WpfTheme.PadRow(stripRow, 10));

            options.Children.Add(Divider());

            ToggleButton targetSwitch;
            Grid targetRow = WpfTheme.CreateSwitchRow(
                "Fit under a size limit",
                "Veqlo Quick finds the best quality that fits.",
                _targetSizeMode, out targetSwitch);
            _targetSwitch = targetSwitch;
            _targetSwitch.Click += delegate
            {
                _targetSizeMode = _targetSwitch.IsChecked == true;
                UpdateTargetControls();
                RequestSizeEstimate();
            };
            options.Children.Add(WpfTheme.PadRow(targetRow, 10));

            Grid targetInputRow = new Grid();
            targetInputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            targetInputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            targetInputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock kbLabel = new TextBlock
            {
                Text = "Maximum size",
                FontSize = WpfTheme.FontSizeBody,
                FontWeight = FontWeights.Medium,
                Foreground = WpfTheme.BrushTextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(kbLabel, 0);
            targetInputRow.Children.Add(kbLabel);

            _targetKbBox = WpfTheme.CreateTextBox((_targetSizeBytes / 1024).ToString());
            _targetKbBox.Width = 96;
            _targetKbBox.TextAlignment = TextAlignment.Right;
            AutomationProperties.SetName(_targetKbBox, "Maximum size in kilobytes");
            _targetKbBox.TextChanged += delegate
            {
                UpdateTargetControls();
                if (_targetSizeMode) RequestSizeEstimate();
            };
            Grid.SetColumn(_targetKbBox, 1);
            targetInputRow.Children.Add(_targetKbBox);

            TextBlock kbUnit = new TextBlock
            {
                Text = "KB",
                FontSize = WpfTheme.FontSizeBody,
                Foreground = WpfTheme.BrushTextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(kbUnit, 2);
            targetInputRow.Children.Add(kbUnit);
            options.Children.Add(WpfTheme.PadRow(targetInputRow, 10));

            _targetError = new TextBlock
            {
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushError,
                Margin = new Thickness(16, 0, 16, 10),
                Visibility = Visibility.Collapsed
            };
            options.Children.Add(_targetError);

            options.Children.Add(Divider());
            options.Children.Add(WpfTheme.PadRow(CreateDestinationRow(), 10));

            optionsCard.Child = options;
            stack.Children.Add(optionsCard);

            _estimateLabel = WpfTheme.CreateSectionFooter("");
            _estimateLabel.FontWeight = FontWeights.Medium;
            stack.Children.Add(_estimateLabel);

            UpdateTargetControls();
            RequestSizeEstimate();
        }

        private void UpdatePresetCaption()
        {
            if (_presetCaption == null) return;
            _presetCaption.Text = _forWeb
                ? "For web: quality 82 and camera & location data removed. " +
                  "Good for sharing; change anything below and it becomes your own mix."
                : "Balanced is right for most photos. For web also removes " +
                  "camera & location data.";
        }

        private static int PresetIndexForQuality(int quality)
        {
            for (int i = 0; i < PresetQualities.Length; i++)
            {
                if (PresetQualities[i] == quality) return i;
            }
            return -1;
        }

        private void UpdateTargetControls()
        {
            if (_targetKbBox == null) return;
            _targetKbBox.IsEnabled = _targetSizeMode;
            _targetKbBox.Opacity = _targetSizeMode ? 1.0 : 0.45;

            if (!_targetSizeMode)
            {
                _targetError.Visibility = Visibility.Collapsed;
                return;
            }

            long kb;
            if (long.TryParse(_targetKbBox.Text.Trim(), out kb) && kb > 0 && kb <= 102400)
            {
                _targetSizeBytes = kb * 1024;
                _targetError.Visibility = Visibility.Collapsed;
            }
            else
            {
                _targetError.Text = "Enter a size between 1 and 102,400 KB.";
                _targetError.Visibility = Visibility.Visible;
            }
        }

        private void RequestSizeEstimate()
        {
            if (PrimaryInfo == null || _estimateLabel == null) return;

            if (_targetSizeMode)
            {
                CancelEstimate();
                _estimateLabel.Text = string.Format(
                    "Each image will be compressed to fit under {0}, or you will be told if that is not possible.",
                    ImageEngine.FormatBytes(_targetSizeBytes));
                return;
            }

            int quality = _selectedQuality;
            string firstFile = InputFiles[0];
            ImageFormatType format = PrimaryInfo.Format;
            long originalSize = PrimaryInfo.FileSizeBytes;

            RequestEstimate(_estimateLabel,
                delegate
                {
                    return ImageEngine.EstimateEncodedSize(firstFile, format, quality, true, true);
                },
                delegate(long size)
                {
                    if (size >= originalSize)
                        return "This image is already well optimized at this quality; " +
                               "try a lower quality to make it smaller.";
                    int saved = (int)Math.Round((1.0 - (double)size / originalSize) * 100);
                    string name = InputFiles.Count > 1 ? "First image" : "Estimated size";
                    return string.Format("{0}: about {1} (original {2}, about {3}% smaller)",
                        name, ImageEngine.FormatBytes(size),
                        ImageEngine.FormatBytes(originalSize), saved);
                });
        }

        protected override bool ValidateOptions(out string error)
        {
            error = null;
            if (_targetSizeMode)
            {
                long kb;
                if (!long.TryParse(_targetKbBox.Text.Trim(), out kb) || kb <= 0 || kb > 102400)
                {
                    error = "Enter a size limit between 1 and 102,400 KB.";
                    return false;
                }
                _targetSizeBytes = kb * 1024;
            }
            if (PrimaryInfo != null && PrimaryInfo.Format == ImageFormatType.Ico)
            {
                error = "ICO files cannot be compressed further. Convert to PNG or WebP instead.";
                return false;
            }
            if (PrimaryInfo != null &&
                ImageEngine.NeedsWindowsCodec(PrimaryInfo.Format))
            {
                error = ImageEngine.GetFormatDisplayName(PrimaryInfo.Format) +
                        " is already very compact, and Veqlo Quick cannot save it. " +
                        "Convert it to JPG or WebP instead.";
                return false;
            }
            if (_targetSizeMode && PrimaryInfo != null &&
                PrimaryInfo.Format == ImageFormatType.Gif)
            {
                error = "A GIF has no quality dial, so an exact size limit " +
                        "cannot be promised. Turn the size limit off, or " +
                        "convert it to WebP first.";
                return false;
            }
            return true;
        }

        protected override void PrepareForBatch()
        {
            _batchQuality = _selectedQuality;
            _batchStripMetadata = _stripMetadata;
            _batchTargetSizeMode = _targetSizeMode;
            _batchTargetSizeBytes = _targetSizeBytes;
            _batchOutputDir = CustomOutputDir;
            _batchOriginalTotal = 0;
            _batchCompressedTotal = 0;

            UserSettings.SetInt("CompressQuality", _selectedQuality);
            UserSettings.SetBool("CompressStripMetadata", _stripMetadata);
            UserSettings.SetBool("CompressTargetMode", _targetSizeMode);
            UserSettings.SetInt("CompressTargetKb", (int)(_targetSizeBytes / 1024));
        }

        protected override string ProcessOne(string file, out string detail)
        {
            long originalSize;
            long newSize;
            string output;
            if (_batchTargetSizeMode)
            {
                output = ImageEngine.CompressToTargetSize(file, _batchTargetSizeBytes,
                    _batchStripMetadata, out originalSize, out newSize, _batchOutputDir);
            }
            else
            {
                output = ImageEngine.Compress(file, _batchQuality,
                    _batchStripMetadata, out originalSize, out newSize, _batchOutputDir);
            }

            lock (this)
            {
                _batchOriginalTotal += originalSize;
                _batchCompressedTotal += newSize;
            }

            int saved = originalSize > 0
                ? (int)Math.Round((1.0 - (double)newSize / originalSize) * 100) : 0;
            detail = string.Format("{0} → {1} ({2}% smaller)",
                ImageEngine.FormatBytes(originalSize),
                ImageEngine.FormatBytes(newSize), saved);
            return output;
        }

        protected override string CompletedTitle(int succeeded, int failed)
        {
            if (failed == 0)
                return succeeded == 1 ? "Compressed" : succeeded + " images compressed";
            return base.CompletedTitle(succeeded, failed);
        }

        protected override string CompletedSummary(List<BatchResult> results)
        {
            if (_batchOriginalTotal <= 0 || _batchCompressedTotal <= 0) return null;
            long savedBytes = _batchOriginalTotal - _batchCompressedTotal;
            if (savedBytes <= 0) return null;
            int savedPct = (int)Math.Round((double)savedBytes / _batchOriginalTotal * 100);
            return string.Format("Saved {0} ({1}%) · {2} → {3}",
                ImageEngine.FormatBytes(savedBytes), savedPct,
                ImageEngine.FormatBytes(_batchOriginalTotal),
                ImageEngine.FormatBytes(_batchCompressedTotal));
        }
    }
}
