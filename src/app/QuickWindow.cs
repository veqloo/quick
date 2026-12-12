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
        private int _estimateGeneration;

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
            Width = 560;
            MinWidth = 520;
            WpfTheme.ApplyToWindow(this);
            AllowDrop = true;

            InspectPrimary();
            BuildLayout();
            ShowOptionsState();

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
            Grid root = new Grid { Margin = new Thickness(28, 24, 28, 24) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Header: tinted icon disc + title + subtitle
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
            ShapePath icon = LucideIcons.CreatePath(_iconGeometry, WpfTheme.BrushAccent, 20, 1.8);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            iconDisc.Child = icon;
            Grid.SetColumn(iconDisc, 0);
            header.Children.Add(iconDisc);

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = HeaderTitle(),
                FontSize = WpfTheme.FontSizeTitle,
                FontWeight = FontWeights.SemiBold,
                FontFamily = WpfTheme.FontDisplay,
                Foreground = WpfTheme.BrushTextPrimary
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = _subtitle,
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

            // Footer
            Grid footer = new Grid { Margin = new Thickness(0, 18, 0, 0) };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _btnTertiary = WpfTheme.CreateGhostButton("Show in Folder");
            _btnTertiary.Visibility = Visibility.Collapsed;
            _btnTertiary.Click += delegate { OnTertiaryClick(); };
            Grid.SetColumn(_btnTertiary, 0);
            footer.Children.Add(_btnTertiary);

            StackPanel rightButtons = new StackPanel { Orientation = Orientation.Horizontal };

            _btnSecondary = WpfTheme.CreateSecondaryButton("Cancel");
            _btnSecondary.Margin = new Thickness(0, 0, 10, 0);
            _btnSecondary.IsCancel = true;
            _btnSecondary.Click += delegate { OnSecondaryClick(); };
            rightButtons.Children.Add(_btnSecondary);

            _btnPrimary = WpfTheme.CreatePrimaryButton(_primaryText);
            _btnPrimary.IsDefault = true;
            _btnPrimary.Click += delegate { OnPrimaryClick(); };
            rightButtons.Children.Add(_btnPrimary);

            Grid.SetColumn(rightButtons, 2);
            footer.Children.Add(rightButtons);

            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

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
            _btnPrimary.IsEnabled = PrimaryInfo != null || InputFiles.Count > 1;
            _btnSecondary.Content = "Cancel";
            _btnSecondary.IsEnabled = true;
            _btnSecondary.IsCancel = true;
            _btnSecondary.Visibility = Visibility.Visible;
            _btnTertiary.Visibility = Visibility.Collapsed;
        }

        private Border BuildFileBar()
        {
            Border bar = WpfTheme.CreateCard();
            bar.Padding = new Thickness(12, 10, 14, 10);
            bar.Margin = new Thickness(0, 0, 0, 16);

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Thumbnail (or a quiet placeholder while it loads / if it fails)
            Border thumbBorder = new Border
            {
                Width = 46,
                Height = 46,
                CornerRadius = new CornerRadius(12),
                Background = WpfTheme.BrushControlFill,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = true
            };
            Image thumb = new Image
            {
                Width = 46,
                Height = 46,
                Stretch = Stretch.UniformToFill
            };
            thumb.Clip = new RectangleGeometry(new Rect(0, 0, 46, 46), 12, 12);
            thumbBorder.Child = thumb;
            Grid.SetColumn(thumbBorder, 0);
            grid.Children.Add(thumbBorder);

            if (InputFiles.Count > 0)
                LoadThumbnailAsync(InputFiles[0], thumb);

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

            textStack.Children.Add(new TextBlock
            {
                Text = nameLine,
                FontSize = WpfTheme.FontSizeBody,
                FontWeight = FontWeights.SemiBold,
                Foreground = WpfTheme.BrushTextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            textStack.Children.Add(new TextBlock
            {
                Text = metaLine,
                FontSize = WpfTheme.FontSizeCaption,
                Foreground = InspectError != null && PrimaryInfo == null
                    ? WpfTheme.BrushError : WpfTheme.BrushTextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });

            Grid.SetColumn(textStack, 1);
            grid.Children.Add(textStack);
            bar.Child = grid;
            return bar;
        }

        private void LoadThumbnailAsync(string file, Image target)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    byte[] png = ImageEngine.GetThumbnailPngBytes(file, 138);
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
                Foreground = WpfTheme.BrushTextPrimary
            });
            _destinationLabel = new TextBlock
            {
                Text = string.IsNullOrEmpty(CustomOutputDir)
                    ? "Same folder as the original" : CustomOutputDir,
                FontSize = WpfTheme.FontSizeSmall,
                Foreground = WpfTheme.BrushTextSecondary,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 12, 0)
            };
            textStack.Children.Add(_destinationLabel);
            Grid.SetColumn(textStack, 0);
            grid.Children.Add(textStack);

            Button browse = WpfTheme.CreateGhostButton("Change…");
            browse.VerticalAlignment = VerticalAlignment.Center;
            AutomationProperties.SetName(browse, "Choose destination folder");
            browse.Click += delegate
            {
                string picked = FolderPicker.PickFolder(this, "Choose where to save", CustomOutputDir);
                if (!string.IsNullOrEmpty(picked))
                {
                    CustomOutputDir = picked;
                    _destinationLabel.Text = picked;
                }
            };
            Grid.SetColumn(browse, 1);
            grid.Children.Add(browse);
            return grid;
        }

        protected static Border Divider()
        {
            return new Border
            {
                Height = 1,
                Background = WpfTheme.BrushBorder,
                Margin = new Thickness(0, 12, 0, 12)
            };
        }

        // Honest size estimate: encodes the first image for real, debounced,
        // and only applies the result if the options have not changed since.
        protected void RequestEstimate(TextBlock label, Func<long> computeEstimate,
            Func<long, string> formatEstimate)
        {
            if (label == null || PrimaryInfo == null) return;
            int generation = ++_estimateGeneration;
            label.Text = "Estimating size…";

            System.Threading.Timer timer = null;
            timer = new System.Threading.Timer(delegate
            {
                timer.Dispose();
                ThreadPool.QueueUserWorkItem(delegate
                {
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
                // "Back" when there were failures, otherwise "Open File".
                if (CountFailed() > 0)
                {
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

            List<string> files = new List<string>(InputFiles);
            CancellationToken token = _cancellation.Token;

            _contentStack.Children.Clear();

            StackPanel progressStack = new StackPanel { Margin = new Thickness(0, 26, 0, 10) };

            TextBlock status = new TextBlock
            {
                Text = _processingVerb + "…",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = WpfTheme.BrushTextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 18)
            };
            progressStack.Children.Add(status);

            ModernProgressBarControl progress = new ModernProgressBarControl
            {
                Width = 400,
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
            progressStack.Children.Add(count);
            _contentStack.Children.Add(progressStack);

            _btnPrimary.Content = "Working…";
            _btnPrimary.IsEnabled = false;
            _btnSecondary.Content = "Cancel";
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

                bool cancelled = token.IsCancellationRequested;
                Dispatcher.BeginInvoke((Action)delegate
                {
                    if (_closeAfterBatch)
                    {
                        Close();
                        return;
                    }
                    ShowCompletedState(cancelled);
                });
            });
        }

        private void RequestCancel(bool closeAfter)
        {
            if (_cancellation != null) _cancellation.Cancel();
            if (closeAfter) _closeAfterBatch = true;
            _btnSecondary.IsEnabled = false;
            _btnSecondary.Content = "Cancelling…";
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (State == WindowStateKind.Processing)
            {
                // Never kill a batch mid-file: cancel between files, then close.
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
                Width = 52,
                Height = 52,
                CornerRadius = new CornerRadius(26),
                Background = allOk ? WpfTheme.BrushSuccessMuted
                    : succeeded > 0 ? WpfTheme.BrushWarningMuted : WpfTheme.BrushErrorMuted,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14)
            };
            ShapePath icon = LucideIcons.CreatePath(
                allOk ? LucideIcons.Check : succeeded > 0 ? LucideIcons.Info : LucideIcons.X,
                allOk ? WpfTheme.BrushSuccess
                    : succeeded > 0 ? WpfTheme.BrushWarning : WpfTheme.BrushError,
                24, 2.2);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            iconDisc.Child = icon;
            stack.Children.Add(iconDisc);

            string title = cancelled
                ? "Cancelled"
                : CompletedTitle(succeeded, failed);
            stack.Children.Add(new TextBlock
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
            });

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
            Border card = WpfTheme.CreateCard();
            card.Padding = new Thickness(16, 12, 16, 12);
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
                        FontSize = WpfTheme.FontSizeCaption,
                        Foreground = WpfTheme.BrushTextPrimary,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 3, 0, 3)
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
            _contentStack.Children.Add(stack);

            _btnPrimary.Content = "Done";
            _btnPrimary.IsEnabled = true;

            if (failed > 0 || cancelled)
            {
                _btnSecondary.Content = "Back";
                _btnSecondary.Visibility = Visibility.Visible;
            }
            else if (succeeded == 1)
            {
                _btnSecondary.Content = "Open File";
                _btnSecondary.Visibility = Visibility.Visible;
            }
            else
            {
                _btnSecondary.Visibility = Visibility.Collapsed;
            }
            _btnSecondary.IsEnabled = true;

            _btnSecondary.IsCancel = false;
            _btnTertiary.Content = "Show in Folder";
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

        private void OnDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            if (State == WindowStateKind.Processing) return;
            string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dropped == null || dropped.Length == 0) return;

            List<string> files = new List<string>();
            foreach (string path in dropped)
            {
                if (File.Exists(path) && !files.Contains(path)) files.Add(path);
            }
            if (files.Count == 0) return;

            InputFiles = files;
            InspectPrimary();
            ShowOptionsState();
        }

        public static string FriendlyError(Exception ex)
        {
            if (ex is FileNotFoundException)
                return "The file could not be found. It may have been moved or deleted.";
            if (ex is UnauthorizedAccessException)
                return "Windows did not allow writing there. Try a different destination folder.";
            if (ex is DirectoryNotFoundException)
                return "The destination folder does not exist anymore.";
            if (ex is IOException)
                return "The file could not be written. It may be open in another app, or the disk may be full.";
            if (ex is OutOfMemoryException)
                return "This image is too large to process on this computer.";
            if (ex is InvalidOperationException || ex is ArgumentException ||
                ex is NotSupportedException)
                return ex.Message;
            return "Something went wrong while processing this image.";
        }
    }
}
