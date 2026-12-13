using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace VeqloQuick
{
    public class Program : Application
    {
        public const string Version = "1.3.0";

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);
        private const int AttachParentProcess = -1;

        [STAThread]
        public static int Main(string[] args)
        {
            WicImageDecoder.Install();
            Options options = Options.Parse(args);

            if (options.ShowVersion)
            {
                AttachConsole(AttachParentProcess);
                Console.WriteLine("Veqlo Quick " + Version);
                return 0;
            }

            if (options.Headless)
            {
                return RunHeadless(options);
            }

            if (options.InputFiles.Count == 0)
            {
                MessageBox.Show(
                    "Veqlo Quick lives in the File Explorer right-click menu.\n\n" +
                    "Right-click any image (JPG, PNG, WebP, GIF, BMP, TIFF, ICO, " +
                    "and HEIC or AVIF when Windows has the codec) and choose " +
                    "Veqlo Quick, then Convert, Compress, Resize or Inspect details.\n\n" +
                    "Everything happens on this computer. No account, no uploads, " +
                    "no tracking. Simple software is a right.\n\n" +
                    "— Veqlo, veqlo.me",
                    "Veqlo Quick",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return 0;
            }

            Program app = new Program();
            app.DispatcherUnhandledException += delegate(object sender,
                System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(
                    "Something went wrong, but your original files were not changed.\n\n" +
                    QuickWindow.FriendlyError(e.Exception),
                    "Veqlo Quick",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                e.Handled = true;
            };

            Window mainWindow;
            try
            {
            switch (options.Action)
            {
                case "compress":
                    mainWindow = new CompressWindow(options.InputFiles);
                    break;
                case "resize":
                    mainWindow = new ResizeWindow(options.InputFiles);
                    break;
                case "inspect":
                    mainWindow = new InspectWindow(options.InputFiles);
                    break;
                default:
                    mainWindow = new ConvertWindow(options.InputFiles);
                    break;
            }

            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Veqlo Quick could not open that image.\n\n" +
                    QuickWindow.FriendlyError(ex),
                    "Veqlo Quick",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return 1;
            }

            app.Run(mainWindow);
            return 0;
        }

        // Command-line mode for scripts and automation:
        //   VeqloQuick.exe convert  --headless --to png  --input a.jpg [--input b.jpg]
        //   VeqloQuick.exe compress --headless --quality 75 --input a.jpg
        //   VeqloQuick.exe compress --headless --target-kb 500 --input a.jpg
        //   VeqloQuick.exe resize   --headless --width 800 --height 600 --fit fit --input a.jpg
        //   VeqloQuick.exe inspect  --headless --input a.jpg
        // Exit code 0 = everything worked, 1 = at least one file failed,
        // 2 = bad arguments. Created paths are printed, one per line.
        private static int RunHeadless(Options options)
        {
            AttachConsole(AttachParentProcess);

            if (options.InputFiles.Count == 0)
            {
                Console.Error.WriteLine("No input files. Use --input <path> (repeatable).");
                return 2;
            }

            int failures = 0;
            foreach (string file in options.InputFiles)
            {
                try
                {
                    string output = RunHeadlessOne(options, file);
                    if (output != null) Console.WriteLine(output);
                }
                catch (Exception ex)
                {
                    failures++;
                    Console.Error.WriteLine(Path.GetFileName(file) + ": " +
                        QuickWindow.FriendlyError(ex));
                }
            }

            return failures == 0 ? 0 : 1;
        }

        private static string RunHeadlessOne(Options options, string file)
        {
            switch (options.Action)
            {
                case "convert":
                {
                    ImageFormatType target;
                    if (!TryParseFormat(options.ToFormat, out target))
                        throw new ArgumentException(
                            "Use --to with one of: jpg, png, webp, gif, bmp, tiff, ico. " +
                            "HEIC and AVIF can be opened but not saved.");
                    return ImageEngine.Convert(file, target, options.Quality,
                        !options.FlattenAlpha, options.OutputDir);
                }
                case "strip":
                {
                    return ImageEngine.StripMetadata(file, options.OutputDir);
                }
                case "compress":
                {
                    long originalSize;
                    long newSize;
                    if (options.TargetKb > 0)
                    {
                        return ImageEngine.CompressToTargetSize(file,
                            options.TargetKb * 1024L, !options.KeepMetadata,
                            out originalSize, out newSize, options.OutputDir);
                    }
                    return ImageEngine.Compress(file, options.Quality,
                        !options.KeepMetadata, out originalSize, out newSize,
                        options.OutputDir);
                }
                case "resize":
                {
                    if (options.Width <= 0 || options.Height <= 0)
                        throw new ArgumentException(
                            "Use --width and --height in pixels.");
                    ResizeFitMode fitMode;
                    if (!TryParseFitMode(options.Fit, out fitMode))
                        throw new ArgumentException("Use --fit with one of: fit, fill, stretch.");
                    int resultW;
                    int resultH;
                    return ImageEngine.Resize(file, options.Width, options.Height,
                        fitMode, options.AutoSwap, options.PreventUpscale,
                        out resultW, out resultH, options.OutputDir);
                }
                case "inspect":
                {
                    ImageMetadata meta = ImageEngine.GetMetadata(file);
                    Console.WriteLine(string.Format(
                        "{0}: {1}, {2}x{3}, {4}{5}{6}",
                        meta.FileName, meta.FormatName, meta.Width, meta.Height,
                        ImageEngine.FormatBytes(meta.FileSizeBytes),
                        string.IsNullOrEmpty(meta.GpsCoordinates)
                            ? "" : ", GPS " + meta.GpsCoordinates,
                        string.IsNullOrEmpty(meta.Note)
                            ? "" : ". " + meta.Note));
                    return null;
                }
                default:
                    throw new ArgumentException("Unknown action: " + options.Action);
            }
        }

        private static bool TryParseFormat(string text, out ImageFormatType format)
        {
            format = ImageFormatType.Unknown;
            if (string.IsNullOrEmpty(text)) return false;
            switch (text.Trim().TrimStart('.').ToLowerInvariant())
            {
                case "jpg":
                case "jpeg": format = ImageFormatType.Jpeg; return true;
                case "png": format = ImageFormatType.Png; return true;
                case "webp": format = ImageFormatType.WebP; return true;
                case "bmp": format = ImageFormatType.Bmp; return true;
                case "tif":
                case "tiff": format = ImageFormatType.Tiff; return true;
                case "ico": format = ImageFormatType.Ico; return true;
                case "gif": format = ImageFormatType.Gif; return true;
                default: return false;
            }
        }

        private static bool TryParseFitMode(string text, out ResizeFitMode fitMode)
        {
            fitMode = ResizeFitMode.Fit;
            if (string.IsNullOrEmpty(text)) return true;
            switch (text.Trim().ToLowerInvariant())
            {
                case "fit": fitMode = ResizeFitMode.Fit; return true;
                case "fill": fitMode = ResizeFitMode.Fill; return true;
                case "stretch": fitMode = ResizeFitMode.Stretch; return true;
                default: return false;
            }
        }

        private class Options
        {
            public string Action = "convert";
            public List<string> InputFiles = new List<string>();
            public bool Headless;
            public bool ShowVersion;
            public string ToFormat;
            public int Quality = 90;
            public long TargetKb;
            public int Width;
            public int Height;
            public string Fit;
            public string OutputDir;
            public bool FlattenAlpha;
            public bool KeepMetadata;
            public bool AutoSwap = true;
            public bool PreventUpscale;

            public static Options Parse(string[] args)
            {
                Options options = new Options();
                bool actionSeen = false;

                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    string lower = arg.ToLowerInvariant();

                    if (!actionSeen && (lower == "convert" || lower == "compress" ||
                        lower == "resize" || lower == "inspect" ||
                        lower == "strip" || lower == "clean" ||
                        lower == "details" || lower == "info"))
                    {
                        options.Action = (lower == "details" || lower == "info")
                            ? "inspect"
                            : (lower == "clean" ? "strip" : lower);
                        actionSeen = true;
                    }
                    else if (lower == "--input" && i + 1 < args.Length)
                    {
                        AddInput(options, args[++i]);
                    }
                    else if (lower == "--input-list" && i + 1 < args.Length)
                    {
                        // One path per line (UTF-8). Used by the shell extension
                        // when a huge selection would overflow the command line.
                        string listPath = args[++i];
                        try
                        {
                            foreach (string line in File.ReadAllLines(listPath))
                            {
                                string trimmed = line.Trim();
                                if (trimmed.Length > 0) AddInput(options, trimmed);
                            }
                            try { File.Delete(listPath); } catch { }
                        }
                        catch { }
                    }
                    else if (lower == "--headless" || lower == "--cli")
                    {
                        options.Headless = true;
                    }
                    else if (lower == "--version" || lower == "-v")
                    {
                        options.ShowVersion = true;
                    }
                    else if (lower == "--to" && i + 1 < args.Length)
                    {
                        options.ToFormat = args[++i];
                    }
                    else if (lower == "--quality" && i + 1 < args.Length)
                    {
                        int quality;
                        if (int.TryParse(args[++i], out quality))
                            options.Quality = Math.Max(1, Math.Min(100, quality));
                    }
                    else if (lower == "--target-kb" && i + 1 < args.Length)
                    {
                        long targetKb;
                        if (long.TryParse(args[++i], out targetKb) && targetKb > 0)
                            options.TargetKb = targetKb;
                    }
                    else if (lower == "--width" && i + 1 < args.Length)
                    {
                        int width;
                        if (int.TryParse(args[++i], out width)) options.Width = width;
                    }
                    else if (lower == "--height" && i + 1 < args.Length)
                    {
                        int height;
                        if (int.TryParse(args[++i], out height)) options.Height = height;
                    }
                    else if (lower == "--fit" && i + 1 < args.Length)
                    {
                        options.Fit = args[++i];
                    }
                    else if (lower == "--output-dir" && i + 1 < args.Length)
                    {
                        options.OutputDir = args[++i];
                    }
                    else if (lower == "--flatten-alpha")
                    {
                        options.FlattenAlpha = true;
                    }
                    else if (lower == "--keep-metadata")
                    {
                        options.KeepMetadata = true;
                    }
                    else if (lower == "--no-auto-swap")
                    {
                        options.AutoSwap = false;
                    }
                    else if (lower == "--prevent-upscale")
                    {
                        options.PreventUpscale = true;
                    }
                    else if (!arg.StartsWith("-"))
                    {
                        // Bare path (also covers a file literally named "resize"
                        // once the action has been seen).
                        AddInput(options, arg);
                    }
                }

                return options;
            }

            private static void AddInput(Options options, string path)
            {
                foreach (string existing in options.InputFiles)
                {
                    if (string.Equals(existing, path, StringComparison.OrdinalIgnoreCase))
                        return;
                }
                options.InputFiles.Add(path);
            }
        }
    }
}
