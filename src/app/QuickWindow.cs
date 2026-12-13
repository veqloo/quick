using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using ShapePath = System.Windows.Shapes.Path;

namespace VeqloQuick
{
    public class BatchResult
    {
        public string SourcePath;
        public string OutputPath;
        public string Detail;
        public string Error;

        public bool Succeeded
        {
            get { return Error == null && OutputPath != null; }
        }
    }

    // Shared shell for Convert / Compress / Resize: header, file bar with
    // thumbnail, options area, footer state machine, real per-file progress,
    // cancellation between files, and partial-success reporting. Each action
    // window only supplies its options UI and its per-file operation.
    public abstract class QuickWindow : Window
    {
        protected enum WindowStateKind { Options, Processing, Completed, Error }

        protected List<string> InputFiles;
        protected ImageInfo PrimaryInfo;
        protected string InspectError;
        protected string CustomOutputDir;
        protected WindowStateKind State;

        private readonly string _title;
        private readonly string _subtitle;
        private readonly string _iconGeometry;
        private readonly string _primaryText;
        private readonly string _processingVerb;

        private StackPanel _contentStack;
        private Button _btnPrimary;
        private Button _btnSecondary;
        private Button _btnTertiary;
        private TextBlock _destinationLabel;

        private List<BatchResult> _results = new List<BatchResult>();
        private CancellationTokenSource _cancellation;
        private bool _closeAfterBatch;
        private bool _batchFinished;
        private bool _firstOptionsShow = true;
        private List<string> _batchFiles = new List<string>();
        private int _estimateGeneration;
        private System.Threading.Timer _estimateTimer;

        protected QuickWindow(List<string> files, string title, string subtitle,
            string iconGeometry, string primaryText, string processingVerb)
        {
            InputFiles = files != null ? new List<string>(files) : new List<string>();
            _title = title;
            _subtitle = subtitle;
            _iconGeometry = iconGeometry;
            _primaryText = primaryText;
            _processingVerb = processingVerb;
            State = WindowStateKind.Options;

            Title = "Veqlo Quick — " + title;
            Width = 500;
            MinWidth = 460;
            WpfTheme.ApplyToWindow(this);
            AllowDrop = true;

            // Remember the last destination folder (this computer
            // only, in the registry like the other choices). The
            // destination row always shows it and offers a reset,
            // so it can never quietly send files somewhere odd.
            string lastDir = UserSettings.GetString("LastOutputDir", "");
            if (!string.IsNullOrEmpty(lastDir) && Directory.Exists(lastDir))
                CustomOutputDir = lastDir;

            InspectPrimary();
            BuildLayout();
            ShowOptionsState();
            Loaded += delegate { Motion.MaterializeIn((FrameworkElement)Content); };

            DragOver += OnDragOver;
            Drop += OnDrop;
            Closing += OnClosing;
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape &&
                    (State == WindowStateKind.Completed || State == WindowStateKind.Error))
                {
                    Close();
                    e.Handled = true;
                }
            };
        }

        // --- What subclasses provide ---

        protected abstract void BuildOptions(StackPanel stack);

        // Called on the UI thread right before the batch starts, so subclasses
        // can snapshot option values the background thread will read.
        protected virtual void PrepareForBatch() { }

        protected virtual bool ValidateOptions(out string error)
        {
            error = null;
            return true;
        }

        // Runs on a background thread. Return the created file path.
        protected abstract string ProcessOne(string file, out string detail);

        protected virtual string CompletedTitle(int succeeded, int failed)
        {
            if (failed == 0)
                return succeeded == 1 ? "Done" : succeeded + " images done";
            return succeeded + " done, " + failed + " could not be processed";
        }

        protected virtual string CompletedSummary(List<BatchResult> results)
        {
            return null;
        }

        // --- Layout ---

        private void BuildLayout()
        {
            Grid root = new Grid { Margin = new Thickness(20, 22, 20, 16) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Header: large title like an iOS sheet, quiet subtitle.
            Grid header = new Grid { Margin = new Thickness(4, 0, 4, 20) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = HeaderTitle(),
                FontSize = WpfTheme.FontSizeTitle,
                FontWeight = FontWeights.Bold,
                FontFamily = WpfTheme.FontDisplay,
                Foreground = WpfTheme.BrushTextPrimary
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = _subtitle,
                FontSize = WpfTheme.FontSizeSubtitle,
                Foreground = WpfTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 16, 0)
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

            // Footer: floating capsule action bar above the grouped
            // content (the control layer), not a flat button row.
            Border floatingBar = WpfTheme.CreateFloatingBar();
            floatingBar.Margin = new Thickness(0, 16, 0, 0);

            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _btnTertiary = WpfTheme.CreateGhostButton("Show in folder");
            _btnTertiary.Visibility = Visibility.Collapsed;
            _btnTertiary.VerticalAlignment = VerticalAlignment.Center;
            _btnTertiary.Click += delegate { OnTertiaryClick(); };
            Grid.SetColumn(_btnTertiary, 0);
            footer.Children.Add(_btnTertiary);

            StackPanel rightButtons = new StackPanel { Orientation = Orientation.Horizontal };

            _btnSecondary = WpfTheme.CreateSecondaryButton("Cancel");
            _btnSecondary.Margin = new Thickness(0, 0, 8, 0);
            _btnSecondary.IsCancel = true;
            _btnSecondary.Click += delegate { OnSecondaryClick(); };
            rightButtons.Children.Add(_btnSecondary);

            _btnPrimary = WpfTheme.CreatePrimaryButton(_primaryText);
            _btnPrimary.IsDefault = true;
            _btnPrimary.Click += delegate { OnPrimaryClick(); };
            rightButtons.Children.Add(_btnPrimary);

            Grid.SetColumn(rightButtons, 2);
            footer.Children.Add(rightButtons);
            floatingBar.Child = footer;

            Grid.SetRow(floatingBar, 2);
            root.Children.Add(floatingBar);

            Content = root;
        }

        private string HeaderTitle()
        {
            if (InputFiles.Count > 1)
                return _title + " " + InputFiles.Count + " images";
            return _title + " image";
        }

        protected void InspectPrimary()
        {
            PrimaryInfo = null;
            InspectError = null;
            if (InputFiles.Count == 0)
            {
                InspectError = "No image files were provided. Right-click an image in File Explorer, or drop one here.";
                return;
            }
            try
            {
                PrimaryInfo = ImageEngine.Inspect(InputFiles[0]);
            }
            catch (Exception ex)
            {
                InspectError = FriendlyError(ex);
            }
        }

        // --- Options state ---

        protected void ShowOptionsState()
        {
            State = WindowStateKind.Options;
            _contentStack.Children.Clear();
            _contentStack.Children.Add(BuildFileBar());

            StackPanel options = new StackPanel();
            BuildOptions(options);
            _contentStack.Children.Add(options);

            _btnPrimary.Content = _primaryText;
            AutomationProperties.SetName(_btnPrimary, _primaryText);
            _btnPrimary.IsEnabled = PrimaryInfo != null || InputFiles.Count > 1;
            _btnSecondary.Content = "Cancel";
            AutomationProperties.SetName(_btnSecondary, "Cancel");
            _btnSecondary.IsEnabled = true;
            _btnSecondary.IsCancel = true;
            _btnSecondary.Visibility = Visibility.Visible;
            _btnTertiary.Visibility = Visibility.Collapsed;
            // First show is covered by the window materialize; a
            // second fade/translate under it just blurs the text.
            if (_firstOptionsShow) _firstOptionsShow = false;
            else Motion.StateIn(_contentStack);
        }

        private Border BuildFileBar()
        {
            // File group: white inset card, photo thumbnail, name
            // and facts, like the top group in Settings.
            Border bar = WpfTheme.CreateGroup();
            bar.Margin = new Thickness(0, 0, 0, 24);
            bar.Padding = new Thickness(14);
            Grid layers = new Grid();
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Thumbnail (or a quiet placeholder while it loads / if it fails)
            Border thumbBorder = new Border
            {
                Width = 56,
                Height = 56,
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(0),
                Background = WpfTheme.BrushSegmentTrack,
                Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = true
            };
            Image thumb = new Image
            {
                Width = 56,
                Height = 56,
                Stretch = Stretch.UniformToFill
            };
            thumb.Clip = new RectangleGeometry(new Rect(0, 0, 56, 56), 12, 12);
            thumbBorder.Child = thumb;
            Grid.SetColumn(thumbBorder, 0);
            grid.Children.Add(thumbBorder);

            if (InputFiles.Count > 0)
            {
                LoadThumbnailAsync(InputFiles[0], thumb);
            }

            StackPanel textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

            string nameLine;
            string metaLine;
            if (InputFiles.Count > 1)
            {
                long total = 0;
                foreach (string f in InputFiles)
                {
                    try { if (File.Exists(f)) total += new FileInfo(f).Length; } catch { }
                }
                nameLine = InputFiles.Count + " images selected";
                metaLine = ImageEngine.FormatBytes(total) + " total · drop images here to replace the selection";
            }
            else if (PrimaryInfo != null)
            {
                nameLine = PrimaryInfo.FileName;
                metaLine = string.Format("{0} · {1} × {2} px · {3}{4}",
                    PrimaryInfo.FormatName, PrimaryInfo.Width, PrimaryInfo.Height,
                    ImageEngine.FormatBytes(PrimaryInfo.FileSizeBytes),
                    PrimaryInfo.HasAlpha ? " · transparency" : "");
            }
            else
            {
                nameLine = InputFiles.Count == 1 ? Path.GetFileName(InputFiles[0]) : "No image selected";
                metaLine = InspectError ?? "";
            }

            TextBlock nameBlock = new TextBlock
            {
                Text = nameLine,
                ToolTip = InputFiles.Count == 1 ? InputFiles[0] : nameLine,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                FontFamily = WpfTheme.FontDisplay,
                Foreground = WpfTheme.BrushTextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            AutomationProperties.SetName(nameBlock, nameLine);
            textStack.Children.Add(nameBlock);
            textStack.Children.Add(WpfTheme.Tabular(new TextBlock
            {
                Text = metaLine,
                ToolTip = metaLine,
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = InspectError != null && PrimaryInfo == null
                    ? WpfTheme.BrushError : WpfTheme.BrushTextSecondary,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 3, 0, 0)
            }));

            // Anything a copy would change is said here, before the
            // person commits: animation flattened, pages kept,
            // codec missing. No surprises after the fact.
            if (PrimaryInfo != null && !string.IsNullOrEmpty(PrimaryInfo.Note))
            {
                TextBlock noteBlock = new TextBlock
                {
                    Text = PrimaryInfo.Note,
                    ToolTip = PrimaryInfo.Note,
                    FontSize = WpfTheme.FontSizeCaption,
                    Foreground = WpfTheme.BrushWarning,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0)
                };
                AutomationProperties.SetName(noteBlock, PrimaryInfo.Note);
                textStack.Children.Add(noteBlock);
            }

            Grid.SetColumn(textStack, 1);
            grid.Children.Add(textStack);
            layers.Children.Add(grid);
            bar.Child = layers;
            return bar;
        }

        private void LoadThumbnailAsync(string file, Image target)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    byte[] png = ImageEngine.GetThumbnailPngBytes(file, 156);
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        try
                        {
                            BitmapImage image = new BitmapImage();
                            image.BeginInit();
                            image.CacheOption = BitmapCacheOption.OnLoad;
                            image.StreamSource = new MemoryStream(png);
                            image.EndInit();
                            image.Freeze();
                            target.Source = image;
                        }
                        catch { }
                    });
                }
                catch { }
            });
        }

        // Destination row shared by all three actions.
        protected Grid CreateDestinationRow()
        {
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textStack.Children.Add(new TextBlock
            {
                Text = "Save to",
                FontSize = WpfTheme.FontSizeBody,
                FontWeight = FontWeights.Medium,
                Foreground = WpfTheme.BrushTextPrimary
            });
            _destinationLabel = new TextBlock
            {
                Text = string.IsNullOrEmpty(CustomOutputDir)
                    ? "Same folder as the original" : CustomOutputDir,
                ToolTip = string.IsNullOrEmpty(CustomOutputDir)
                    ? "Same folder as the original" : CustomOutputDir,
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 12, 0)
            };
            textStack.Children.Add(_destinationLabel);
            Grid.SetColumn(textStack, 0);
            grid.Children.Add(textStack);

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            Button reset = WpfTheme.CreateGhostButton("Same folder");
            reset.Visibility = string.IsNullOrEmpty(CustomOutputDir)
                ? Visibility.Collapsed : Visibility.Visible;
            AutomationProperties.SetName(reset,
                "Save in the same folder as the original");
            reset.Click += delegate
            {
                CustomOutputDir = null;
                UserSettings.SetString("LastOutputDir", "");
                _destinationLabel.Text = "Same folder as the original";
                _destinationLabel.ToolTip = "Same folder as the original";
                reset.Visibility = Visibility.Collapsed;
            };
            buttons.Children.Add(reset);

            Button browse = WpfTheme.CreateGhostButton("Change…");
            browse.VerticalAlignment = VerticalAlignment.Center;
            AutomationProperties.SetName(browse, "Choose destination folder");
            browse.Click += delegate
            {
                string picked = FolderPicker.PickFolder(this, "Choose where to save", CustomOutputDir);
                if (!string.IsNullOrEmpty(picked))
                {
                    CustomOutputDir = picked;
                    UserSettings.SetString("LastOutputDir", picked);
                    _destinationLabel.Text = picked;
                    _destinationLabel.ToolTip = picked;
                    reset.Visibility = Visibility.Visible;
                }
            };
            buttons.Children.Add(browse);

            Grid.SetColumn(buttons, 1);
            grid.Children.Add(buttons);
            return grid;
        }

        protected static Border Divider()
        {
            return WpfTheme.CreateHairline();
        }

        // Honest size estimate: encodes the first image for real, debounced,
        // and only applies the result if the options have not changed since.
        // Invalidate any pending estimate (e.g. a mode switch that
        // sets the label itself must not be overwritten later).
        protected void CancelEstimate()
        {
            _estimateGeneration++;
            if (_estimateTimer != null)
            {
                _estimateTimer.Dispose();
                _estimateTimer = null;
            }
        }

        protected void RequestEstimate(TextBlock label, Func<long> computeEstimate,
            Func<long, string> formatEstimate)
        {
            if (label == null || PrimaryInfo == null) return;
            int generation = ++_estimateGeneration;
            label.Text = "Estimating size…";

            // One reusable timer, re-armed per request. Dragging the
            // quality slider used to enqueue a full encode per tick;
            // now only the final value is ever computed, and the
            // generation is checked before computing, not just
            // before painting.
            if (_estimateTimer != null) _estimateTimer.Dispose();
            _estimateTimer = new System.Threading.Timer(delegate
            {
                if (generation != _estimateGeneration) return;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    if (generation != _estimateGeneration) return;
                    try
                    {
                        long size = computeEstimate();
                        Dispatcher.BeginInvoke((Action)delegate
                        {
                            if (generation == _estimateGeneration && State == WindowStateKind.Options)
                                label.Text = formatEstimate(size);
                        });
                    }
                    catch
                    {
                        Dispatcher.BeginInvoke((Action)delegate
                        {
                            if (generation == _estimateGeneration && State == WindowStateKind.Options)
                                label.Text = "";
                        });
                    }
                });
            }, null, 350, Timeout.Infinite);
        }

        // --- Batch processing ---

        private void OnPrimaryClick()
        {
            if (State == WindowStateKind.Options)
            {
                string error;
                if (!ValidateOptions(out error))
                {
                    MessageBox.Show(this, error, "Veqlo Quick",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                StartBatch();
            }
            else if (State == WindowStateKind.Completed || State == WindowStateKind.Error)
            {
                Close();
            }
        }

        private void OnSecondaryClick()
        {
            if (State == WindowStateKind.Options)
            {
                Close();
            }
            else if (State == WindowStateKind.Processing)
            {
                RequestCancel(false);
            }
            else if (State == WindowStateKind.Completed || State == WindowStateKind.Error)
            {
                // "Back" when there were failures, otherwise "Open file".
                if (CountFailed() > 0 || _results.Count < _batchFiles.Count)
                {
                    // Retry only what failed or never ran; reprocessing
                    // the successes just makes suffixed duplicates.
                    List<string> retry = new List<string>();
                    foreach (BatchResult r in _results)
                    {
                        if (!r.Succeeded) retry.Add(r.SourcePath);
                    }
                    foreach (string f in _batchFiles)
                    {
                        bool seen = false;
                        foreach (BatchResult r in _results)
                        {
                            if (r.SourcePath == f) { seen = true; break; }
                        }
                        if (!seen) retry.Add(f);
                    }
                    if (retry.Count > 0) InputFiles = retry;
                    InspectPrimary();
                    ShowOptionsState();
                }
                else
                {
                    OpenFirstResult();
                }
            }
        }

        private void OnTertiaryClick()
        {
            ShowFirstResultInFolder();
        }

        private int CountFailed()
        {
            int failed = 0;
            foreach (BatchResult r in _results) if (!r.Succeeded) failed++;
            return failed;
        }

        private int CountSucceeded()
        {
            int ok = 0;
            foreach (BatchResult r in _results) if (r.Succeeded) ok++;
            return ok;
        }

        private void StartBatch()
        {
            PrepareForBatch();
            State = WindowStateKind.Processing;
            _results = new List<BatchResult>();
            _cancellation = new CancellationTokenSource();
            _closeAfterBatch = false;
            _batchFinished = false;
            CancelEstimate();

            List<string> files = new List<string>(InputFiles);
            _batchFiles = files;
            CancellationToken token = _cancellation.Token;

            _contentStack.Children.Clear();

            StackPanel progressStack = new StackPanel { Margin = new Thickness(0, 34, 0, 18) };

            TextBlock status = new TextBlock
            {
                Text = _processingVerb + "…",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = WpfTheme.BrushTextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 0, 18)
            };
            AutomationProperties.SetLiveSetting(status,
                AutomationLiveSetting.Polite);
            progressStack.Children.Add(status);

            ModernProgressBarControl progress = new ModernProgressBarControl
            {
                Width = 340,
                HorizontalAlignment = HorizontalAlignment.Center,
                Minimum = 0,
                Maximum = Math.Max(1, files.Count),
                Value = 0
            };
            progressStack.Children.Add(progress);

            TextBlock count = new TextBlock
            {
                Text = files.Count > 1 ? "0 of " + files.Count : "",
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = WpfTheme.BrushTextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 0)
            };
            progressStack.Children.Add(WpfTheme.Tabular(count));
            _contentStack.Children.Add(progressStack);
            Motion.StateIn(_contentStack);

            _btnPrimary.Content = "Working…";
            AutomationProperties.SetName(_btnPrimary, "Working…");
            _btnPrimary.IsEnabled = false;
            _btnSecondary.Content = "Cancel";
            AutomationProperties.SetName(_btnSecondary, "Cancel");
            _btnSecondary.IsEnabled = true;
            _btnSecondary.Visibility = Visibility.Visible;
            _btnTertiary.Visibility = Visibility.Collapsed;

            ThreadPool.QueueUserWorkItem(delegate
            {
                foreach (string file in files)
                {
                    if (token.IsCancellationRequested) break;

                    string fileName = Path.GetFileName(file);
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        status.Text = _processingVerb + " " + fileName + "…";
                        status.ToolTip = file;
                    });

                    BatchResult result = new BatchResult { SourcePath = file };
                    try
                    {
                        string detail;
                        result.OutputPath = ProcessOne(file, out detail);
                        result.Detail = detail;
                    }
                    catch (Exception ex)
                    {
                        result.Error = FriendlyError(ex);
                    }
                    _results.Add(result);

                    int done = _results.Count;
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        progress.Value = done;
                        if (files.Count > 1)
                            count.Text = done + " of " + files.Count;
                    });
                }

                bool cancelled = token.IsCancellationRequested &&
                    _results.Count < files.Count;
                Dispatcher.BeginInvoke((Action)delegate
                {
                    _batchFinished = true;
                    if (_closeAfterBatch)
                    {
                        Close();
                        return;
                    }
                    // Let the bar actually reach full before the
                    // completed state replaces it.
                    progress.Value = files.Count;
                    System.Threading.Timer hold = null;
                    hold = new System.Threading.Timer(delegate
                    {
                        hold.Dispose();
                        Dispatcher.BeginInvoke((Action)delegate
                        {
                            if (State == WindowStateKind.Processing)
                                ShowCompletedState(cancelled);
                        });
                    }, null, 320, Timeout.Infinite);
                });
            });
        }

        private void RequestCancel(bool closeAfter)
        {
            if (_cancellation != null) _cancellation.Cancel();
            if (closeAfter) _closeAfterBatch = true;
            _btnSecondary.IsEnabled = false;
            _btnSecondary.Content = "Cancelling…";
            AutomationProperties.SetName(_btnSecondary, "Cancelling…");
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (State == WindowStateKind.Processing && !_batchFinished)
            {
                // Never kill a batch mid-file: cancel between files,
                // then close. Once finished, Close() must go through
                // (it used to re-enter here and cancel itself forever).
                e.Cancel = true;
                RequestCancel(true);
            }
        }

        // --- Completed / error states ---

        private void ShowCompletedState(bool cancelled)
        {
            int succeeded = CountSucceeded();
            int failed = CountFailed();
            State = succeeded > 0 ? WindowStateKind.Completed : WindowStateKind.Error;

            _contentStack.Children.Clear();

            StackPanel stack = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };

            bool allOk = failed == 0 && !cancelled;
            Border iconDisc = new Border
            {
                Width = 48,
                Height = 48,
                CornerRadius = new CornerRadius(24),
                Background = allOk ? WpfTheme.BrushSuccessMuted
                    : succeeded > 0 ? WpfTheme.BrushWarningMuted : WpfTheme.BrushErrorMuted,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14)
            };
            ShapePath icon = LucideIcons.CreatePath(
                allOk ? LucideIcons.Check : succeeded > 0 ? LucideIcons.Info : LucideIcons.X,
                allOk ? WpfTheme.BrushSuccess
                    : succeeded > 0 ? WpfTheme.BrushWarning : WpfTheme.BrushError,
                28, 2.4);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            iconDisc.Child = icon;
            stack.Children.Add(iconDisc);

            string title = cancelled
                ? "Cancelled"
                : CompletedTitle(succeeded, failed);
            TextBlock titleBlock = new TextBlock
            {
                Text = title,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                FontFamily = WpfTheme.FontDisplay,
                Foreground = WpfTheme.BrushTextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            };
            AutomationProperties.SetName(titleBlock, title);
            AutomationProperties.SetLiveSetting(titleBlock,
                AutomationLiveSetting.Polite);
            stack.Children.Add(titleBlock);

            string summary = CompletedSummary(_results);
            if (!string.IsNullOrEmpty(summary))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = summary,
                    FontSize = WpfTheme.FontSizeBody,
                    Foreground = WpfTheme.BrushTextSecondary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 14)
                });
            }

            // Result list: what was created, and what failed and why.
            Border card = WpfTheme.CreateGroup();
            card.Padding = new Thickness(0, 6, 0, 6);
            StackPanel list = new StackPanel();
            int shown = 0;
            foreach (BatchResult result in _results)
            {
                if (shown >= 8)
                {
                    list.Children.Add(new TextBlock
                    {
                        Text = "…and " + (_results.Count - shown) + " more",
                        FontSize = WpfTheme.FontSizeCaption,
                        Foreground = WpfTheme.BrushTextMuted,
                        Margin = new Thickness(0, 6, 0, 0)
                    });
                    break;
                }
                shown++;

                if (result.Succeeded)
                {
                    string line = Path.GetFileName(result.OutputPath);
                    if (!string.IsNullOrEmpty(result.Detail))
                        line += "  ·  " + result.Detail;
                    list.Children.Add(new TextBlock
                    {
                        Text = line,
                        ToolTip = result.OutputPath,
                        FontSize = 13,
                        Foreground = WpfTheme.BrushTextPrimary,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 5, 0, 5)
                    });
                }
                else
                {
                    list.Children.Add(new TextBlock
                    {
                        Text = Path.GetFileName(result.SourcePath) + " — " + result.Error,
                        FontSize = WpfTheme.FontSizeCaption,
                        Foreground = WpfTheme.BrushError,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 3, 0, 3)
                    });
                }
            }
            if (_results.Count == 0)
            {
                list.Children.Add(new TextBlock
                {
                    Text = "No files were processed.",
                    FontSize = WpfTheme.FontSizeCaption,
                    Foreground = WpfTheme.BrushTextSecondary
                });
            }
            card.Child = list;
            stack.Children.Add(card);

            // Undo, plainly: delete exactly the copies just made.
            // Originals are never in this list.
            if (succeeded > 0)
            {
                Button deleteCopies = WpfTheme.CreateGhostButton(
                    succeeded == 1
                        ? "Delete the copy just made"
                        : "Delete the " + succeeded + " copies just made");
                deleteCopies.HorizontalAlignment = HorizontalAlignment.Center;
                deleteCopies.Margin = new Thickness(0, 10, 0, 0);
                AutomationProperties.SetName(deleteCopies,
                    "Delete the copies just made. Originals are not touched.");
                TextBlock deleteStatus = new TextBlock
                {
                    FontSize = WpfTheme.FontSizeCaption,
                    Foreground = WpfTheme.BrushTextSecondary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Visibility = Visibility.Collapsed,
                    Margin = new Thickness(0, 6, 0, 0)
                };
                AutomationProperties.SetLiveSetting(deleteStatus,
                    AutomationLiveSetting.Polite);
                deleteCopies.Click += delegate
                {
                    int deleted = 0;
                    int kept = 0;
                    foreach (BatchResult result in _results)
                    {
                        if (!result.Succeeded) continue;
                        try
                        {
                            if (File.Exists(result.OutputPath))
                                File.Delete(result.OutputPath);
                            deleted++;
                        }
                        catch { kept++; }
                    }
                    deleteCopies.IsEnabled = false;
                    deleteStatus.Visibility = Visibility.Visible;
                    deleteStatus.Text = kept == 0
                        ? "Done — the " + (deleted == 1 ? "copy was" : deleted + " copies were") +
                          " deleted. Your originals were not touched."
                        : deleted + " deleted, " + kept + " could not be deleted " +
                          "(they may be open in another app).";
                    if (kept == 0)
                    {
                        _btnTertiary.Visibility = Visibility.Collapsed;
                        // Keep "Back" when some files failed: deleting
                        // the successes must not block retrying them.
                        if (CountFailed() == 0)
                            _btnSecondary.Visibility = Visibility.Collapsed;
                    }
                };
                stack.Children.Add(deleteCopies);
                stack.Children.Add(deleteStatus);
            }

            // Quiet brand corner: who made this, and the promise.
            TextBlock brand = new TextBlock
            {
                Text = "Veqlo Quick · simple software is a right · " +
                       "everything stayed on this computer",
                FontSize = WpfTheme.FontSizeSmall,
                Foreground = WpfTheme.BrushTextMuted,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 16, 0, 0)
            };
            stack.Children.Add(brand);

            _contentStack.Children.Add(stack);
            Motion.StateIn(_contentStack);
            Motion.Pop(iconDisc);

            _btnPrimary.Content = "Done";
            AutomationProperties.SetName(_btnPrimary, "Done");
            _btnPrimary.IsEnabled = true;

            if (failed > 0 || cancelled || _results.Count < _batchFiles.Count)
            {
                _btnSecondary.Content = "Back";
                AutomationProperties.SetName(_btnSecondary, "Back");
                _btnSecondary.Visibility = Visibility.Visible;
            }
            else if (succeeded == 1)
            {
                _btnSecondary.Content = "Open file";
                AutomationProperties.SetName(_btnSecondary, "Open file");
                _btnSecondary.Visibility = Visibility.Visible;
            }
            else
            {
                _btnSecondary.Visibility = Visibility.Collapsed;
            }
            _btnSecondary.IsEnabled = true;

            _btnSecondary.IsCancel = false;
            _btnTertiary.Content = "Show in folder";
            AutomationProperties.SetName(_btnTertiary, "Show in folder");
            _btnTertiary.Visibility = succeeded > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private BatchResult FirstSuccess()
        {
            foreach (BatchResult r in _results)
            {
                if (r.Succeeded) return r;
            }
            return null;
        }

        private void OpenFirstResult()
        {
            BatchResult result = FirstSuccess();
            if (result == null) return;
            try
            {
                Process.Start(new ProcessStartInfo(result.OutputPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open the file. " + FriendlyError(ex),
                    "Veqlo Quick", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ShowFirstResultInFolder()
        {
            BatchResult result = FirstSuccess();
            if (result == null) return;
            try
            {
                Process.Start("explorer.exe", "/select,\"" + result.OutputPath + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open File Explorer. " + FriendlyError(ex),
                    "Veqlo Quick", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // --- Drag & drop ---

        // Dropped files and folders become a file list. Folders
        // contribute the images directly inside them (not nested
        // subfolders — no surprise thousand-file batches). SVG is
        // let through so the window can explain itself instead of
        // silently ignoring the drop.
        public static List<string> ExpandDroppedPaths(string[] dropped)
        {
            List<string> files = new List<string>();
            if (dropped == null) return files;
            foreach (string path in dropped)
            {
                try
                {
                    if (Directory.Exists(path))
                    {
                        string[] inside = Directory.GetFiles(path);
                        Array.Sort(inside, StringComparer.OrdinalIgnoreCase);
                        foreach (string file in inside)
                        {
                            if (ImageEngine.IsSupportedExtension(file) &&
                                !files.Contains(file))
                                files.Add(file);
                        }
                    }
                    else if (File.Exists(path) &&
                             (ImageEngine.IsSupportedExtension(path) ||
                              ImageEngine.LooksLikeSvg(path)) &&
                             !files.Contains(path))
                    {
                        files.Add(path);
                    }
                }
                catch { }
            }
            return files;
        }

        private void OnDragOver(object sender, DragEventArgs e)
        {
            bool ok = false;
            if (State != WindowStateKind.Processing &&
                e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (paths != null)
                {
                    foreach (string p in paths)
                    {
                        if (Directory.Exists(p) ||
                            (File.Exists(p) &&
                             (ImageEngine.IsSupportedExtension(p) ||
                              ImageEngine.LooksLikeSvg(p))))
                        {
                            ok = true;
                            break;
                        }
                    }
                }
            }
            e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            if (State == WindowStateKind.Processing) return;
            string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dropped == null || dropped.Length == 0) return;

            List<string> files = ExpandDroppedPaths(dropped);
            if (files.Count == 0)
            {
                MessageBox.Show(this,
                    "No images in there. Veqlo Quick works with JPG, PNG, WebP, " +
                    "GIF, BMP, TIFF, ICO, and HEIC or AVIF when Windows has the codec. " +
                    "Folders contribute the images directly inside them.",
                    "Veqlo Quick", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            InputFiles = files;
            InspectPrimary();
            ShowOptionsState();
        }

        public static string FriendlyError(Exception ex)
        {
            return ImageEngine.FriendlyErrorMessage(ex);
        }
    }
}
