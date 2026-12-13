using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace VeqloQuick
{
    public enum ImageFormatType
    {
        Unknown,
        Jpeg,
        Png,
        WebP,
        Bmp,
        Tiff,
        Ico
    }

    public enum ResizeFitMode
    {
        Fit,       // Contain within box proportionally
        Fill,      // Crop to fill exact box
        Stretch    // Stretch to exact dimensions
    }

    public class ImageInfo
    {
        public string FilePath { get; set; }
        public string FileName { get; set; }
        public ImageFormatType Format { get; set; }
        public string FormatName { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public long FileSizeBytes { get; set; }
        public bool HasAlpha { get; set; }
    }

    public class ImageMetadata
    {
        public string FilePath { get; set; }
        public string FileName { get; set; }
        public long FileSizeBytes { get; set; }
        public string FormatName { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public double AspectRatio { get; set; }
        public double MegaPixels { get; set; }
        public float DpiX { get; set; }
        public float DpiY { get; set; }
        public string ColorDepth { get; set; }
        public bool HasAlpha { get; set; }

        // EXIF properties
        public string CameraMake { get; set; }
        public string CameraModel { get; set; }
        public string LensModel { get; set; }
        public string DateTaken { get; set; }
        public string ExposureTime { get; set; }
        public string FNumber { get; set; }
        public string IsoSpeed { get; set; }
        public string FocalLength { get; set; }
        public string Software { get; set; }
        public string GpsCoordinates { get; set; }
        public bool HasMetadata { get; set; }
        public string Orientation { get; set; }
        public string ModifiedDate { get; set; }
    }

    public static class ImageEngine
    {
        public static string GetCWebpPath()
        {
            string[] candidates = new string[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cwebp.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"package\cwebp.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\package\cwebp.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Veqlo Quick\cwebp.exe")
            };
            foreach (string c in candidates)
            {
                try { if (File.Exists(c)) return Path.GetFullPath(c); } catch { }
            }
            return null; // never trust cwd/PATH for executables
        }

        public static string GetDWebpPath()
        {
            string[] candidates = new string[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dwebp.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"package\dwebp.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\package\dwebp.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Veqlo Quick\dwebp.exe")
            };
            foreach (string c in candidates)
            {
                try { if (File.Exists(c)) return Path.GetFullPath(c); } catch { }
            }
            return null; // never trust cwd/PATH for executables
        }

        public static ImageFormatType DetectFormat(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return ImageFormatType.Unknown;

            byte[] header = new byte[16];
            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < 4) return ImageFormatType.Unknown;
                    fs.Read(header, 0, Math.Min(header.Length, (int)fs.Length));
                }

                // 1. JPEG: FF D8 FF
                if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                    return ImageFormatType.Jpeg;

                // 2. PNG: 89 50 4E 47 0D 0A 1A 0A
                if (header.Length >= 8 &&
                    header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                    header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
                    return ImageFormatType.Png;

                // 3. WebP: RIFF .... WEBP
                if (header.Length >= 12 &&
                    header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46)
                {
                    byte[] webpBytes = new byte[4];
                    using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        if (fs.Length >= 12)
                        {
                            fs.Seek(8, SeekOrigin.Begin);
                            fs.Read(webpBytes, 0, 4);
                            if (webpBytes[0] == 0x57 && webpBytes[1] == 0x45 && webpBytes[2] == 0x42 && webpBytes[3] == 0x50)
                                return ImageFormatType.WebP;
                        }
                    }
                }

                // 4. BMP: 42 4D ('BM')
                if (header[0] == 0x42 && header[1] == 0x4D)
                    return ImageFormatType.Bmp;

                // 5. TIFF: 49 49 2A 00 (little endian) or 4D 4D 00 2A (big endian)
                if ((header[0] == 0x49 && header[1] == 0x49 && header[2] == 0x2A && header[3] == 0x00) ||
                    (header[0] == 0x4D && header[1] == 0x4D && header[2] == 0x00 && header[3] == 0x2A))
                    return ImageFormatType.Tiff;

                // 6. ICO: 00 00 01 00
                if (header[0] == 0x00 && header[1] == 0x00 && header[2] == 0x01 && header[3] == 0x00)
                    return ImageFormatType.Ico;

                // No extension fallback: the file signature is the truth.
                // A renamed or corrupt file must be rejected, not trusted.
            }
            catch { }

            return ImageFormatType.Unknown;
        }

        public static ImageInfo Inspect(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("File not found: " + filePath);

            FileInfo fi = new FileInfo(filePath);
            if (fi.Length == 0)
                throw new InvalidOperationException("File is empty (0 bytes).");

            ImageFormatType fmt = DetectFormat(filePath);
            if (fmt == ImageFormatType.Unknown)
                throw new InvalidOperationException("This file is not a supported image (JPG, PNG, WebP, BMP, TIFF or ICO), or it is damaged.");

            ImageInfo info = new ImageInfo
            {
                FilePath = filePath,
                FileName = Path.GetFileName(filePath),
                Format = fmt,
                FormatName = GetFormatDisplayName(fmt),
                FileSizeBytes = fi.Length
            };

            if (fmt == ImageFormatType.WebP)
            {
                ReadWebPDimensions(filePath, info);
            }
            else
            {
                try
                {
                    using (Bitmap bmp = LoadBitmap(filePath))
                    {
                        info.Width = bmp.Width;
                        info.Height = bmp.Height;
                        info.HasAlpha = BitmapHasAlpha(bmp);
                    }
                }
                catch (InvalidOperationException) { throw; }
                catch (Exception)
                {
                    throw new InvalidOperationException("Could not read this image. The file may be damaged or in a format Veqlo Quick cannot decode.");
                }
            }

            return info;
        }

        private static void ReadWebPDimensions(string filePath, ImageInfo info)
        {
            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (BinaryReader br = new BinaryReader(fs))
                {
                    if (fs.Length >= 30)
                    {
                        fs.Seek(12, SeekOrigin.Begin);
                        byte[] fourcc = br.ReadBytes(4);
                        string chunk = Encoding.ASCII.GetString(fourcc);
                        if (chunk == "VP8 ")
                        {
                            fs.Seek(26, SeekOrigin.Begin);
                            ushort w = br.ReadUInt16();
                            ushort h = br.ReadUInt16();
                            info.Width = w & 0x3FFF;
                            info.Height = h & 0x3FFF;
                            info.HasAlpha = false;
                            return;
                        }
                        else if (chunk == "VP8L")
                        {
                            fs.Seek(21, SeekOrigin.Begin);
                            byte b0 = br.ReadByte();
                            byte b1 = br.ReadByte();
                            byte b2 = br.ReadByte();
                            byte b3 = br.ReadByte();
                            info.Width = 1 + (((b1 & 0x3F) << 8) | b0);
                            info.Height = 1 + (((b3 & 0x0F) << 10) | (b2 << 2) | ((b1 & 0xC0) >> 6));
                            info.HasAlpha = (b3 & 0x10) != 0;
                            return;
                        }
                        else if (chunk == "VP8X")
                        {
                            fs.Seek(20, SeekOrigin.Begin);
                            byte flags = br.ReadByte();
                            fs.Seek(24, SeekOrigin.Begin);
                            int w = br.ReadByte() | (br.ReadByte() << 8) | (br.ReadByte() << 16);
                            int h = br.ReadByte() | (br.ReadByte() << 8) | (br.ReadByte() << 16);
                            info.Width = w + 1;
                            info.Height = h + 1;
                            info.HasAlpha = (flags & 0x10) != 0;
                            return;
                        }
                    }
                }
            }
            catch { }

            string tempPng = Path.Combine(Path.GetTempPath(), "veqlo_webp_info_" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                string dwebp = GetDWebpPath();
                if (dwebp == null) throw new FileNotFoundException("dwebp.exe not found next to Veqlo Quick. Reinstalling should fix it.");
                if (File.Exists(dwebp))
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = dwebp,
                        Arguments = string.Format("\"{0}\" -o \"{1}\"", filePath, tempPng),
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                    RunProcess(psi, 10000, "dwebp");
                    if (File.Exists(tempPng))
                    {
                        using (Image img = Image.FromFile(tempPng))
                        {
                            info.Width = img.Width;
                            info.Height = img.Height;
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (File.Exists(tempPng)) try { File.Delete(tempPng); } catch { }
            }
        }

        public static ImageMetadata GetMetadata(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("File not found: " + filePath);

            FileInfo fi = new FileInfo(filePath);
            ImageInfo info = Inspect(filePath);

            ImageMetadata meta = new ImageMetadata
            {
                FilePath = filePath,
                FileName = fi.Name,
                FileSizeBytes = fi.Length,
                FormatName = info.FormatName,
                Width = info.Width,
                Height = info.Height,
                HasAlpha = info.HasAlpha
            };

            if (info.Width > 0 && info.Height > 0)
            {
                meta.AspectRatio = Math.Round((double)info.Width / info.Height, 2);
                meta.MegaPixels = Math.Round(((double)info.Width * info.Height) / 1000000.0, 1);
            meta.ModifiedDate = fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm");
            }

            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    meta.DpiX = (float)Math.Round(img.HorizontalResolution, 1);
                    meta.DpiY = (float)Math.Round(img.VerticalResolution, 1);
                    meta.ColorDepth = Image.GetPixelFormatSize(img.PixelFormat) + "-bit " + img.PixelFormat.ToString();

                    PropertyItem[] props = img.PropertyItems;
                    if (props != null && props.Length > 0)
                    {
                        meta.HasMetadata = true;
                        foreach (PropertyItem prop in props)
                        {
                            switch (prop.Id)
                            {
                                case 0x010F: // Camera Make
                                    meta.CameraMake = Encoding.UTF8.GetString(prop.Value).Trim('\0', ' ');
                                    break;
                                case 0x0110: // Camera Model
                                    meta.CameraModel = Encoding.UTF8.GetString(prop.Value).Trim('\0', ' ');
                                    break;
                                case 0xA434: // Lens Model
                                    meta.LensModel = Encoding.UTF8.GetString(prop.Value).Trim('\0', ' ');
                                    break;
                                case 0x0132: // Date Time
                                case 0x9003: // Date Time Original
                                    if (string.IsNullOrEmpty(meta.DateTaken))
                                        meta.DateTaken = Encoding.UTF8.GetString(prop.Value).Trim('\0', ' ');
                                    break;
                                case 0x0131: // Software
                                    meta.Software = Encoding.UTF8.GetString(prop.Value).Trim('\0', ' ');
                                    break;
                                case 0x829D: // FNumber
                                    if (prop.Value.Length >= 8)
                                    {
                                        uint num = BitConverter.ToUInt32(prop.Value, 0);
                                        uint den = BitConverter.ToUInt32(prop.Value, 4);
                                        if (den > 0) meta.FNumber = "f/" + ((double)num / den).ToString("0.0");
                                    }
                                    break;
                                case 0x829A: // ExposureTime
                                    if (prop.Value.Length >= 8)
                                    {
                                        uint num = BitConverter.ToUInt32(prop.Value, 0);
                                        uint den = BitConverter.ToUInt32(prop.Value, 4);
                                        if (num == 1) meta.ExposureTime = "1/" + den + "s";
                                        else if (den > 0) meta.ExposureTime = ((double)num / den).ToString("0.###") + "s";
                                    }
                                    break;
                                case 0x8827: // ISO
                                    if (prop.Value.Length >= 2)
                                    {
                                        meta.IsoSpeed = "ISO " + BitConverter.ToUInt16(prop.Value, 0);
                                    }
                                    break;
                                case 0x920A: // FocalLength
                                    if (prop.Value.Length >= 8)
                                    {
                                        uint num = BitConverter.ToUInt32(prop.Value, 0);
                                        uint den = BitConverter.ToUInt32(prop.Value, 4);
                                        if (den > 0) meta.FocalLength = Math.Round((double)num / den, 1) + " mm";
                                    }
                                    break;
                                case 0x0112: // Orientation
                                    if (prop.Value.Length >= 2)
                                    {
                                        meta.Orientation = DescribeOrientation(BitConverter.ToUInt16(prop.Value, 0));
                                    }
                                    break;
                            }
                        }
                        meta.GpsCoordinates = ParseGpsCoordinates(props);
                    }
                }
            }
            catch { }

            if (string.IsNullOrEmpty(meta.ColorDepth))
                meta.ColorDepth = info.HasAlpha ? "32-bit with alpha" : "24-bit color";
            if (meta.DpiX <= 0) { meta.DpiX = 96; meta.DpiY = 96; }

            return meta;
        }

        public static string StripMetadata(string inputPath, string outputDir = null)
        {
            if (!File.Exists(inputPath))
                throw new FileNotFoundException("File not found: " + inputPath);

            ImageFormatType currentFmt = DetectFormat(inputPath);
            if (currentFmt == ImageFormatType.Unknown)
                throw new InvalidOperationException("This file is not a supported image, or it is damaged.");

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            // Extension follows the real format, not whatever the file was named.
            string ext = GetDefaultExtension(currentFmt);

            string candidate = UniqueCandidate(dir, baseName + "_clean", ext);
            string tempPath = TempPathIn(dir, ext);
            try
            {
                using (Bitmap src = LoadBitmap(inputPath))
                {
                    PixelFormat pfmt = (currentFmt == ImageFormatType.Jpeg || currentFmt == ImageFormatType.Bmp)
                        ? PixelFormat.Format24bppRgb : PixelFormat.Format32bppArgb;

                    using (Bitmap cleanBmp = new Bitmap(src.Width, src.Height, pfmt))
                    {
                        cleanBmp.SetResolution(src.HorizontalResolution, src.VerticalResolution);
                        using (Graphics g = Graphics.FromImage(cleanBmp))
                        {
                            if (pfmt == PixelFormat.Format24bppRgb) g.Clear(Color.White);
                            else g.Clear(Color.Transparent);
                            g.DrawImage(src, 0, 0, src.Width, src.Height);
                        }

                        // Save without PropertyItems (completely clean metadata)
                        if (currentFmt == ImageFormatType.Jpeg) SaveAsJpeg(cleanBmp, tempPath, 92);
                        else if (currentFmt == ImageFormatType.Png) SaveAsPng(cleanBmp, tempPath);
                        else if (currentFmt == ImageFormatType.WebP) SaveAsWebP(cleanBmp, tempPath, 85);
                        else if (currentFmt == ImageFormatType.Bmp) SaveAsBmp(cleanBmp, tempPath);
                        else if (currentFmt == ImageFormatType.Tiff) SaveAsTiff(cleanBmp, tempPath);
                        else if (currentFmt == ImageFormatType.Ico) SaveAsIco(cleanBmp, tempPath);
                        else SaveAsPng(cleanBmp, tempPath);
                    }
                }

                candidate = MoveToUnique(tempPath, candidate);
                tempPath = null;
                return candidate;
            }
            finally
            {
                DeleteQuietly(tempPath);
            }
        }

        public static Bitmap LoadBitmap(string filePath)
        {
            ImageFormatType fmt = DetectFormat(filePath);
            if (fmt == ImageFormatType.WebP)
            {
                string tempPng = Path.Combine(Path.GetTempPath(), "veqlo_dwebp_" + Guid.NewGuid().ToString("N") + ".png");
                try
                {
                    string dwebp = GetDWebpPath();
                if (dwebp == null) throw new FileNotFoundException("dwebp.exe not found next to Veqlo Quick. Reinstalling should fix it.");
                    if (!File.Exists(dwebp))
                        throw new FileNotFoundException("dwebp.exe not found to decode WebP image.");

                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = dwebp,
                        Arguments = string.Format("\"{0}\" -o \"{1}\"", filePath, tempPng),
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                    RunProcess(psi, 30000, "dwebp");

                    byte[] pngBytes = File.ReadAllBytes(tempPng);
                    using (MemoryStream ms = new MemoryStream(pngBytes))
                    using (Bitmap decoded = new Bitmap(ms))
                    {
                        return DetachBitmap(decoded);
                    }
                }
                finally
                {
                    if (File.Exists(tempPng)) try { File.Delete(tempPng); } catch { }
                }
            }
            else
            {
                byte[] bytes;
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    bytes = new byte[fs.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int r = fs.Read(bytes, offset, bytes.Length - offset);
                        if (r == 0) break;
                        offset += r;
                    }
                }

                using (MemoryStream ms = new MemoryStream(bytes))
                using (Bitmap decoded = new Bitmap(ms))
                {
                    Bitmap detached = DetachBitmap(decoded);
                    ApplyExifOrientation(detached, decoded);
                    return detached;
                }
            }
        }

        public static string Convert(string inputPath, ImageFormatType targetFormat)
        {
            return Convert(inputPath, targetFormat, 90, true, null);
        }

        public static string Convert(string inputPath, ImageFormatType targetFormat, int quality, bool preserveAlpha, string outputDir)
        {
            if (!File.Exists(inputPath))
                throw new FileNotFoundException("Source file does not exist: " + inputPath);
            if (targetFormat == ImageFormatType.Unknown)
                throw new NotSupportedException("Unsupported target format.");

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            string ext = GetDefaultExtension(targetFormat);
            string candidate = UniqueCandidate(dir, baseName, ext);
            string tempPath = TempPathIn(dir, ext);

            try
            {
                using (Bitmap srcBmp = LoadBitmap(inputPath))
                {
                    EncodeBitmap(srcBmp, targetFormat, quality, preserveAlpha, tempPath);
                }

                VerifyEncoded(tempPath, targetFormat);
                candidate = MoveToUnique(tempPath, candidate);
                tempPath = null;
                return candidate;
            }
            finally
            {
                DeleteQuietly(tempPath);
            }
        }

        // Encodes a bitmap to a path in the requested format. The file content
        // always matches the format: no renamed files, ever.
        private static void EncodeBitmap(Bitmap bmp, ImageFormatType format, int quality, bool preserveAlpha, string outPath)
        {
            Bitmap source = bmp;
            Bitmap flattened = null;
            try
            {
                if (!preserveAlpha && format != ImageFormatType.Jpeg && format != ImageFormatType.Bmp)
                {
                    flattened = FlattenOnWhite(bmp);
                    source = flattened;
                }

                switch (format)
                {
                    case ImageFormatType.Jpeg: SaveAsJpeg(source, outPath, quality); break;
                    case ImageFormatType.Png: SaveAsPng(source, outPath); break;
                    case ImageFormatType.WebP: SaveAsWebP(source, outPath, quality); break;
                    case ImageFormatType.Bmp: SaveAsBmp(source, outPath); break;
                    case ImageFormatType.Tiff: SaveAsTiff(source, outPath); break;
                    case ImageFormatType.Ico: SaveAsIco(source, outPath); break;
                    default: throw new NotSupportedException("Unsupported target format: " + format);
                }
            }
            finally
            {
                if (flattened != null) flattened.Dispose();
            }
        }

        private static Bitmap FlattenOnWhite(Bitmap bmp)
        {
            Bitmap flat = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format24bppRgb);
            flat.SetResolution(bmp.HorizontalResolution, bmp.VerticalResolution);
            using (Graphics g = Graphics.FromImage(flat))
            {
                g.Clear(Color.White);
                g.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height);
            }
            return flat;
        }

        public static string Compress(string inputPath, int qualityLevel, out long originalSize, out long newSize)
        {
            return Compress(inputPath, qualityLevel, false, out originalSize, out newSize, null);
        }

        public static string Compress(string inputPath, int qualityLevel, bool stripMetadata, out long originalSize, out long newSize, string outputDir)
        {
            if (!File.Exists(inputPath))
                throw new FileNotFoundException("Source file does not exist: " + inputPath);

            originalSize = new FileInfo(inputPath).Length;
            ImageFormatType currentFmt = DetectFormat(inputPath);
            if (currentFmt == ImageFormatType.Unknown)
                throw new InvalidOperationException("This file is not a supported image, or it is damaged.");
            if (currentFmt == ImageFormatType.Ico)
                throw new InvalidOperationException("ICO files cannot be compressed further. Convert to PNG or WebP instead.");

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            string ext = GetDefaultExtension(currentFmt);
            string candidate = UniqueCandidate(dir, baseName + "_compressed", ext);
            string tempPath = TempPathIn(dir, ext);

            try
            {
                using (Bitmap srcBmp = LoadBitmap(inputPath))
                {
                    EncodeCompressed(srcBmp, currentFmt, qualityLevel, tempPath, stripMetadata ? null : ReadPropertyItems(inputPath));
                    newSize = new FileInfo(tempPath).Length;

                    if (newSize >= originalSize && qualityLevel > 20)
                    {
                        // One more try, noticeably more aggressive, same format.
                        int aggressiveQuality = Math.Max(15, qualityLevel - 30);
                        EncodeCompressed(srcBmp, currentFmt, aggressiveQuality, tempPath, stripMetadata ? null : ReadPropertyItems(inputPath));
                        newSize = new FileInfo(tempPath).Length;
                    }
                }

                if (newSize >= originalSize)
                {
                    throw new InvalidOperationException(
                        "This image is already well optimized. Re-encoding it did not make it smaller, so no file was created.");
                }

                VerifyEncoded(tempPath, currentFmt);
                candidate = MoveToUnique(tempPath, candidate);
                tempPath = null;
                return candidate;
            }
            finally
            {
                DeleteQuietly(tempPath);
            }
        }

        private static PropertyItem[] ReadPropertyItems(string inputPath)
        {
            try
            {
                using (FileStream fs = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    return img.PropertyItems;
                }
            }
            catch { return null; }
        }

        private static void EncodeCompressed(Bitmap bmp, ImageFormatType format, int quality, string outPath, PropertyItem[] metadata)
        {
            switch (format)
            {
                case ImageFormatType.Jpeg: SaveAsJpeg(bmp, outPath, quality, metadata); break;
                case ImageFormatType.WebP: SaveAsWebP(bmp, outPath, quality); break;
                case ImageFormatType.Png: SaveAsOptimizedPng(bmp, outPath, quality); break;
                case ImageFormatType.Tiff: SaveAsTiff(bmp, outPath, metadata); break;
                case ImageFormatType.Bmp: SaveAsBmp(bmp, outPath); break;
                default: throw new NotSupportedException("Cannot compress format: " + format);
            }
        }

        public static string CompressToTargetSize(string inputPath, long maxTargetBytes, bool stripMetadata, out long originalSize, out long newSize, string outputDir = null)
        {
            if (!File.Exists(inputPath))
                throw new FileNotFoundException("Source file does not exist: " + inputPath);
            if (maxTargetBytes <= 0)
                throw new ArgumentException("Target size must be a positive number of bytes.");

            originalSize = new FileInfo(inputPath).Length;
            ImageFormatType currentFmt = DetectFormat(inputPath);
            if (currentFmt == ImageFormatType.Unknown)
                throw new InvalidOperationException("This file is not a supported image, or it is damaged.");
            if (currentFmt == ImageFormatType.Ico)
                throw new InvalidOperationException("ICO files cannot be compressed further. Convert to PNG or WebP instead.");

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            string ext = GetDefaultExtension(currentFmt);
            string candidate = UniqueCandidate(dir, baseName + "_compressed", ext);
            string tempPath = TempPathIn(dir, ext);
            string bestPath = TempPathIn(dir, ext);

            try
            {
                long bestSize = long.MaxValue;
                bool reachedTarget = false;

                PropertyItem[] metadata = stripMetadata ? null : ReadPropertyItems(inputPath);
                using (Bitmap srcBmp = LoadBitmap(inputPath))
                {
                    // Binary search quality in temp files only. The user's folder
                    // never sees half-finished candidates.
                    int low = 10;
                    int high = 95;
                    for (int iter = 0; iter < 7 && low <= high; iter++)
                    {
                        int mid = (low + high) / 2;
                        EncodeCompressed(srcBmp, currentFmt, mid, tempPath, metadata);
                        long size = new FileInfo(tempPath).Length;

                        if (size <= maxTargetBytes)
                        {
                            if (size < bestSize || !reachedTarget)
                            {
                                File.Copy(tempPath, bestPath, true);
                                bestSize = size;
                            }
                            reachedTarget = true;
                            low = mid + 1; // try to keep more quality
                        }
                        else
                        {
                            if (!reachedTarget && size < bestSize)
                            {
                                File.Copy(tempPath, bestPath, true);
                                bestSize = size;
                            }
                            high = mid - 1;
                        }
                    }
                }

                if (!reachedTarget)
                {
                    throw new InvalidOperationException(string.Format(
                        "Could not get this image under {0}. The smallest result was {1}. Try a larger limit, or resize the image first.",
                        FormatBytes(maxTargetBytes), FormatBytes(bestSize)));
                }

                if (bestSize >= originalSize)
                {
                    throw new InvalidOperationException(
                        "This image is already smaller than the limit or already well optimized, so no file was created.");
                }

                VerifyEncoded(bestPath, currentFmt);
                newSize = bestSize;
                candidate = MoveToUnique(bestPath, candidate);
                bestPath = null;
                return candidate;
            }
            finally
            {
                DeleteQuietly(tempPath);
                DeleteQuietly(bestPath);
            }
        }

        public static string Resize(string inputPath, int targetWidth, int targetHeight, out int resultWidth, out int resultHeight)
        {
            return Resize(inputPath, targetWidth, targetHeight, ResizeFitMode.Stretch, false, false, out resultWidth, out resultHeight, null);
        }

        public static string Resize(string inputPath, int targetWidth, int targetHeight, ResizeFitMode fitMode, bool autoSwapOrientation, bool preventUpscale, out int resultWidth, out int resultHeight, string outputDir = null)
        {
            if (!File.Exists(inputPath))
                throw new FileNotFoundException("Source file does not exist: " + inputPath);
            if (targetWidth <= 0 || targetHeight <= 0)
                throw new ArgumentException("Dimensions must be positive numbers.");
            if (targetWidth > 20000 || targetHeight > 20000 ||
                (long)targetWidth * targetHeight > 200L * 1000 * 1000)
                throw new ArgumentException("That size is too large. Keep each side under 20,000 px and the total under 200 megapixels.");

            ImageFormatType currentFmt = DetectFormat(inputPath);
            if (currentFmt == ImageFormatType.Unknown)
                throw new InvalidOperationException("This file is not a supported image, or it is damaged.");

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            string ext = GetDefaultExtension(currentFmt);
            string tempPath = TempPathIn(dir, ext);

            try
            {
                int finalW;
                int finalH;

                using (Bitmap srcBmp = LoadBitmap(inputPath))
                {
                    ComputeResizeDimensions(srcBmp.Width, srcBmp.Height, targetWidth, targetHeight,
                        fitMode, autoSwapOrientation, preventUpscale, out finalW, out finalH);

                    PixelFormat pfmt = (currentFmt == ImageFormatType.Jpeg || currentFmt == ImageFormatType.Bmp) ?
                        PixelFormat.Format24bppRgb : PixelFormat.Format32bppArgb;

                    using (Bitmap resizedBmp = new Bitmap(finalW, finalH, pfmt))
                    {
                        resizedBmp.SetResolution(srcBmp.HorizontalResolution, srcBmp.VerticalResolution);
                        using (Graphics g = Graphics.FromImage(resizedBmp))
                        {
                            g.CompositingQuality = CompositingQuality.HighQuality;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                            if (pfmt == PixelFormat.Format24bppRgb)
                                g.Clear(Color.White);
                            else
                                g.Clear(Color.Transparent);

                            using (ImageAttributes wrapMode = new ImageAttributes())
                            {
                                wrapMode.SetWrapMode(WrapMode.TileFlipXY);
                                if (fitMode == ResizeFitMode.Fill)
                                {
                                    double ratio = Math.Max((double)finalW / srcBmp.Width, (double)finalH / srcBmp.Height);
                                    double srcW = finalW / ratio;
                                    double srcH = finalH / ratio;
                                    double srcX = (srcBmp.Width - srcW) / 2.0;
                                    double srcY = (srcBmp.Height - srcH) / 2.0;
                                    g.DrawImage(srcBmp,
                                        new RectangleF(0, 0, finalW, finalH),
                                        new RectangleF((float)srcX, (float)srcY, (float)srcW, (float)srcH),
                                        GraphicsUnit.Pixel);
                                }
                                else
                                {
                                    g.DrawImage(srcBmp, new Rectangle(0, 0, finalW, finalH),
                                        0, 0, srcBmp.Width, srcBmp.Height, GraphicsUnit.Pixel, wrapMode);
                                }
                            }
                        }

                        EncodeBitmap(resizedBmp, currentFmt, 92, true, tempPath);
                    }
                }

                VerifyEncoded(tempPath, currentFmt);
                resultWidth = finalW;
                resultHeight = finalH;

                // The file name carries the real output size, after fit/swap/upscale rules.
                string candidate = UniqueCandidate(dir,
                    string.Format("{0}_{1}x{2}", baseName, finalW, finalH), ext);
                candidate = MoveToUnique(tempPath, candidate);
                tempPath = null;
                return candidate;
            }
            finally
            {
                DeleteQuietly(tempPath);
            }
        }

        // Single source of truth for output dimensions, shared by the engine
        // and the Resize window preview.
        public static void ComputeResizeDimensions(int srcWidth, int srcHeight, int targetWidth, int targetHeight,
            ResizeFitMode fitMode, bool autoSwapOrientation, bool preventUpscale, out int finalWidth, out int finalHeight)
        {
            if (autoSwapOrientation)
            {
                bool srcPortrait = srcHeight > srcWidth;
                bool srcLandscape = srcWidth > srcHeight;
                bool targetLandscape = targetWidth > targetHeight;
                bool targetPortrait = targetHeight > targetWidth;
                if ((srcPortrait && targetLandscape) || (srcLandscape && targetPortrait))
                {
                    int tmp = targetWidth;
                    targetWidth = targetHeight;
                    targetHeight = tmp;
                }
            }

            if (preventUpscale)
            {
                if (fitMode == ResizeFitMode.Fit)
                {
                    double ratio = Math.Min((double)targetWidth / srcWidth, (double)targetHeight / srcHeight);
                    if (ratio > 1.0)
                    {
                        finalWidth = srcWidth;
                        finalHeight = srcHeight;
                        return;
                    }
                }
                else
                {
                    targetWidth = Math.Min(targetWidth, srcWidth);
                    targetHeight = Math.Min(targetHeight, srcHeight);
                }
            }

            if (fitMode == ResizeFitMode.Fit)
            {
                double ratio = Math.Min((double)targetWidth / srcWidth, (double)targetHeight / srcHeight);
                finalWidth = Math.Max(1, (int)Math.Round(srcWidth * ratio));
                finalHeight = Math.Max(1, (int)Math.Round(srcHeight * ratio));
            }
            else
            {
                finalWidth = targetWidth;
                finalHeight = targetHeight;
            }
        }

        // --- Low-level encoder helpers ---

        private static void SaveAsJpeg(Bitmap bmp, string outPath, int quality)
        {
            SaveAsJpeg(bmp, outPath, quality, null);
        }

        private static void SaveAsJpeg(Bitmap bmp, string outPath, int quality, PropertyItem[] metadata)
        {
            quality = ClampQuality(quality);
            using (Bitmap rgbBmp = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format24bppRgb))
            {
                rgbBmp.SetResolution(bmp.HorizontalResolution, bmp.VerticalResolution);
                using (Graphics g = Graphics.FromImage(rgbBmp))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height);
                }
                ApplyPropertyItems(rgbBmp, metadata);

                ImageCodecInfo jpegEncoder = GetEncoder(ImageFormat.Jpeg);
                using (EncoderParameters ep = new EncoderParameters(1))
                {
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                    using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        rgbBmp.Save(fs, jpegEncoder, ep);
                        fs.Flush(true);
                    }
                }
            }
        }

        private static void SaveAsPng(Bitmap bmp, string outPath)
        {
            using (Bitmap destBmp = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format32bppArgb))
            {
                destBmp.SetResolution(bmp.HorizontalResolution, bmp.VerticalResolution);
                using (Graphics g = Graphics.FromImage(destBmp))
                {
                    g.Clear(Color.Transparent);
                    g.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height);
                }

                using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    destBmp.Save(fs, ImageFormat.Png);
                    fs.Flush(true);
                }
            }
        }

        // PNG "compression" that actually does something: at high quality it is
        // lossless (and drops the alpha channel when unused); below that it
        // quantizes to an indexed palette with a median-cut palette, which is
        // how tools like pngquant make PNGs dramatically smaller.
        private static void SaveAsOptimizedPng(Bitmap bmp, string outPath, int quality)
        {
            quality = ClampQuality(quality);
            bool hasAlpha = BitmapHasAlpha(bmp);

            if (quality >= 95)
            {
                if (!hasAlpha)
                {
                    using (Bitmap flat = FlattenOnWhite(bmp))
                    using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        flat.Save(fs, ImageFormat.Png);
                        fs.Flush(true);
                    }
                }
                else
                {
                    SaveAsPng(bmp, outPath);
                }
                return;
            }

            int maxColors;
            if (quality >= 85) maxColors = 256;
            else if (quality >= 70) maxColors = 192;
            else if (quality >= 55) maxColors = 128;
            else if (quality >= 40) maxColors = 96;
            else if (quality >= 25) maxColors = 64;
            else maxColors = 32;

            using (Bitmap indexed = QuantizeToIndexed(bmp, maxColors))
            using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                indexed.Save(fs, ImageFormat.Png);
                fs.Flush(true);
            }
        }

        private class ColorBox
        {
            public List<int> Colors = new List<int>();
        }

        private static Bitmap QuantizeToIndexed(Bitmap source, int maxColors)
        {
            int width = source.Width;
            int height = source.Height;

            // Read source pixels once (BGRA).
            byte[] pixels = new byte[width * height * 4];
            BitmapData srcData = null;
            try
            {
                srcData = source.LockBits(new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                int stride = Math.Abs(srcData.Stride);
                byte[] row = new byte[stride];
                for (int y = 0; y < height; y++)
                {
                    IntPtr rowPtr = new IntPtr(srcData.Scan0.ToInt64() + (long)y * srcData.Stride);
                    Marshal.Copy(rowPtr, row, 0, stride);
                    Array.Copy(row, 0, pixels, y * width * 4, width * 4);
                }
            }
            finally
            {
                if (srcData != null) source.UnlockBits(srcData);
            }

            // Sample colors for palette building (cap the sample size).
            long totalPixels = (long)width * height;
            int sampleStep = (int)Math.Max(1, totalPixels / 120000);
            List<int> samples = new List<int>();
            HashSet<int> unique = new HashSet<int>();
            for (long i = 0; i < totalPixels; i += sampleStep)
            {
                int argb = ReadArgb(pixels, (int)(i * 4));
                samples.Add(argb);
                if (unique.Count <= maxColors) unique.Add(argb);
            }

            List<int> palette;
            if (unique.Count <= maxColors && sampleStep == 1)
            {
                palette = new List<int>(unique);
            }
            else
            {
                palette = MedianCutPalette(samples, maxColors);
            }
            if (palette.Count == 0) palette.Add(unchecked((int)0xFF000000));

            Bitmap indexed = new Bitmap(width, height, PixelFormat.Format8bppIndexed);
            indexed.SetResolution(source.HorizontalResolution, source.VerticalResolution);

            ColorPalette colorPalette = indexed.Palette;
            for (int i = 0; i < colorPalette.Entries.Length; i++)
            {
                colorPalette.Entries[i] = i < palette.Count
                    ? Color.FromArgb(palette[i])
                    : Color.FromArgb(0, 0, 0, 0);
            }
            indexed.Palette = colorPalette;

            Dictionary<int, byte> cache = new Dictionary<int, byte>();
            BitmapData dstData = null;
            try
            {
                dstData = indexed.LockBits(new Rectangle(0, 0, width, height),
                    ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
                int stride = Math.Abs(dstData.Stride);
                byte[] row = new byte[stride];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int argb = ReadArgb(pixels, (y * width + x) * 4);
                        row[x] = NearestPaletteIndex(argb, palette, cache);
                    }
                    IntPtr rowPtr = new IntPtr(dstData.Scan0.ToInt64() + (long)y * dstData.Stride);
                    Marshal.Copy(row, 0, rowPtr, stride);
                }
            }
            finally
            {
                if (dstData != null) indexed.UnlockBits(dstData);
            }

            return indexed;
        }

        private static int ReadArgb(byte[] bgra, int offset)
        {
            int b = bgra[offset];
            int g = bgra[offset + 1];
            int r = bgra[offset + 2];
            int a = bgra[offset + 3];
            if (a == 0) { r = 0; g = 0; b = 0; }
            return (a << 24) | (r << 16) | (g << 8) | b;
        }

        private static List<int> MedianCutPalette(List<int> samples, int maxColors)
        {
            List<ColorBox> boxes = new List<ColorBox>();
            ColorBox first = new ColorBox();
            first.Colors.AddRange(samples);
            boxes.Add(first);

            while (boxes.Count < maxColors)
            {
                // Pick the box with the widest channel range.
                int bestIndex = -1;
                int bestRange = 0;
                int bestChannel = 0;
                for (int i = 0; i < boxes.Count; i++)
                {
                    if (boxes[i].Colors.Count < 2) continue;
                    int channel;
                    int range = WidestChannelRange(boxes[i].Colors, out channel);
                    if (range > bestRange)
                    {
                        bestRange = range;
                        bestIndex = i;
                        bestChannel = channel;
                    }
                }
                if (bestIndex < 0 || bestRange == 0) break;

                ColorBox box = boxes[bestIndex];
                int ch = bestChannel;
                box.Colors.Sort(delegate(int x, int y)
                {
                    return ChannelValue(x, ch).CompareTo(ChannelValue(y, ch));
                });

                int median = box.Colors.Count / 2;
                ColorBox lower = new ColorBox();
                ColorBox upper = new ColorBox();
                for (int i = 0; i < box.Colors.Count; i++)
                {
                    if (i < median) lower.Colors.Add(box.Colors[i]);
                    else upper.Colors.Add(box.Colors[i]);
                }
                if (lower.Colors.Count == 0 || upper.Colors.Count == 0) break;

                boxes.RemoveAt(bestIndex);
                boxes.Add(lower);
                boxes.Add(upper);
            }

            List<int> palette = new List<int>();
            foreach (ColorBox box in boxes)
            {
                if (box.Colors.Count == 0) continue;
                long sumA = 0, sumR = 0, sumG = 0, sumB = 0;
                foreach (int argb in box.Colors)
                {
                    sumA += (argb >> 24) & 0xFF;
                    sumR += (argb >> 16) & 0xFF;
                    sumG += (argb >> 8) & 0xFF;
                    sumB += argb & 0xFF;
                }
                int n = box.Colors.Count;
                palette.Add((int)(((sumA / n) << 24) | ((sumR / n) << 16) | ((sumG / n) << 8) | (sumB / n)));
            }
            return palette;
        }

        private static int ChannelValue(int argb, int channel)
        {
            // channel: 0=A, 1=R, 2=G, 3=B
            return (argb >> (24 - channel * 8)) & 0xFF;
        }

        private static int WidestChannelRange(List<int> colors, out int widestChannel)
        {
            int[] mins = new int[] { 255, 255, 255, 255 };
            int[] maxs = new int[] { 0, 0, 0, 0 };
            foreach (int argb in colors)
            {
                for (int ch = 0; ch < 4; ch++)
                {
                    int v = ChannelValue(argb, ch);
                    if (v < mins[ch]) mins[ch] = v;
                    if (v > maxs[ch]) maxs[ch] = v;
                }
            }
            widestChannel = 1;
            int best = 0;
            for (int ch = 0; ch < 4; ch++)
            {
                int range = maxs[ch] - mins[ch];
                // Alpha matters, but less than color for mostly-opaque images.
                int weighted = ch == 0 ? range / 2 : range;
                if (weighted > best)
                {
                    best = weighted;
                    widestChannel = ch;
                }
            }
            return best;
        }

        private static byte NearestPaletteIndex(int argb, List<int> palette, Dictionary<int, byte> cache)
        {
            int a = (argb >> 24) & 0xFF;
            int r = (argb >> 16) & 0xFF;
            int g = (argb >> 8) & 0xFF;
            int b = argb & 0xFF;

            int key = ((a >> 4) << 15) | ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
            byte cached;
            if (cache.TryGetValue(key, out cached)) return cached;

            int bestIndex = 0;
            long bestDistance = long.MaxValue;
            for (int i = 0; i < palette.Count; i++)
            {
                int p = palette[i];
                int da = a - ((p >> 24) & 0xFF);
                int dr = r - ((p >> 16) & 0xFF);
                int dg = g - ((p >> 8) & 0xFF);
                int db = b - (p & 0xFF);
                long distance = (long)da * da * 4 + dr * dr * 3 + dg * dg * 4 + db * db * 2;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                    if (distance == 0) break;
                }
            }

            byte result = (byte)bestIndex;
            cache[key] = result;
            return result;
        }

        private static void SaveAsWebP(Bitmap bmp, string outPath, int quality)
        {
            quality = ClampQuality(quality);
            string tempPng = Path.Combine(Path.GetTempPath(), "veqlo_webp_encode_" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                SaveAsPng(bmp, tempPng);

                string cwebp = GetCWebpPath();
                if (cwebp == null) throw new FileNotFoundException("cwebp.exe not found next to Veqlo Quick. Reinstalling should fix it.");
                if (!File.Exists(cwebp))
                    throw new FileNotFoundException("cwebp.exe not found to encode WebP image.");

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = cwebp,
                    Arguments = string.Format("-q {0} \"{1}\" -o \"{2}\"", quality, tempPng, outPath),
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                RunProcess(psi, 30000, "cwebp");
            }
            finally
            {
                if (File.Exists(tempPng)) try { File.Delete(tempPng); } catch { }
            }
        }

        private static void SaveAsBmp(Bitmap bmp, string outPath)
        {
            using (Bitmap rgbBmp = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format24bppRgb))
            {
                rgbBmp.SetResolution(bmp.HorizontalResolution, bmp.VerticalResolution);
                using (Graphics g = Graphics.FromImage(rgbBmp))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height);
                }

                using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    rgbBmp.Save(fs, ImageFormat.Bmp);
                    fs.Flush(true);
                }
            }
        }

        private static void SaveAsTiff(Bitmap bmp, string outPath)
        {
            SaveAsTiff(bmp, outPath, null);
        }

        private static void SaveAsTiff(Bitmap bmp, string outPath, PropertyItem[] metadata)
        {
            using (Bitmap destBmp = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format32bppArgb))
            {
                destBmp.SetResolution(bmp.HorizontalResolution, bmp.VerticalResolution);
                using (Graphics g = Graphics.FromImage(destBmp))
                {
                    g.Clear(Color.Transparent);
                    g.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height);
                }
                ApplyPropertyItems(destBmp, metadata);

                ImageCodecInfo tiffEncoder = GetEncoder(ImageFormat.Tiff);
                using (EncoderParameters ep = new EncoderParameters(1))
                {
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Compression, (long)EncoderValue.CompressionLZW);
                    using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        destBmp.Save(fs, tiffEncoder, ep);
                        fs.Flush(true);
                    }
                }
            }
        }

        private static void SaveAsIco(Bitmap bmp, string outPath)
        {
            int[] standardSizes = new int[] { 256, 48, 32, 16 };
            List<int> validSizes = new List<int>();

            foreach (int sz in standardSizes)
            {
                if (bmp.Width >= sz && bmp.Height >= sz)
                {
                    validSizes.Add(sz);
                }
            }

            if (validSizes.Count == 0) validSizes.Add(32);

            List<byte[]> pngImages = new List<byte[]>();
            List<int> iconSizes = new List<int>();

            foreach (int sz in validSizes)
            {
                using (Bitmap iconBmp = new Bitmap(sz, sz, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(iconBmp))
                    {
                        g.Clear(Color.Transparent);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        // Keep the original aspect ratio, centered with padding.
                        double ratio = Math.Min((double)sz / bmp.Width, (double)sz / bmp.Height);
                        int drawW = Math.Max(1, (int)Math.Round(bmp.Width * ratio));
                        int drawH = Math.Max(1, (int)Math.Round(bmp.Height * ratio));
                        g.DrawImage(bmp, (sz - drawW) / 2, (sz - drawH) / 2, drawW, drawH);
                    }

                    using (MemoryStream ms = new MemoryStream())
                    {
                        iconBmp.Save(ms, ImageFormat.Png);
                        pngImages.Add(ms.ToArray());
                        iconSizes.Add(sz);
                    }
                }
            }

            using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write((ushort)0); // reserved
                bw.Write((ushort)1); // icon type
                bw.Write((ushort)pngImages.Count); // number of images

                uint offset = (uint)(6 + (16 * pngImages.Count));

                for (int i = 0; i < pngImages.Count; i++)
                {
                    int sz = iconSizes[i];
                    bw.Write((byte)(sz >= 256 ? 0 : sz)); // width (0 = 256)
                    bw.Write((byte)(sz >= 256 ? 0 : sz)); // height (0 = 256)
                    bw.Write((byte)0); // color count
                    bw.Write((byte)0); // reserved
                    bw.Write((ushort)1); // color planes
                    bw.Write((ushort)32); // bits per pixel
                    bw.Write((uint)pngImages[i].Length); // size of image data
                    bw.Write((uint)offset); // offset

                    offset += (uint)pngImages[i].Length;
                }

                for (int i = 0; i < pngImages.Count; i++)
                {
                    bw.Write(pngImages[i]);
                }

                bw.Flush();
            }
        }

        private static void ApplyPropertyItems(Bitmap bmp, PropertyItem[] metadata)
        {
            if (metadata == null) return;
            foreach (PropertyItem item in metadata)
            {
                // Skip orientation: pixels are already rotated, keeping the tag
                // would rotate the result a second time in viewers.
                if (item.Id == 0x0112) continue;
                try { bmp.SetPropertyItem(item); } catch { }
            }
        }

        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
            foreach (ImageCodecInfo codec in codecs)
            {
                if (codec.FormatID == format.Guid)
                    return codec;
            }
            return null;
        }

        public static string GetFormatDisplayName(ImageFormatType type)
        {
            switch (type)
            {
                case ImageFormatType.Jpeg: return "JPEG";
                case ImageFormatType.Png: return "PNG";
                case ImageFormatType.WebP: return "WebP";
                case ImageFormatType.Bmp: return "BMP";
                case ImageFormatType.Tiff: return "TIFF";
                case ImageFormatType.Ico: return "ICO";
                default: return "Unknown";
            }
        }

        public static string GetDefaultExtension(ImageFormatType type)
        {
            switch (type)
            {
                case ImageFormatType.Jpeg: return ".jpg";
                case ImageFormatType.Png: return ".png";
                case ImageFormatType.WebP: return ".webp";
                case ImageFormatType.Bmp: return ".bmp";
                case ImageFormatType.Tiff: return ".tiff";
                case ImageFormatType.Ico: return ".ico";
                default: return ".dat";
            }
        }


        // --- Shared helpers ---

        private static string ResolveOutputDir(string inputPath, string outputDir)
        {
            string dir = string.IsNullOrEmpty(outputDir)
                ? Path.GetDirectoryName(Path.GetFullPath(inputPath))
                : outputDir;
            if (string.IsNullOrEmpty(dir))
                dir = Environment.CurrentDirectory;
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static string UniqueCandidate(string dir, string baseName, string ext)
        {
            string candidate = Path.Combine(dir, baseName + ext);
            int count = 1;
            while (File.Exists(candidate))
            {
                candidate = Path.Combine(dir, string.Format("{0} ({1}){2}", baseName, count, ext));
                count++;
            }
            return candidate;
        }

        private static string TempPathIn(string dir, string ext)
        {
            return Path.Combine(dir, ".veqlo_tmp_" + Guid.NewGuid().ToString("N") + ext);
        }

        private static void DeleteQuietly(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try { File.Delete(path); } catch { }
            }
        }

        // Moves temp to candidate, picking a new unique name if another process
        // claimed the candidate in the meantime. Never overwrites.
        private static string MoveToUnique(string tempPath, string candidate)
        {
            string dir = Path.GetDirectoryName(candidate);
            string baseName = Path.GetFileNameWithoutExtension(candidate);
            string ext = Path.GetExtension(candidate);
            string target = candidate;
            int count = 1;
            while (true)
            {
                try
                {
                    File.Move(tempPath, target);
                    return target;
                }
                catch (IOException)
                {
                    if (!File.Exists(target)) throw;
                    target = Path.Combine(dir, string.Format("{0} ({1}){2}", baseName, count, ext));
                    count++;
                    if (count > 10000) throw;
                }
            }
        }

        private static void VerifyEncoded(string path, ImageFormatType expected)
        {
            FileInfo fi = new FileInfo(path);
            if (!fi.Exists || fi.Length == 0)
                throw new InvalidOperationException("The generated file was empty, so nothing was saved.");
            ImageFormatType actual = DetectFormat(path);
            if (actual != expected)
                throw new InvalidOperationException("The generated file did not verify as " +
                    GetFormatDisplayName(expected) + ", so nothing was saved.");
        }

        private static int ClampQuality(int quality)
        {
            if (quality < 1) return 1;
            if (quality > 100) return 100;
            return quality;
        }

        private static void RunProcess(ProcessStartInfo psi, int timeoutMs, string toolName)
        {
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.RedirectStandardError = true;
            psi.RedirectStandardOutput = true;
            using (Process p = Process.Start(psi))
            {
                // Drain pipes so the tool cannot block on a full buffer.
                p.OutputDataReceived += delegate { };
                p.ErrorDataReceived += delegate { };
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();

                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    throw new InvalidOperationException(toolName + " took too long and was stopped.");
                }
                if (p.ExitCode != 0)
                    throw new InvalidOperationException("WebP processing failed (" + toolName + " exited with code " + p.ExitCode + ").");
            }
        }

        // GDI+ keeps a reference to the source stream; clone pixels into a
        // standalone bitmap so callers can dispose everything else safely.
        private static Bitmap DetachBitmap(Bitmap source)
        {
            PixelFormat format = source.PixelFormat;
            if (format == PixelFormat.Format1bppIndexed ||
                format == PixelFormat.Format4bppIndexed ||
                format == PixelFormat.Format8bppIndexed ||
                format == PixelFormat.Format16bppGrayScale ||
                format == PixelFormat.Undefined ||
                format == PixelFormat.DontCare)
            {
                format = PixelFormat.Format32bppArgb;
            }

            Bitmap copy = new Bitmap(source.Width, source.Height, format);
            copy.SetResolution(source.HorizontalResolution, source.VerticalResolution);
            using (Graphics g = Graphics.FromImage(copy))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(source, 0, 0, source.Width, source.Height);
            }
            return copy;
        }

        // Phone photos are usually stored sideways with an EXIF orientation tag.
        // Apply it so converted/resized copies look the way the user saw them.
        private static void ApplyExifOrientation(Bitmap detached, Bitmap original)
        {
            try
            {
                const int OrientationId = 0x0112;
                bool has = false;
                foreach (int id in original.PropertyIdList)
                {
                    if (id == OrientationId) { has = true; break; }
                }
                if (!has) return;

                PropertyItem item = original.GetPropertyItem(OrientationId);
                if (item == null || item.Value == null || item.Value.Length < 2) return;
                int orientation = BitConverter.ToUInt16(item.Value, 0);

                switch (orientation)
                {
                    case 2: detached.RotateFlip(RotateFlipType.RotateNoneFlipX); break;
                    case 3: detached.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
                    case 4: detached.RotateFlip(RotateFlipType.Rotate180FlipX); break;
                    case 5: detached.RotateFlip(RotateFlipType.Rotate90FlipX); break;
                    case 6: detached.RotateFlip(RotateFlipType.Rotate90FlipNone); break;
                    case 7: detached.RotateFlip(RotateFlipType.Rotate270FlipX); break;
                    case 8: detached.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
                }
            }
            catch { }
        }

        private static string DescribeOrientation(int orientation)
        {
            switch (orientation)
            {
                case 1: return "Normal";
                case 2: return "Mirrored horizontally";
                case 3: return "Rotated 180°";
                case 4: return "Mirrored vertically";
                case 5: return "Mirrored and rotated 90°";
                case 6: return "Rotated 90° (portrait photo)";
                case 7: return "Mirrored and rotated 270°";
                case 8: return "Rotated 270° (portrait photo)";
                default: return "Unknown (" + orientation + ")";
            }
        }

        private static string ParseGpsCoordinates(PropertyItem[] props)
        {
            try
            {
                string latRef = null;
                string lonRef = null;
                double? latitude = null;
                double? longitude = null;

                foreach (PropertyItem prop in props)
                {
                    if (prop.Value == null) continue;
                    switch (prop.Id)
                    {
                        case 0x0001: latRef = Encoding.ASCII.GetString(prop.Value).Trim('\0', ' '); break;
                        case 0x0002: latitude = ParseGpsDegrees(prop.Value); break;
                        case 0x0003: lonRef = Encoding.ASCII.GetString(prop.Value).Trim('\0', ' '); break;
                        case 0x0004: longitude = ParseGpsDegrees(prop.Value); break;
                    }
                }

                if (latitude.HasValue && longitude.HasValue)
                {
                    double lat = latitude.Value;
                    double lon = longitude.Value;
                    if (latRef == "S") lat = -lat;
                    if (lonRef == "W") lon = -lon;
                    return string.Format("{0:0.000000}, {1:0.000000}", lat, lon);
                }
            }
            catch { }
            return null;
        }

        private static double? ParseGpsDegrees(byte[] value)
        {
            // Three rationals: degrees, minutes, seconds (8 bytes each).
            if (value == null || value.Length < 24) return null;
            double[] parts = new double[3];
            for (int i = 0; i < 3; i++)
            {
                uint num = BitConverter.ToUInt32(value, i * 8);
                uint den = BitConverter.ToUInt32(value, i * 8 + 4);
                parts[i] = den == 0 ? 0 : (double)num / den;
            }
            return parts[0] + parts[1] / 60.0 + parts[2] / 3600.0;
        }

        private static bool BitmapHasAlpha(Bitmap bmp)
        {
            if (bmp.PixelFormat != PixelFormat.Format32bppArgb &&
                bmp.PixelFormat != PixelFormat.Format32bppPArgb &&
                bmp.PixelFormat != PixelFormat.Format64bppArgb &&
                bmp.PixelFormat != PixelFormat.Format64bppPArgb &&
                bmp.PixelFormat != PixelFormat.Format16bppArgb1555)
            {
                return false;
            }

            BitmapData data = null;
            try
            {
                Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
                data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                int stride = Math.Abs(data.Stride);
                byte[] row = new byte[stride];
                for (int y = 0; y < bmp.Height; y++)
                {
                    IntPtr rowPtr = new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride);
                    Marshal.Copy(rowPtr, row, 0, stride);
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        if (row[x * 4 + 3] < 255) return true;
                    }
                }
                return false;
            }
            catch
            {
                return true; // format has an alpha channel; assume it is used
            }
            finally
            {
                if (data != null) bmp.UnlockBits(data);
            }
        }

        // Real size estimate: actually encode the file once into a temp file.
        // Used by the Convert/Compress windows instead of invented ratios.
        public static long EstimateEncodedSize(string inputPath, ImageFormatType targetFormat, int quality, bool preserveAlpha)
        {
            return EstimateEncodedSize(inputPath, targetFormat, quality, preserveAlpha, false);
        }

        // quantizePng: true only for Compress, whose real PNG path
        // quantizes. Convert writes a lossless PNG, so its estimate
        // must encode the same way or it promises a smaller file
        // than the one it will actually write.
        public static long EstimateEncodedSize(string inputPath, ImageFormatType targetFormat, int quality, bool preserveAlpha, bool quantizePng)
        {
            string tempPath = Path.Combine(Path.GetTempPath(),
                "veqlo_estimate_" + Guid.NewGuid().ToString("N") + GetDefaultExtension(targetFormat));
            try
            {
                using (Bitmap bmp = LoadBitmap(inputPath))
                {
                    if (targetFormat == ImageFormatType.Png && quantizePng && quality < 100)
                        SaveAsOptimizedPng(bmp, tempPath, quality);
                    else
                        EncodeBitmap(bmp, targetFormat, quality, preserveAlpha, tempPath);
                }
                return new FileInfo(tempPath).Length;
            }
            finally
            {
                DeleteQuietly(tempPath);
            }
        }

        // Small PNG thumbnail (oriented correctly) for window previews.
        public static byte[] GetThumbnailPngBytes(string inputPath, int maxDimension)
        {
            using (Bitmap src = LoadBitmap(inputPath))
            {
                double ratio = Math.Min(1.0, Math.Min(
                    (double)maxDimension / src.Width, (double)maxDimension / src.Height));
                int w = Math.Max(1, (int)Math.Round(src.Width * ratio));
                int h = Math.Max(1, (int)Math.Round(src.Height * ratio));

                using (Bitmap thumb = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(thumb))
                    {
                        g.CompositingQuality = CompositingQuality.HighQuality;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.Clear(Color.Transparent);
                        g.DrawImage(src, 0, 0, w, h);
                    }
                    using (MemoryStream ms = new MemoryStream())
                    {
                        thumb.Save(ms, ImageFormat.Png);
                        return ms.ToArray();
                    }
                }
            }
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024L * 1024) return (bytes / 1024.0).ToString("0.#") + " KB";
            if (bytes < 1024L * 1024 * 1024) return (bytes / (1024.0 * 1024.0)).ToString("0.##") + " MB";
            return (bytes / (1024.0 * 1024.0 * 1024.0)).ToString("0.##") + " GB";
        }
    }
}
