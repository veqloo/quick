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
        private bool _isCopying;
        private bool IsBusy { get { return _isCleaning || _isCopying; } }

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
        private Button _btnCopyFile;
        private Button _btnClose;

        public InspectWindow(List<string> files)
        {
            _inputFiles = files != null ? new List<string>(files) : new List<string>();
            Title = "Veqlo Quick — Image Details";
            Width = 500;
            MinWidth = 470;
            WpfTheme.ApplyToWindow(this);
            AllowDrop = true;

            BuildLayout();
            LoadCurrentFile();
            Loaded += delegate { Motion.MaterializeIn((FrameworkElement)Content); };

            DragOver += delegate(object sender, DragEventArgs e)
            {
                e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                    ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            Drop += delegate(object sender, DragEventArgs e)
            {
                if (IsBusy) return;
                string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (dropped == null || dropped.Length == 0) return;
                List<string> list = QuickWindow.ExpandDroppedPaths(dropped);
                if (list.Count == 0)
                {
                    MessageBox.Show(this,
                        "No images in there. Veqlo Quick works with JPG, PNG, WebP, " +
                        "GIF, BMP, TIFF, ICO, and HEIC or AVIF when Windows has the codec. " +
                        "Folders contribute the images directly inside them.",
                        "Veqlo Quick", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                _inputFiles = list;
                _currentIndex = 0;
                LoadCurrentFile();
            };
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Left) { NavigateFile(-1); e.Handled = true; }
                else if (e.Key == Key.Right) { NavigateFile(1); e.Handled = true; }
                else if (e.Key == Key.Escape && !IsBusy) { Close(); e.Handled = true; }
            };
            Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                // Never die mid-strip/copy: the background thread
                // would be killed with the process.
                if (IsBusy)
                {
                    e.Cancel = true;
                    ShowStatus("One moment — finishing the current action first.", false);
                }
            };
        }

        private void BuildLayout()
        {
            Grid root = new Grid { Margin = new Thickness(20, 22, 20, 16) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid header = new Grid { Margin = new Thickness(4, 0, 4, 20) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "Image details",
                FontSize = WpfTheme.FontSizeTitle,
                FontWeight = FontWeights.Bold,
                FontFamily = WpfTheme.FontDisplay,
                Foreground = WpfTheme.BrushTextPrimary
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "Size, camera data and location.",
                FontSize = WpfTheme.FontSizeSubtitle,
                Foreground = WpfTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 16, 0)
            });
            Grid.SetColumn(titleStack, 0);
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
            Border fileBar = WpfTheme.CreateGroup();
            fileBar.Padding = new Thickness(0, 0, 0, 14);
            fileBar.Margin = new Thickness(0, 0, 0, 24);
            fileBar.Padding = new Thickness(14);
            fileBar.BorderThickness = new Thickness(0, 0, 0, 1);
            fileBar.BorderBrush = WpfTheme.BrushSeparator;

            Grid fileGrid = new Grid();
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border thumbBorder = new Border
            {
                Width = 56,
                Height = 56,
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(1),
                BorderBrush = WpfTheme.BrushBorder,
                Background = WpfTheme.BrushSegmentTrack,
                Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = true
            };
            _thumbnail = new Image { Width = 56, Height = 56, Stretch = Stretch.UniformToFill };
            _thumbnail.Clip = new RectangleGeometry(new Rect(0, 0, 56, 56), 12, 12);
            thumbBorder.Child = _thumbnail;
            Grid.SetColumn(thumbBorder, 0);
            fileGrid.Children.Add(thumbBorder);

            StackPanel fileText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _fileHeader = new TextBlock
            {
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = WpfTheme.BrushTextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            fileText.Children.Add(_fileHeader);
            _fileMeta = new TextBlock
            {
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                TextTrimming = TextTrimming.CharacterEllipsis,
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
            _btnPrev = WpfTheme.CreateSecondaryButton("‹");
            _btnPrev.Width = 34;
            _btnPrev.MinWidth = 34;
            _btnPrev.Height = 34;
            _btnPrev.FontSize = 17;
            _btnPrev.Padding = new Thickness(0);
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

            _btnNext = WpfTheme.CreateSecondaryButton("›");
            _btnNext.Width = 34;
            _btnNext.MinWidth = 34;
            _btnNext.Height = 34;
            _btnNext.FontSize = 17;
            _btnNext.Padding = new Thickness(0);
            AutomationProperties.SetName(_btnNext, "Next image");
            _btnNext.Click += delegate { NavigateFile(1); };
            pager.Children.Add(_btnNext);

            Grid.SetColumn(pager, 2);
            fileGrid.Children.Add(pager);
            fileBar.Child = fileGrid;
            _contentStack.Children.Add(fileBar);

            _specsPanel = new StackPanel();
            _contentStack.Children.Add(_specsPanel);

            _statusLabel = WpfTheme.CreateSectionFooter("");
            _statusLabel.FontWeight = FontWeights.Medium;
            _statusLabel.Foreground = WpfTheme.BrushSuccess;
            _statusLabel.Visibility = Visibility.Collapsed;
            AutomationProperties.SetLiveSetting(_statusLabel,
                AutomationLiveSetting.Polite);
            _contentStack.Children.Add(_statusLabel);

            // Actions as a grouped list (Settings style), then a floating
            // bar with the single closing action.
            StackPanel actionsSection = new StackPanel { Margin = new Thickness(0, 18, 0, 0) };
            actionsSection.Children.Add(WpfTheme.CreateSectionLabel("Actions"));
            Border actionsGroup = WpfTheme.CreateGroup();
            StackPanel actionRows = new StackPanel();

            _btnStrip = new Button { Content = "Remove photo data", Style = WpfTheme.ListRowButtonStyle };
            _btnStrip.ToolTip = "Save a copy without camera or location metadata";
            Motion.AttachPressFeedback(_btnStrip, 0.99);
            AutomationProperties.SetName(_btnStrip, "Remove photo data");
            _btnStrip.Click += delegate { ExecuteStripMetadata(); };
            actionRows.Children.Add(_btnStrip);
            actionRows.Children.Add(WpfTheme.CreateHairline());

            _btnCopySpecs = new Button { Content = "Copy details", Style = WpfTheme.ListRowButtonStyle };
            Motion.AttachPressFeedback(_btnCopySpecs, 0.99);
            AutomationProperties.SetName(_btnCopySpecs, "Copy details");
            _btnCopySpecs.Click += delegate { ExecuteCopySpecs(); };
            actionRows.Children.Add(_btnCopySpecs);
            actionRows.Children.Add(WpfTheme.CreateHairline());

            _btnCopyImage = new Button { Content = "Copy image", Style = WpfTheme.ListRowButtonStyle };
            _btnCopyImage.ToolTip = "Copy the picture itself, full size, ready to paste";
            Motion.AttachPressFeedback(_btnCopyImage, 0.99);
            AutomationProperties.SetName(_btnCopyImage, "Copy image");
            _btnCopyImage.Click += delegate { ExecuteCopyImage(); };
            actionRows.Children.Add(_btnCopyImage);
            actionRows.Children.Add(WpfTheme.CreateHairline());

            _btnCopyFile = new Button { Content = "Copy file", Style = WpfTheme.ListRowButtonStyle };
            _btnCopyFile.ToolTip = "Copy the file itself, to paste into a folder or chat";
            Motion.AttachPressFeedback(_btnCopyFile, 0.99);
            AutomationProperties.SetName(_btnCopyFile, "Copy file");
            _btnCopyFile.Click += delegate { ExecuteCopyFile(); };
            actionRows.Children.Add(_btnCopyFile);

            actionsGroup.Child = actionRows;
            actionsSection.Children.Add(actionsGroup);
            _contentStack.Children.Add(actionsSection);

            Border floatingBar = WpfTheme.CreateFloatingBar();
            floatingBar.Margin = new Thickness(0, 16, 0, 0);
            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Quiet brand corner: who made this, the promise, and
            // the one place a link is natural.
            StackPanel brandStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            TextBlock footerNote = new TextBlock
            {
                Text = "Veqlo · simple software is a right · ",
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            brandStack.Children.Add(footerNote);
            Button brandLink = WpfTheme.CreateGhostButton("veqlo.me");
            brandLink.MinWidth = 0;
            brandLink.Height = 32;
            brandLink.Padding = new Thickness(4, 0, 4, 0);
            brandLink.FontSize = WpfTheme.FontSizeCaption;
            brandLink.ToolTip = "Open veqlo.me in your browser";
            AutomationProperties.SetName(brandLink, "Open veqlo.me in your browser");
            brandLink.Click += delegate
            {
                try
                {
                    System.Diagnostics.Process.Start(
                        new System.Diagnostics.ProcessStartInfo("https://veqlo.me")
                        { UseShellExecute = true });
                }
                catch
                {
                    ShowStatus("Could not open the browser. The address is veqlo.me.", true);
                }
            };
            brandStack.Children.Add(brandLink);
            Grid.SetColumn(brandStack, 0);
            footer.Children.Add(brandStack);

            _btnClose = WpfTheme.CreatePrimaryButton("Close");
            _btnClose.IsDefault = true;
            _btnClose.IsCancel = true;
            _btnClose.Click += delegate { Close(); };
            Grid.SetColumn(_btnClose, 2);
            footer.Children.Add(_btnClose);
            floatingBar.Child = footer;

            Grid.SetRow(floatingBar, 2);
            root.Children.Add(floatingBar);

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
                _fileHeader.ToolTip = filePath;
                AutomationProperties.SetName(_fileHeader, _currentMeta.FileName);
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
                Border errorCard = WpfTheme.CreateGroup();
                errorCard.Padding = new Thickness(0, 4, 0, 4);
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
            bool enabled = _currentMeta != null && !IsBusy;
            _btnPrev.IsEnabled = !IsBusy && _inputFiles.Count > 1 && _currentIndex > 0;
            _btnNext.IsEnabled = !IsBusy && _inputFiles.Count > 1 &&
                _currentIndex < _inputFiles.Count - 1;
            _btnStrip.IsEnabled = enabled;
            _btnCopySpecs.IsEnabled = enabled;
            _btnCopyImage.IsEnabled = enabled;
            if (_btnCopyFile != null) _btnCopyFile.IsEnabled = enabled;
            if (!_isCleaning)
            {
                _btnStrip.Content = _inputFiles.Count > 1
                    ? "Remove photo data from all " + _inputFiles.Count
                    : "Remove photo data";
                AutomationProperties.SetName(_btnStrip,
                    (string)_btnStrip.Content);
            }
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
            if (IsBusy || _inputFiles.Count == 0) return;
            int next = _currentIndex + delta;
            if (next < 0 || next >= _inputFiles.Count) return;
            _currentIndex = next;
            LoadCurrentFile();
        }

        private void RenderSpecs()
        {
            _specsPanel.Children.Clear();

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
            if (_currentMeta.IsAnimated)
                techRows.Add(new SpecRow("Animation",
                    _currentMeta.FrameCount > 1
                        ? _currentMeta.FrameCount + " frames"
                        : "Animated"));
            if (_currentMeta.PageCount > 1)
                techRows.Add(new SpecRow("Pages",
                    _currentMeta.PageCount + " pages"));
            if (!string.IsNullOrEmpty(_currentMeta.IconSizes))
                techRows.Add(new SpecRow("Icon sizes",
                    _currentMeta.IconSizes + " px"));
            if (_currentMeta.HasColorProfile)
                techRows.Add(new SpecRow("Colour profile",
                    "Embedded — copies are saved as standard sRGB"));
            if (!string.IsNullOrEmpty(_currentMeta.Note))
                techRows.Add(new SpecRow("Good to know", _currentMeta.Note));
            if (!string.IsNullOrEmpty(_currentMeta.Orientation))
                techRows.Add(new SpecRow("Orientation", _currentMeta.Orientation));
            if (!string.IsNullOrEmpty(_currentMeta.ModifiedDate))
                techRows.Add(new SpecRow("Modified", _currentMeta.ModifiedDate));

            _specsPanel.Children.Add(CreateSpecSection("Image", techRows));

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

            StackPanel exifSection = CreateSpecSection("Camera & privacy", exifRows);
            exifSection.Margin = new Thickness(0, 22, 0, 0);
            _specsPanel.Children.Add(exifSection);

            if (hasGps)
            {
                Border warning = new Border
                {
                    Background = WpfTheme.BrushWarningMuted,
                    CornerRadius = new CornerRadius(WpfTheme.RadiusCard),
                    Padding = new Thickness(14, 12, 16, 12),
                    Margin = new Thickness(0, 16, 0, 0)
                };
                Grid warnGrid = new Grid();
                warnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                warnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                ShapePath shield = LucideIcons.CreatePath(
                    LucideIcons.Shield, WpfTheme.BrushWarning, 20, 1.8);
                shield.Margin = new Thickness(0, 1, 12, 0);
                shield.VerticalAlignment = VerticalAlignment.Top;
                Grid.SetColumn(shield, 0);
                warnGrid.Children.Add(shield);
                TextBlock warnText = new TextBlock
                {
                    Text = "This photo contains GPS location data. Use Remove photo data " +
                           "before sharing it if you do not want people to know where it was taken.",
                    FontSize = 13,
                    Foreground = WpfTheme.BrushTextPrimary,
                    TextWrapping = TextWrapping.Wrap
                };
                Grid.SetColumn(warnText, 1);
                warnGrid.Children.Add(warnText);
                warning.Child = warnGrid;
                _specsPanel.Children.Add(warning);
            }
        }

        // One grouped section: uppercase header + inset list rows with
        // label left, value right, hairlines between (never after last).
        private StackPanel CreateSpecSection(string title, List<SpecRow> rows)
        {
            StackPanel section = new StackPanel();
            section.Children.Add(WpfTheme.CreateSectionLabel(title));

            Border group = WpfTheme.CreateGroup();
            StackPanel stack = new StackPanel();

            for (int i = 0; i < rows.Count; i++)
            {
                SpecRow row = rows[i];
                Grid rowGrid = new Grid { MinHeight = 24 };
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });

                TextBlock label = new TextBlock
                {
                    Text = row.Label,
                    FontSize = WpfTheme.FontSizeBody,
                    Foreground = WpfTheme.BrushTextPrimary,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 16, 0)
                };
                Grid.SetColumn(label, 0);
                rowGrid.Children.Add(label);

                TextBlock value = new TextBlock
                {
                    Text = row.Value,
                    FontSize = WpfTheme.FontSizeBody,
                    Foreground = WpfTheme.BrushTextSecondary,
                    TextAlignment = TextAlignment.Right,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(value, 1);
                rowGrid.Children.Add(value);

                stack.Children.Add(WpfTheme.PadRow(rowGrid, 8));
                if (i < rows.Count - 1)
                    stack.Children.Add(WpfTheme.CreateHairline());
            }

            group.Child = stack;
            section.Children.Add(group);
            return section;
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
            if (_currentMeta == null || IsBusy) return;
            string file = _currentMeta.FilePath;
            int width = _currentMeta.Width;
            int height = _currentMeta.Height;
            _isCopying = true;
            UpdateActionButtons();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    // Full size, never silently shrunk. Both the PNG
                    // form (keeps transparency, most modern apps) and
                    // the classic bitmap form go on the clipboard.
                    byte[] png = ImageEngine.GetPngBytes(file);
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        try
                        {
                            BitmapImage image = new BitmapImage();
                            image.BeginInit();
                            image.CacheOption = BitmapCacheOption.OnLoad;
                            image.StreamSource = new MemoryStream(png);
                            image.EndInit();

                            DataObject data = new DataObject();
                            data.SetData("PNG", new MemoryStream(png));
                            data.SetImage(image);
                            Clipboard.SetDataObject(data, true);
                            ShowStatus(string.Format(
                                "Image copied at full size ({0} × {1}). Paste it anywhere.",
                                width, height), false);
                        }
                        catch (Exception ex)
                        {
                            ShowStatus("Could not copy the image: " +
                                QuickWindow.FriendlyError(ex), true);
                        }
                        _isCopying = false;
                        UpdateActionButtons();
                    });
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        ShowStatus("Could not copy the image: " +
                            QuickWindow.FriendlyError(ex), true);
                        _isCopying = false;
                        UpdateActionButtons();
                    });
                }
            });
        }

        private void ExecuteCopyFile()
        {
            if (_currentMeta == null || IsBusy) return;
            try
            {
                System.Collections.Specialized.StringCollection files =
                    new System.Collections.Specialized.StringCollection();
                files.Add(_currentMeta.FilePath);
                Clipboard.SetFileDropList(files);
                ShowStatus("File copied. Paste it into a folder or a chat.", false);
            }
            catch (Exception ex)
            {
                ShowStatus("Could not copy the file: " +
                    QuickWindow.FriendlyError(ex), true);
            }
        }

        private void ExecuteStripMetadata()
        {
            if (_currentMeta == null || _isCleaning) return;
            // One image: clean it. Several selected: clean them all,
            // and report honestly which ones worked.
            List<string> files = new List<string>(_inputFiles);
            _isCleaning = true;
            _btnStrip.Content = "Cleaning…";
            UpdateActionButtons();

            ThreadPool.QueueUserWorkItem(delegate
            {
                int cleaned = 0;
                List<string> failures = new List<string>();
                string lastCleanPath = null;
                foreach (string file in files)
                {
                    try
                    {
                        lastCleanPath = ImageEngine.StripMetadata(file);
                        cleaned++;
                    }
                    catch (Exception ex)
                    {
                        failures.Add(Path.GetFileName(file) + " — " +
                                     QuickWindow.FriendlyError(ex));
                    }
                }

                Dispatcher.BeginInvoke((Action)delegate
                {
                    _isCleaning = false;
                    UpdateActionButtons();
                    if (files.Count == 1 && cleaned == 1)
                    {
                        ShowStatus("Saved as '" + Path.GetFileName(lastCleanPath) +
                            "' next to the original. Camera and location data removed. " +
                            "The original was not changed.", false);
                    }
                    else if (failures.Count == 0)
                    {
                        ShowStatus(cleaned + " clean copies saved next to the " +
                            "originals, without camera or location data. " +
                            "Originals were not changed.", false);
                    }
                    else
                    {
                        ShowStatus(cleaned + " cleaned, " + failures.Count +
                            " could not be cleaned: " +
                            string.Join(" ", failures.ToArray()), true);
                    }
                });
            });
        }
    }
}
