using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace VeqloQuick
{
    public class ResizeWindow : QuickWindow
    {
        private ResizeFitMode _fitMode;
        private bool _autoSwap;
        private bool _preventUpscale;
        private bool _ratioLocked = true;
        private bool _settingsLoaded;
        private int _targetWidth;
        private int _targetHeight;
        private int? _scalePercent;

        // Snapshot for the background thread.
        private ResizeFitMode _batchFitMode;
        private bool _batchAutoSwap;
        private bool _batchPreventUpscale;
        private int _batchWidth;
        private int _batchHeight;
        private int? _batchScalePercent;
        private string _batchOutputDir;

        private Border _fitSegmented;
        private Border _scaleSegmented;
        private TextBox _widthBox;
        private TextBox _heightBox;
        private ToggleButton _lockToggle;
        private TextBlock _previewLabel;
        private TextBlock _dimensionError;
        private bool _updatingText;
        private string _lastPrimaryPath;

        private static readonly int[] ScalePresets = new int[] { 25, 50, 75, 100, 150, 200 };

        public ResizeWindow(List<string> files)
            : base(files, "Resize", "Change the dimensions. The original stays untouched.",
                LucideIcons.Resize, "Resize", "Resizing")
        {
        }

        protected override void BuildOptions(StackPanel stack)
        {
            if (!_settingsLoaded)
            {
                _settingsLoaded = true;
                string savedFit = UserSettings.GetString("ResizeFitMode", "Fit");
                ResizeFitMode parsed;
                _fitMode = Enum.TryParse(savedFit, out parsed) && Enum.IsDefined(typeof(ResizeFitMode), parsed) ? parsed : ResizeFitMode.Fit;
                _autoSwap = UserSettings.GetBool("ResizeAutoSwap", true);
                _preventUpscale = UserSettings.GetBool("ResizePreventUpscale", false);
            }

            // A dropped/replaced selection starts from its own size,
            // not the previous image's dimensions.
            string primaryPath = InputFiles.Count > 0 ? InputFiles[0] : null;
            if (primaryPath != _lastPrimaryPath)
            {
                _lastPrimaryPath = primaryPath;
                _scalePercent = null;
                if (PrimaryInfo != null)
                {
                    _targetWidth = PrimaryInfo.Width;
                    _targetHeight = PrimaryInfo.Height;
                }
            }
            if (PrimaryInfo != null && _targetWidth <= 0)
            {
                _targetWidth = PrimaryInfo.Width;
                _targetHeight = PrimaryInfo.Height;
            }
            if (_targetWidth <= 0)
            {
                // First file unreadable (batch): sane defaults so the
                // window is usable instead of stuck on "0" + error.
                _targetWidth = 1920;
                _targetHeight = 1080;
            }

            stack.Children.Add(WpfTheme.CreateSectionLabel("Mode"));
            _fitSegmented = WpfTheme.CreateSegmentedControl(
                new string[] { "Fit", "Fill", "Stretch" },
                (int)_fitMode,
                delegate(int index)
                {
                    _fitMode = (ResizeFitMode)index;
                    UpdatePreview();
                });
            _fitSegmented.Margin = new Thickness(0, 0, 0, 8);
            stack.Children.Add(_fitSegmented);

            TextBlock modeCaption = WpfTheme.CreateSectionFooter(
                "Fit keeps the whole image. Fill crops to the exact size. Stretch distorts if needed.");
            modeCaption.Margin = new Thickness(16, 8, 16, 20);
            stack.Children.Add(modeCaption);

            stack.Children.Add(WpfTheme.CreateSectionLabel("Quick scale"));
            string[] scaleLabels = new string[ScalePresets.Length];
            for (int i = 0; i < ScalePresets.Length; i++)
                scaleLabels[i] = ScalePresets[i] + "%";
            _scaleSegmented = WpfTheme.CreateSegmentedControl(
                scaleLabels,
                _scalePercent.HasValue ? Array.IndexOf(ScalePresets, _scalePercent.Value) : -1,
                delegate(int index)
                {
                    ApplyScalePreset(ScalePresets[index]);
                });
            _scaleSegmented.Margin = new Thickness(0, 0, 0, 20);
            stack.Children.Add(_scaleSegmented);

            stack.Children.Add(WpfTheme.CreateSectionLabel("Dimensions"));
            Border optionsCard = WpfTheme.CreateGroup();
            StackPanel options = new StackPanel();

            // Width / lock / height
            Grid dimRow = new Grid();
            dimRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dimRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            dimRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel widthStack = new StackPanel();
            widthStack.Children.Add(new TextBlock
            {
                Text = "Width",
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                Margin = new Thickness(2, 0, 0, 6)
            });
            _widthBox = WpfTheme.CreateTextBox(_targetWidth.ToString());
            _widthBox.FontSize = 15;
            _widthBox.FontWeight = FontWeights.SemiBold;
            AutomationProperties.SetName(_widthBox, "Width in pixels");
            _widthBox.TextChanged += delegate { OnDimensionChanged(true); };
            widthStack.Children.Add(_widthBox);
            Grid.SetColumn(widthStack, 0);
            dimRow.Children.Add(widthStack);

            _lockToggle = new ToggleButton
            {
                Style = WpfTheme.IconToggleStyle,
                IsChecked = _ratioLocked,
                Margin = new Thickness(12, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Bottom,
                ToolTip = "Keep aspect ratio"
            };
            AutomationProperties.SetName(_lockToggle, "Keep aspect ratio");
            UpdateLockIcon();
            _lockToggle.Click += delegate
            {
                _ratioLocked = _lockToggle.IsChecked == true;
                UpdateLockIcon();
                if (_ratioLocked) SyncHeightFromWidth();
                UpdatePreview();
            };
            Grid.SetColumn(_lockToggle, 1);
            dimRow.Children.Add(_lockToggle);

            StackPanel heightStack = new StackPanel();
            heightStack.Children.Add(new TextBlock
            {
                Text = "Height",
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                Margin = new Thickness(2, 0, 0, 6)
            });
            _heightBox = WpfTheme.CreateTextBox(_targetHeight.ToString());
            _heightBox.FontSize = 15;
            _heightBox.FontWeight = FontWeights.SemiBold;
            AutomationProperties.SetName(_heightBox, "Height in pixels");
            _heightBox.TextChanged += delegate { OnDimensionChanged(false); };
            heightStack.Children.Add(_heightBox);
            Grid.SetColumn(heightStack, 2);
            dimRow.Children.Add(heightStack);

            options.Children.Add(WpfTheme.PadRow(dimRow, 14));

            _dimensionError = new TextBlock
            {
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushError,
                Margin = new Thickness(16, 0, 16, 10),
                Visibility = Visibility.Collapsed
            };
            options.Children.Add(_dimensionError);

            options.Children.Add(Divider());

            ToggleButton swapSwitch;
            Grid swapRow = WpfTheme.CreateSwitchRow(
                "Match portrait / landscape",
                "Swaps width and height when the photo orientation differs.",
                _autoSwap, out swapSwitch);
            swapSwitch.Click += delegate
            {
                _autoSwap = swapSwitch.IsChecked == true;
                UpdatePreview();
            };
            options.Children.Add(WpfTheme.PadRow(swapRow, 10));

            options.Children.Add(Divider());

            ToggleButton upscaleSwitch;
            Grid upscaleRow = WpfTheme.CreateSwitchRow(
                "Never enlarge",
                "Images already smaller than the target keep their size.",
                _preventUpscale, out upscaleSwitch);
            upscaleSwitch.Click += delegate
            {
                _preventUpscale = upscaleSwitch.IsChecked == true;
                UpdatePreview();
            };
            options.Children.Add(WpfTheme.PadRow(upscaleRow, 10));

            options.Children.Add(Divider());
            options.Children.Add(WpfTheme.PadRow(CreateDestinationRow(), 10));

            optionsCard.Child = options;
            stack.Children.Add(optionsCard);

            _previewLabel = WpfTheme.CreateSectionFooter("");
            _previewLabel.FontWeight = FontWeights.Medium;
            stack.Children.Add(_previewLabel);

            UpdatePreview();
        }

        private void UpdateLockIcon()
        {
            System.Windows.Shapes.Path icon = LucideIcons.CreatePath(
                _ratioLocked ? LucideIcons.Lock : LucideIcons.Unlock,
                _ratioLocked ? WpfTheme.BrushAccent : WpfTheme.BrushTextSecondary,
                18, 1.8);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            _lockToggle.Content = icon;
        }

        private void ApplyScalePreset(int percent)
        {
            _scalePercent = percent;
            if (PrimaryInfo == null)
            {
                UpdatePreview();
                return;
            }
            _updatingText = true;
            _targetWidth = Math.Max(1, (int)Math.Round(PrimaryInfo.Width * percent / 100.0));
            _targetHeight = Math.Max(1, (int)Math.Round(PrimaryInfo.Height * percent / 100.0));
            _widthBox.Text = _targetWidth.ToString();
            _heightBox.Text = _targetHeight.ToString();
            _updatingText = false;
            UpdatePreview();
        }

        private void OnDimensionChanged(bool widthChanged)
        {
            if (_updatingText) return;

            // Typing exact dimensions leaves quick-scale mode.
            _scalePercent = null;
            WpfTheme.SetSegmentedIndex(_scaleSegmented, -1);

            int value;
            TextBox box = widthChanged ? _widthBox : _heightBox;
            if (int.TryParse(box.Text.Trim(), out value) && value > 0)
            {
                if (widthChanged)
                {
                    _targetWidth = value;
                    if (_ratioLocked) SyncHeightFromWidth();
                }
                else
                {
                    _targetHeight = value;
                    if (_ratioLocked) SyncWidthFromHeight();
                }
            }
            UpdatePreview();
        }

        private void SyncHeightFromWidth()
        {
            if (PrimaryInfo == null || PrimaryInfo.Width <= 0) return;
            double ratio = (double)PrimaryInfo.Width / PrimaryInfo.Height;
            _targetHeight = Math.Max(1, (int)Math.Round(_targetWidth / ratio));
            _updatingText = true;
            _heightBox.Text = _targetHeight.ToString();
            _updatingText = false;
        }

        private void SyncWidthFromHeight()
        {
            if (PrimaryInfo == null || PrimaryInfo.Height <= 0) return;
            double ratio = (double)PrimaryInfo.Width / PrimaryInfo.Height;
            _targetWidth = Math.Max(1, (int)Math.Round(_targetHeight * ratio));
            _updatingText = true;
            _widthBox.Text = _targetWidth.ToString();
            _updatingText = false;
        }

        private bool DimensionsValid(out string error)
        {
            error = null;
            // Quick scale is per-file and needs no typed dimensions;
            // it must stay usable even if the first file is corrupt.
            if (_scalePercent.HasValue) return true;
            int w;
            int h;
            if (!int.TryParse(_widthBox.Text.Trim(), out w) || w <= 0 ||
                !int.TryParse(_heightBox.Text.Trim(), out h) || h <= 0)
            {
                error = "Enter a width and height in pixels, both above zero.";
                return false;
            }
            if (w > 20000 || h > 20000 || (long)w * h > 200L * 1000 * 1000)
            {
                error = "That size is too large. Keep each side under 20,000 px.";
                return false;
            }
            _targetWidth = w;
            _targetHeight = h;
            return true;
        }

        private void UpdatePreview()
        {
            if (_previewLabel == null) return;

            string error;
            if (!DimensionsValid(out error))
            {
                _dimensionError.Text = error;
                _dimensionError.Visibility = Visibility.Visible;
                _previewLabel.Text = "";
                return;
            }
            _dimensionError.Visibility = Visibility.Collapsed;

            if (PrimaryInfo == null)
            {
                _previewLabel.Text = _scalePercent.HasValue
                    ? string.Format("Each image scales to {0}% of its own size.", _scalePercent.Value)
                    : "";
                return;
            }

            int finalW;
            int finalH;
            ImageEngine.ComputeResizeDimensions(
                PrimaryInfo.Width, PrimaryInfo.Height, _targetWidth, _targetHeight,
                _fitMode, _autoSwap, _preventUpscale, out finalW, out finalH);

            if (_scalePercent.HasValue && InputFiles.Count > 1)
            {
                _previewLabel.Text = string.Format(
                    "Each image scales to {0}% of its own size. First image: {1} × {2} → {3} × {4} px.",
                    _scalePercent.Value, PrimaryInfo.Width, PrimaryInfo.Height, finalW, finalH);
            }
            else if (InputFiles.Count > 1)
            {
                _previewLabel.Text = string.Format(
                    "First image: {0} × {1} → {2} × {3} px. The same target applies to all {4} images.",
                    PrimaryInfo.Width, PrimaryInfo.Height, finalW, finalH, InputFiles.Count);
            }
            else
            {
                _previewLabel.Text = string.Format("Result: {0} × {1} → {2} × {3} px.",
                    PrimaryInfo.Width, PrimaryInfo.Height, finalW, finalH);
            }
        }

        protected override bool ValidateOptions(out string error)
        {
            return DimensionsValid(out error);
        }

        protected override void PrepareForBatch()
        {
            _batchFitMode = _fitMode;
            _batchAutoSwap = _autoSwap;
            _batchPreventUpscale = _preventUpscale;
            _batchWidth = _targetWidth;
            _batchHeight = _targetHeight;
            _batchScalePercent = _scalePercent;
            _batchOutputDir = CustomOutputDir;

            UserSettings.SetString("ResizeFitMode", _fitMode.ToString());
            UserSettings.SetBool("ResizeAutoSwap", _autoSwap);
            UserSettings.SetBool("ResizePreventUpscale", _preventUpscale);
        }

        protected override string ProcessOne(string file, out string detail)
        {
            int targetW = _batchWidth;
            int targetH = _batchHeight;

            if (_batchScalePercent.HasValue)
            {
                // Quick scale is per image: 50% of each file's own size.
                ImageInfo info = ImageEngine.Inspect(file);
                targetW = Math.Max(1, (int)Math.Round(info.Width * _batchScalePercent.Value / 100.0));
                targetH = Math.Max(1, (int)Math.Round(info.Height * _batchScalePercent.Value / 100.0));
            }

            int resultW;
            int resultH;
            string output = ImageEngine.Resize(file, targetW, targetH, _batchFitMode,
                _batchAutoSwap, _batchPreventUpscale, out resultW, out resultH, _batchOutputDir);
            detail = string.Format("{0} × {1} px · {2}",
                resultW, resultH, ImageEngine.FormatBytes(new FileInfo(output).Length));
            return output;
        }

        protected override string CompletedTitle(int succeeded, int failed)
        {
            if (failed == 0)
                return succeeded == 1 ? "Resized" : succeeded + " images resized";
            return base.CompletedTitle(succeeded, failed);
        }
    }
}
