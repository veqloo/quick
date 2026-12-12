using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ShapePath = System.Windows.Shapes.Path;

namespace VeqloQuick
{
    public class SpecRow
    {
        public string Label;
        public string Value;
        public SpecRow(string label, string value) { Label = label; Value = value; }
    }

    public class InspectWindow : Window
    {
        private List<string> _inputFiles;
        private int _currentIndex;
        private ImageMetadata _currentMeta;
        private bool _isCleaning;

        private StackPanel _contentStack;
        private TextBlock _fileHeader;
        private TextBlock _fileMeta;
        private Image _thumbnail;
        private StackPanel _specsPanel;
        private TextBlock _statusLabel;
        private TextBlock _pagerLabel;
        private Button _btnPrev;
        private Button _btnNext;
        private Button _btnStrip;
        private Button _btnCopySpecs;
        private Button _btnCopyImage;
        private Button _btnClose;

        public InspectWindow(List<string> files)
        {
            _inputFiles = files != null ? new List<string>(files) : new List<string>();
            Title = "Veqlo Quick — Image Details";
            Width = 600;
            MinWidth = 540;
            WpfTheme.ApplyToWindow(this);
            AllowDrop = true;

            BuildLayout();
            LoadCurrentFile();

            DragOver += delegate(object sender, DragEventArgs e)
            {
                e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                    ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            Drop += delegate(object sender, DragEventArgs e)
            {
                string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (dropped == null || dropped.Length == 0) return;
                List<string> list = new List<string>();
                foreach (string path in dropped)
                {
                    if (File.Exists(path) && !list.Contains(path)) list.Add(path);
                }
                if (list.Count == 0) return;
                _inputFiles = list;
                _currentIndex = 0;
                LoadCurrentFile();
            };
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Left) { NavigateFile(-1); e.Handled = true; }
                else if (e.Key == Key.Right) { NavigateFile(1); e.Handled = true; }
                else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            };
        }

        private void BuildLayout()
        {
            Grid root = new Grid { Margin = new Thickness(28, 24, 28, 24) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Header
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 18) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border iconDisc = new Border
            {
                Width = 42,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                Background = WpfTheme.BrushAccentMuted,
                Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            ShapePath icon = LucideIcons.CreatePath(LucideIcons.Info, WpfTheme.BrushAccent, 20, 1.8);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            iconDisc.Child = icon;
            Grid.SetColumn(iconDisc, 0);
            header.Children.Add(iconDisc);

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "Image details",
                FontSize = WpfTheme.FontSizeTitle,
                FontWeight = FontWeights.SemiBold,
                FontFamily = WpfTheme.FontDisplay,
                Foreground = WpfTheme.BrushTextPrimary
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "Dimensions, camera data and location — and a one-click privacy clean.",
                FontSize = WpfTheme.FontSizeSubtitle,
                Foreground = WpfTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(titleStack, 1);
            header.Children.Add(titleStack);
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            ScrollViewer scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            _contentStack = new StackPanel();
            scroller.Content = _contentStack;
            Grid.SetRow(scroller, 1);
            root.Children.Add(scroller);

            // File bar with thumbnail and pager
            Border fileBar = WpfTheme.CreateCard();
            fileBar.Padding = new Thickness(12, 10, 14, 10);
            fileBar.Margin = new Thickness(0, 0, 0, 14);

            Grid fileGrid = new Grid();
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border thumbBorder = new Border
            {
                Width = 56,
                Height = 56,
                CornerRadius = new CornerRadius(14),
                Background = WpfTheme.BrushControlFill,
                Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = true
            };
            _thumbnail = new Image { Width = 56, Height = 56, Stretch = Stretch.UniformToFill };
            _thumbnail.Clip = new RectangleGeometry(new Rect(0, 0, 56, 56), 14, 14);
            thumbBorder.Child = _thumbnail;
            Grid.SetColumn(thumbBorder, 0);
            fileGrid.Children.Add(thumbBorder);

            StackPanel fileText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _fileHeader = new TextBlock
            {
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = WpfTheme.BrushTextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            fileText.Children.Add(_fileHeader);
            _fileMeta = new TextBlock
            {
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            };
            fileText.Children.Add(_fileMeta);
            Grid.SetColumn(fileText, 1);
            fileGrid.Children.Add(fileText);

            StackPanel pager = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            _btnPrev = WpfTheme.CreateGhostButton("‹");
            _btnPrev.Width = 34;
            _btnPrev.FontSize = 18;
            AutomationProperties.SetName(_btnPrev, "Previous image");
            _btnPrev.Click += delegate { NavigateFile(-1); };
            pager.Children.Add(_btnPrev);

            _pagerLabel = new TextBlock
            {
                Text = "1 of 1",
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0)
            };
            pager.Children.Add(_pagerLabel);

            _btnNext = WpfTheme.CreateGhostButton("›");
            _btnNext.Width = 34;
            _btnNext.FontSize = 18;
            AutomationProperties.SetName(_btnNext, "Next image");
            _btnNext.Click += delegate { NavigateFile(1); };
            pager.Children.Add(_btnNext);

            Grid.SetColumn(pager, 2);
            fileGrid.Children.Add(pager);
            fileBar.Child = fileGrid;
            _contentStack.Children.Add(fileBar);

            _specsPanel = new StackPanel();
            _contentStack.Children.Add(_specsPanel);

            _statusLabel = new TextBlock
            {
                FontSize = WpfTheme.FontSizeCaption,
                FontWeight = FontWeights.Medium,
                Foreground = WpfTheme.BrushSuccess,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 12, 0, 0),
                Visibility = Visibility.Collapsed
            };
            _contentStack.Children.Add(_statusLabel);

            // Footer
            Grid footer = new Grid { Margin = new Thickness(0, 18, 0, 0) };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel leftButtons = new StackPanel { Orientation = Orientation.Horizontal };

            _btnStrip = WpfTheme.CreateSecondaryButton("Privacy Clean");
            _btnStrip.ToolTip = "Save a copy without camera or location metadata";
            _btnStrip.Margin = new Thickness(0, 0, 8, 0);
            _btnStrip.Click += delegate { ExecuteStripMetadata(); };
            leftButtons.Children.Add(_btnStrip);

            _btnCopySpecs = WpfTheme.CreateSecondaryButton("Copy Specs");
            _btnCopySpecs.Margin = new Thickness(0, 0, 8, 0);
            _btnCopySpecs.Click += delegate { ExecuteCopySpecs(); };
            leftButtons.Children.Add(_btnCopySpecs);

            _btnCopyImage = WpfTheme.CreateSecondaryButton("Copy Image");
            _btnCopyImage.Click += delegate { ExecuteCopyImage(); };
            leftButtons.Children.Add(_btnCopyImage);

            Grid.SetColumn(leftButtons, 0);
            footer.Children.Add(leftButtons);

            _btnClose = WpfTheme.CreatePrimaryButton("Close");
            _btnClose.IsDefault = true;
            _btnClose.IsCancel = true;
            _btnClose.Click += delegate { Close(); };
            Grid.SetColumn(_btnClose, 2);
            footer.Children.Add(_btnClose);

            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            Content = root;
        }

        private void LoadCurrentFile()
        {
            // Never act on a previous file after a failed load.
            _currentMeta = null;
            _statusLabel.Visibility = Visibility.Collapsed;
            _thumbnail.Source = null;

            bool hasFiles = _inputFiles.Count > 0;
            if (_currentIndex < 0) _currentIndex = 0;
            if (hasFiles && _currentIndex >= _inputFiles.Count)
                _currentIndex = _inputFiles.Count - 1;

            _pagerLabel.Text = hasFiles
                ? string.Format("{0} of {1}", _currentIndex + 1, _inputFiles.Count)
                : "0 of 0";
            _btnPrev.IsEnabled = hasFiles && _currentIndex > 0;
            _btnNext.IsEnabled = hasFiles && _currentIndex < _inputFiles.Count - 1;
            Visibility pagerVisibility = _inputFiles.Count > 1
                ? Visibility.Visible : Visibility.Collapsed;
            _btnPrev.Visibility = pagerVisibility;
            _btnNext.Visibility = pagerVisibility;
            _pagerLabel.Visibility = pagerVisibility;

            if (!hasFiles)
            {
                _fileHeader.Text = "No image selected";
                _fileMeta.Text = "Right-click an image in File Explorer, or drop one here.";
                _specsPanel.Children.Clear();
                UpdateActionButtons();
                return;
            }

            string filePath = _inputFiles[_currentIndex];
            LoadThumbnailAsync(filePath);

            try
            {
                _currentMeta = ImageEngine.GetMetadata(filePath);
                _fileHeader.Text = _currentMeta.FileName;
                _fileMeta.Text = string.Format("{0} · {1} × {2} px · {3}",
                    _currentMeta.FormatName, _currentMeta.Width, _currentMeta.Height,
                    ImageEngine.FormatBytes(_currentMeta.FileSizeBytes));
                RenderSpecs();
            }
            catch (Exception ex)
            {
                _currentMeta = null;
                _fileHeader.Text = Path.GetFileName(filePath);
                _fileMeta.Text = "Could not read this image.";
                _specsPanel.Children.Clear();
                Border errorCard = WpfTheme.CreateCard();
                errorCard.Child = new TextBlock
                {
                    Text = QuickWindow.FriendlyError(ex),
                    FontSize = WpfTheme.FontSizeBody,
                    Foreground = WpfTheme.BrushError,
                    TextWrapping = TextWrapping.Wrap
                };
                _specsPanel.Children.Add(errorCard);
            }

            UpdateActionButtons();
        }

        private void UpdateActionButtons()
        {
            bool enabled = _currentMeta != null && !_isCleaning;
            _btnStrip.IsEnabled = enabled;
            _btnCopySpecs.IsEnabled = enabled;
            _btnCopyImage.IsEnabled = enabled;
        }

        private void LoadThumbnailAsync(string file)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    byte[] png = ImageEngine.GetThumbnailPngBytes(file, 168);
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        // Ignore if the user already moved to another file.
                        if (_inputFiles.Count == 0 ||
                            _inputFiles[_currentIndex] != file) return;
                        try
                        {
                            BitmapImage image = new BitmapImage();
                            image.BeginInit();
                            image.CacheOption = BitmapCacheOption.OnLoad;
                            image.StreamSource = new MemoryStream(png);
                            image.EndInit();
                            image.Freeze();
                            _thumbnail.Source = image;
                        }
                        catch { }
                    });
                }
                catch { }
            });
        }

        private void NavigateFile(int delta)
        {
            if (_inputFiles.Count == 0) return;
            int next = _currentIndex + delta;
            if (next < 0 || next >= _inputFiles.Count) return;
            _currentIndex = next;
            LoadCurrentFile();
        }

        private void RenderSpecs()
        {
            _specsPanel.Children.Clear();

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            List<SpecRow> techRows = new List<SpecRow>();
            techRows.Add(new SpecRow("Dimensions",
                string.Format("{0} × {1} px", _currentMeta.Width, _currentMeta.Height)));
            techRows.Add(new SpecRow("Aspect ratio",
                string.Format("{0}:1 · {1}", _currentMeta.AspectRatio,
                    GetCommonAspect(_currentMeta.Width, _currentMeta.Height))));
            techRows.Add(new SpecRow("Megapixels", _currentMeta.MegaPixels + " MP"));
            techRows.Add(new SpecRow("File size",
                ImageEngine.FormatBytes(_currentMeta.FileSizeBytes)));
            techRows.Add(new SpecRow("Color", _currentMeta.ColorDepth));
            techRows.Add(new SpecRow("Resolution",
                string.Format("{0} × {1} DPI", _currentMeta.DpiX, _currentMeta.DpiY)));
            techRows.Add(new SpecRow("Transparency",
                _currentMeta.HasAlpha ? "Yes" : "No"));
            if (!string.IsNullOrEmpty(_currentMeta.Orientation))
                techRows.Add(new SpecRow("Orientation", _currentMeta.Orientation));
            if (!string.IsNullOrEmpty(_currentMeta.ModifiedDate))
                techRows.Add(new SpecRow("Modified", _currentMeta.ModifiedDate));

            Border techCard = CreateSpecCard("Image", techRows);
            Grid.SetColumn(techCard, 0);
            grid.Children.Add(techCard);

            List<SpecRow> exifRows = new List<SpecRow>();
            string camera = ((_currentMeta.CameraMake ?? "") + " " +
                             (_currentMeta.CameraModel ?? "")).Trim();
            exifRows.Add(new SpecRow("Camera",
                string.IsNullOrEmpty(camera) ? "None recorded" : camera));
            if (!string.IsNullOrEmpty(_currentMeta.LensModel))
                exifRows.Add(new SpecRow("Lens", _currentMeta.LensModel));
            if (!string.IsNullOrEmpty(_currentMeta.DateTaken))
                exifRows.Add(new SpecRow("Date taken", _currentMeta.DateTaken));

            List<string> shot = new List<string>();
            if (!string.IsNullOrEmpty(_currentMeta.ExposureTime)) shot.Add(_currentMeta.ExposureTime);
            if (!string.IsNullOrEmpty(_currentMeta.FNumber)) shot.Add(_currentMeta.FNumber);
            if (!string.IsNullOrEmpty(_currentMeta.IsoSpeed)) shot.Add(_currentMeta.IsoSpeed);
            if (!string.IsNullOrEmpty(_currentMeta.FocalLength)) shot.Add(_currentMeta.FocalLength);
            exifRows.Add(new SpecRow("Shot settings",
                shot.Count > 0 ? string.Join(" · ", shot.ToArray()) : "None recorded"));

            if (!string.IsNullOrEmpty(_currentMeta.Software))
                exifRows.Add(new SpecRow("Software", _currentMeta.Software));

            bool hasGps = !string.IsNullOrEmpty(_currentMeta.GpsCoordinates);
            exifRows.Add(new SpecRow("Location",
                hasGps ? _currentMeta.GpsCoordinates : "None recorded"));

            Border exifCard = CreateSpecCard("Camera & privacy", exifRows);
            Grid.SetColumn(exifCard, 2);
            grid.Children.Add(exifCard);

            _specsPanel.Children.Add(grid);

            if (hasGps)
            {
                Border warning = new Border
                {
                    Background = WpfTheme.BrushWarningMuted,
                    CornerRadius = new CornerRadius(WpfTheme.RadiusCard),
                    Padding = new Thickness(14, 11, 14, 11),
                    Margin = new Thickness(0, 12, 0, 0)
                };
                warning.Child = new TextBlock
                {
                    Text = "This photo contains GPS location data. Use Privacy Clean " +
                           "before sharing it if you do not want people to know where it was taken.",
                    FontSize = WpfTheme.FontSizeCaption,
                    Foreground = WpfTheme.BrushTextPrimary,
                    TextWrapping = TextWrapping.Wrap
                };
                _specsPanel.Children.Add(warning);
            }
        }

        private Border CreateSpecCard(string title, List<SpecRow> rows)
        {
            Border card = WpfTheme.CreateCard();
            StackPanel stack = new StackPanel();

            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = WpfTheme.BrushTextPrimary,
                Margin = new Thickness(0, 0, 0, 10)
            });

            foreach (SpecRow row in rows)
            {
                Grid rowGrid = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                TextBlock label = new TextBlock
                {
                    Text = row.Label,
                    FontSize = WpfTheme.FontSizeCaption,
                    Foreground = WpfTheme.BrushTextSecondary
                };
                Grid.SetColumn(label, 0);
                rowGrid.Children.Add(label);

                TextBlock value = new TextBlock
                {
                    Text = row.Value,
                    FontSize = WpfTheme.FontSizeCaption,
                    FontWeight = FontWeights.Medium,
                    Foreground = WpfTheme.BrushTextPrimary,
                    TextWrapping = TextWrapping.Wrap
                };
                Grid.SetColumn(value, 1);
                rowGrid.Children.Add(value);
                stack.Children.Add(rowGrid);
            }

            card.Child = stack;
            return card;
        }

        private string GetCommonAspect(int w, int h)
        {
            if (w <= 0 || h <= 0) return "Unknown";
            double r = (double)w / h;
            if (Math.Abs(r - 1.0) < 0.03) return "1:1 square";
            if (Math.Abs(r - 16.0 / 9.0) < 0.03) return "16:9 landscape";
            if (Math.Abs(r - 9.0 / 16.0) < 0.03) return "9:16 portrait";
            if (Math.Abs(r - 4.0 / 3.0) < 0.03) return "4:3";
            if (Math.Abs(r - 3.0 / 4.0) < 0.03) return "3:4 portrait";
            if (Math.Abs(r - 3.0 / 2.0) < 0.03) return "3:2 photo";
            if (Math.Abs(r - 2.0 / 3.0) < 0.03) return "2:3 portrait";
            return "Custom";
        }

        private void ShowStatus(string message, bool isError)
        {
            _statusLabel.Text = message;
            _statusLabel.Foreground = isError ? WpfTheme.BrushError : WpfTheme.BrushSuccess;
            _statusLabel.Visibility = Visibility.Visible;
        }

        private void ExecuteCopySpecs()
        {
            if (_currentMeta == null) return;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("File: " + _currentMeta.FileName);
                sb.AppendLine("Format: " + _currentMeta.FormatName);
                sb.AppendLine("Size: " + ImageEngine.FormatBytes(_currentMeta.FileSizeBytes));
                sb.AppendLine(string.Format("Dimensions: {0} × {1} px ({2} MP)",
                    _currentMeta.Width, _currentMeta.Height, _currentMeta.MegaPixels));
                sb.AppendLine("Color: " + _currentMeta.ColorDepth);
                sb.AppendLine(string.Format("DPI: {0} × {1}", _currentMeta.DpiX, _currentMeta.DpiY));
                string camera = ((_currentMeta.CameraMake ?? "") + " " +
                                 (_currentMeta.CameraModel ?? "")).Trim();
                if (!string.IsNullOrEmpty(camera)) sb.AppendLine("Camera: " + camera);
                if (!string.IsNullOrEmpty(_currentMeta.LensModel))
                    sb.AppendLine("Lens: " + _currentMeta.LensModel);
                if (!string.IsNullOrEmpty(_currentMeta.DateTaken))
                    sb.AppendLine("Date taken: " + _currentMeta.DateTaken);
                if (!string.IsNullOrEmpty(_currentMeta.GpsCoordinates))
                    sb.AppendLine("Location: " + _currentMeta.GpsCoordinates);

                Clipboard.SetText(sb.ToString());
                ShowStatus("Specifications copied to the clipboard.", false);
            }
            catch (Exception ex)
            {
                ShowStatus("Could not copy: " + QuickWindow.FriendlyError(ex), true);
            }
        }

        private void ExecuteCopyImage()
        {
            if (_currentMeta == null) return;
            string file = _currentMeta.FilePath;
            _btnCopyImage.IsEnabled = false;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    byte[] png = ImageEngine.GetThumbnailPngBytes(file, 4096);
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        try
                        {
                            BitmapImage image = new BitmapImage();
                            image.BeginInit();
                            image.CacheOption = BitmapCacheOption.OnLoad;
                            image.StreamSource = new MemoryStream(png);
                            image.EndInit();
                            Clipboard.SetImage(image);
                            ShowStatus("Image copied. Paste it anywhere.", false);
                        }
                        catch (Exception ex)
                        {
                            ShowStatus("Could not copy the image: " +
                                QuickWindow.FriendlyError(ex), true);
                        }
                        UpdateActionButtons();
                    });
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        ShowStatus("Could not copy the image: " +
                            QuickWindow.FriendlyError(ex), true);
                        UpdateActionButtons();
                    });
                }
            });
        }

        private void ExecuteStripMetadata()
        {
            if (_currentMeta == null || _isCleaning) return;
            string file = _currentMeta.FilePath;
            _isCleaning = true;
            _btnStrip.Content = "Cleaning…";
            UpdateActionButtons();

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string cleanPath = ImageEngine.StripMetadata(file);
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        _isCleaning = false;
                        _btnStrip.Content = "Privacy Clean";
                        UpdateActionButtons();
                        ShowStatus("Privacy clean complete: saved as '" +
                            Path.GetFileName(cleanPath) +
                            "' next to the original. Camera and location data removed.", false);
                    });
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        _isCleaning = false;
                        _btnStrip.Content = "Privacy Clean";
                        UpdateActionButtons();
                        ShowStatus("Could not clean metadata: " +
                            QuickWindow.FriendlyError(ex), true);
                    });
                }
            });
        }
    }
}
