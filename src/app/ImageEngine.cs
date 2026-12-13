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
        Ico,
        Gif,
        // Input only, and only when Windows has the codec installed
        // (HEIF Image Extensions / AV1 Video Extension from Microsoft).
        // Veqlo Quick never pretends it can save these.
        Heic,
        Avif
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
        // Frames for animated images (GIF/WebP/APNG), pages for TIFF.
        // 1 for a plain still image. 0 when it cannot be known without
        // a codec Windows may not have (HEIC/AVIF).
        public int FrameCount { get; set; }
        public int PageCount { get; set; }
        public bool IsAnimated { get; set; }
        // One honest sentence about anything a copy would change
        // (animation flattened, pages kept, codec missing...), or null.
        public string Note { get; set; }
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
        public int FrameCount { get; set; }
        public int PageCount { get; set; }
        public bool IsAnimated { get; set; }
        public string IconSizes { get; set; }
        public bool HasColorProfile { get; set; }
        public string Note { get; set; }
    }

    public static class ImageEngine
    {
        // HEIC/AVIF decoding lives in Windows Imaging Component, which
        // the WPF layer can reach but this engine (also used headless
        // and in tests) cannot reference. Program.cs plugs a decoder
        // in here; when it is missing or Windows has no codec, the
        // user gets a plain explanation instead of a crash.
        public static Func<string, Bitmap> ExternalDecoder;

        public static bool CanSaveFormat(ImageFormatType format)
        {
            return format == ImageFormatType.Jpeg || format == ImageFormatType.Png ||
                   format == ImageFormatType.WebP || format == ImageFormatType.Bmp ||
                   format == ImageFormatType.Tiff || format == ImageFormatType.Ico ||
                   format == ImageFormatType.Gif;
        }

        public static bool NeedsWindowsCodec(ImageFormatType format)
        {
            return format == ImageFormatType.Heic || format == ImageFormatType.Avif;
        }

        public static string CodecMissingMessage(ImageFormatType format)
        {
            if (format == ImageFormatType.Heic)
                return "This is a HEIC photo (the format iPhones use). Windows needs the free " +
                       "\"HEIF Image Extensions\" from the Microsoft Store to open it. " +
                       "Install that once and Veqlo Quick will be able to convert it. " +
                       "Your photo was not changed.";
            if (format == ImageFormatType.Avif)
                return "This is an AVIF image. Windows needs the free \"AV1 Video Extension\" " +
                       "from the Microsoft Store to open it. Install that once and " +
                       "Veqlo Quick will be able to convert it. Your image was not changed.";
            return "Windows does not have a codec to open this image.";
        }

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

            byte[] header = new byte[32];
            int headerLength = 0;
            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < 4) return ImageFormatType.Unknown;
                    headerLength = fs.Read(header, 0,
                        (int)Math.Min(header.Length, fs.Length));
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

                // 7. GIF: "GIF87a" or "GIF89a"
                if (headerLength >= 6 &&
                    header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 &&
                    header[3] == 0x38 && (header[4] == 0x37 || header[4] == 0x39) &&
                    header[5] == 0x61)
                    return ImageFormatType.Gif;

                // 8. HEIC / AVIF: ISO-BMFF box, "ftyp" at offset 4 and a
                // brand at offset 8. The brand is the truth, not ".heic".
                if (headerLength >= 12 &&
                    header[4] == 0x66 && header[5] == 0x74 &&
                    header[6] == 0x79 && header[7] == 0x70)
                {
                    string brand = Encoding.ASCII.GetString(header, 8, 4);
                    if (brand == "heic" || brand == "heix" || brand == "hevc" ||
                        brand == "heim" || brand == "heis" || brand == "hevm" ||
                        brand == "hevs" || brand == "mif1" || brand == "mif2" ||
                        brand == "msf1" || brand == "heif")
                        return ImageFormatType.Heic;
                    if (brand == "avif" || brand == "avis")
                        return ImageFormatType.Avif;
                }

                // No extension fallback: the file signature is the truth.
                // A renamed or corrupt file must be rejected, not trusted.
            }
            catch { }

            return ImageFormatType.Unknown;
        }

        // SVG is a vector drawing, not a photo. Veqlo Quick has no SVG
        // renderer, so it says so plainly instead of failing weirdly.
        public static bool LooksLikeSvg(string filePath)
        {
            try
            {
                byte[] buffer = new byte[1024];
                int read;
                using (FileStream fs = new FileStream(filePath, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite))
                {
                    read = fs.Read(buffer, 0, buffer.Length);
                }
                string head = Encoding.UTF8.GetString(buffer, 0, read)
                    .TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
                return head.StartsWith("<svg", StringComparison.OrdinalIgnoreCase) ||
                       (head.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) &&
                        head.IndexOf("<svg", StringComparison.OrdinalIgnoreCase) >= 0);
            }
            catch { return false; }
        }

        public static string UnsupportedMessage(string filePath)
        {
            if (LooksLikeSvg(filePath))
                return "This is an SVG, a vector drawing rather than a photo. " +
                       "Veqlo Quick works with photos and bitmaps (JPG, PNG, WebP, " +
                       "GIF, BMP, TIFF, ICO, and HEIC/AVIF when Windows has the codec), " +
                       "so it cannot open this one. Your file was not changed.";
            return "This file is not a supported image (JPG, PNG, WebP, GIF, BMP, " +
                   "TIFF, ICO, HEIC or AVIF), or it is damaged.";
        }

        // Extensions Explorer / drag & drop should offer. The signature
        // still decides once the file is opened.
        public static bool IsSupportedExtension(string path)
        {
            string ext = Path.GetExtension(path);
            if (string.IsNullOrEmpty(ext)) return false;
            switch (ext.ToLowerInvariant())
            {
                case ".jpg": case ".jpeg": case ".jfif": case ".jpe":
                case ".png": case ".webp": case ".gif": case ".bmp":
                case ".dib": case ".tif": case ".tiff": case ".ico":
                case ".heic": case ".heif": case ".avif":
                    return true;
                default:
                    return false;
            }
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
                throw new InvalidOperationException(UnsupportedMessage(filePath));

            ImageInfo info = new ImageInfo
            {
                FilePath = filePath,
                FileName = Path.GetFileName(filePath),
                Format = fmt,
                FormatName = GetFormatDisplayName(fmt),
                FileSizeBytes = fi.Length,
                FrameCount = 1,
                PageCount = 1
            };

            if (fmt == ImageFormatType.WebP)
            {
                ReadWebPDimensions(filePath, info);
                if (info.IsAnimated)
                {
                    info.FrameCount = 0; // exact count needs a full decode
                    info.Note = "Animated WebP — copies keep the first frame only.";
                }
            }
            else if (NeedsWindowsCodec(fmt))
            {
                // Dimensions live in an "ispe" box we can read without
                // any codec, so Inspect still tells the truth even when
                // Windows cannot decode the photo yet.
                int w, h;
                if (TryReadIspeDimensions(filePath, out w, out h))
                {
                    info.Width = w;
                    info.Height = h;
                }
                info.HasAlpha = fmt == ImageFormatType.Avif;
                if (ExternalDecoder == null)
                    info.Note = CodecMissingMessage(fmt);
                else
                    info.Note = "Opens with the Windows " +
                                GetFormatDisplayName(fmt) + " codec if it is " +
                                "installed. Copies are saved as JPG, PNG or WebP — " +
                                "Veqlo Quick cannot save " +
                                GetFormatDisplayName(fmt) + ".";
            }
            else if (fmt == ImageFormatType.Ico)
            {
                List<int> sizes = ReadIcoSizes(filePath);
                using (Bitmap bmp = LoadBitmap(filePath))
                {
                    info.Width = bmp.Width;
                    info.Height = bmp.Height;
                    info.HasAlpha = BitmapHasAlpha(bmp);
                }
                if (sizes.Count > 1)
                    info.Note = "Icon with " + sizes.Count + " sizes (" +
                                JoinSizes(sizes) + ") — the largest is used.";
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

                if (fmt == ImageFormatType.Gif || fmt == ImageFormatType.Png)
                {
                    int frames = CountAnimationFrames(filePath, fmt);
                    if (frames > 1)
                    {
                        info.FrameCount = frames;
                        info.IsAnimated = true;
                        info.Note = "Animated " + info.FormatName + " with " +
                                    frames + " frames — copies keep the first frame only.";
                    }
                }
                else if (fmt == ImageFormatType.Tiff)
                {
                    int pages = CountTiffPages(filePath);
                    if (pages > 1)
                    {
                        info.PageCount = pages;
                        info.Note = "TIFF with " + pages + " pages — TIFF copies " +
                                    "keep every page; other formats keep the first page.";
                    }
                }
            }

            return info;
        }

        private static string JoinSizes(List<int> sizes)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < sizes.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(sizes[i]);
            }
            return sb.ToString();
        }

        // Reads the first "ispe" (image spatial extents) box in a
        // HEIF/AVIF file: width and height as big-endian uint32 after
        // a 4-byte version/flags field. Pure parsing, no codec needed.
        public static bool TryReadIspeDimensions(string filePath, out int width, out int height)
        {
            width = 0;
            height = 0;
            try
            {
                byte[] data;
                using (FileStream fs = new FileStream(filePath, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite))
                {
                    // The meta box sits near the start in practice; cap
                    // the scan so a huge video-like file stays cheap.
                    int toRead = (int)Math.Min(fs.Length, 4L * 1024 * 1024);
                    data = new byte[toRead];
                    int offset = 0;
                    while (offset < toRead)
                    {
                        int r = fs.Read(data, offset, toRead - offset);
                        if (r == 0) break;
                        offset += r;
                    }
                }
                for (int i = 4; i + 16 <= data.Length; i++)
                {
                    if (data[i] == (byte)'i' && data[i + 1] == (byte)'s' &&
                        data[i + 2] == (byte)'p' && data[i + 3] == (byte)'e')
                    {
                        // Box size precedes the type; sanity-check it.
                        int boxSize = (data[i - 4] << 24) | (data[i - 3] << 16) |
                                      (data[i - 2] << 8) | data[i - 1];
                        if (boxSize < 20 || boxSize > 1024) continue;
                        int w = (data[i + 8] << 24) | (data[i + 9] << 16) |
                                (data[i + 10] << 8) | data[i + 11];
                        int h = (data[i + 12] << 24) | (data[i + 13] << 16) |
                                (data[i + 14] << 8) | data[i + 15];
                        if (w > 0 && h > 0 && w <= 100000 && h <= 100000)
                        {
                            width = w;
                            height = h;
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        // Animated GIF frames / APNG frames, counted without decoding
        // pixels: GDI+ knows GIF frame counts; APNG carries acTL.
        private static int CountAnimationFrames(string filePath, ImageFormatType fmt)
        {
            try
            {
                if (fmt == ImageFormatType.Png)
                {
                    // acTL chunk: frame count is the first uint32 of its data.
                    using (FileStream fs = new FileStream(filePath, FileMode.Open,
                        FileAccess.Read, FileShare.ReadWrite))
                    {
                        byte[] header = new byte[8];
                        if (fs.Read(header, 0, 8) != 8) return 1;
                        byte[] chunkHead = new byte[8];
                        while (fs.Read(chunkHead, 0, 8) == 8)
                        {
                            int length = (chunkHead[0] << 24) | (chunkHead[1] << 16) |
                                         (chunkHead[2] << 8) | chunkHead[3];
                            string type = Encoding.ASCII.GetString(chunkHead, 4, 4);
                            if (length < 0 || length > 64 * 1024 * 1024) break;
                            if (type == "acTL" && length >= 4)
                            {
                                byte[] data = new byte[4];
                                if (fs.Read(data, 0, 4) != 4) return 1;
                                int frames = (data[0] << 24) | (data[1] << 16) |
                                             (data[2] << 8) | data[3];
                                return Math.Max(1, frames);
                            }
                            if (type == "IDAT" || type == "IEND") break;
                            fs.Seek(length + 4, SeekOrigin.Current); // data + CRC
                        }
                    }
                    return 1;
                }

                using (FileStream fs = new FileStream(filePath, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    return Math.Max(1,
                        img.GetFrameCount(FrameDimension.Time));
                }
            }
            catch { return 1; }
        }

        private static int CountTiffPages(string filePath)
        {
            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    return Math.Max(1,
                        img.GetFrameCount(FrameDimension.Page));
                }
            }
            catch { return 1; }
        }

        // Sizes stored inside an .ico, largest first.
        public static List<int> ReadIcoSizes(string filePath)
        {
            List<int> sizes = new List<int>();
            try
            {
                byte[] data = File.ReadAllBytes(filePath);
                if (data.Length < 6) return sizes;
                int count = data[4] | (data[5] << 8);
                for (int i = 0; i < count; i++)
                {
                    int entry = 6 + i * 16;
                    if (entry + 16 > data.Length) break;
                    int w = data[entry] == 0 ? 256 : data[entry];
                    if (!sizes.Contains(w)) sizes.Add(w);
                }
                sizes.Sort(delegate(int a, int b) { return b.CompareTo(a); });
            }
            catch { }
            return sizes;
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
                            info.IsAnimated = (flags & 0x02) != 0;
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
                HasAlpha = info.HasAlpha,
                FrameCount = info.FrameCount,
                PageCount = info.PageCount,
                IsAnimated = info.IsAnimated,
                Note = info.Note,
                HasColorProfile = HasEmbeddedColorProfile(filePath, info.Format)
            };

            if (info.Format == ImageFormatType.Ico)
            {
                List<int> sizes = ReadIcoSizes(filePath);
                if (sizes.Count > 0) meta.IconSizes = JoinSizes(sizes);
            }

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

        // Wide-gamut photos (Display P3 from phones) carry an ICC
        // profile. Copies are saved as plain sRGB, so Inspect says so
        // instead of letting colours shift without explanation.
        public static bool HasEmbeddedColorProfile(string filePath, ImageFormatType fmt)
        {
            try
            {
                if (fmt == ImageFormatType.Png)
                {
                    using (FileStream fs = new FileStream(filePath, FileMode.Open,
                        FileAccess.Read, FileShare.ReadWrite))
                    {
                        byte[] sig = new byte[8];
                        if (fs.Read(sig, 0, 8) != 8) return false;
                        byte[] chunkHead = new byte[8];
                        while (fs.Read(chunkHead, 0, 8) == 8)
                        {
                            int length = (chunkHead[0] << 24) | (chunkHead[1] << 16) |
                                         (chunkHead[2] << 8) | chunkHead[3];
                            string type = Encoding.ASCII.GetString(chunkHead, 4, 4);
                            if (type == "iCCP") return true;
                            if (type == "IDAT" || type == "IEND" ||
                                length < 0 || length > 64 * 1024 * 1024) break;
                            fs.Seek(length + 4, SeekOrigin.Current);
                        }
                    }
                    return false;
                }
                if (fmt == ImageFormatType.WebP)
                {
                    byte[] head = new byte[64 * 1024];
                    int read;
                    using (FileStream fs = new FileStream(filePath, FileMode.Open,
                        FileAccess.Read, FileShare.ReadWrite))
                    {
                        read = fs.Read(head, 0, head.Length);
                    }
                    string text = Encoding.ASCII.GetString(head, 0, read);
                    return text.IndexOf("ICCP", StringComparison.Ordinal) >= 0;
                }
                if (NeedsWindowsCodec(fmt) || fmt == ImageFormatType.Ico ||
                    fmt == ImageFormatType.Gif || fmt == ImageFormatType.Bmp)
                    return false;

                using (FileStream fs = new FileStream(filePath, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    foreach (int id in img.PropertyIdList)
                    {
                        if (id == 0x8773) return true; // ICC profile
                    }
                }
            }
            catch { }
            return false;
        }

        // One place that turns failures into plain human sentences.
        // Shared by the windows and the headless CLI so both explain
        // the same problem the same way.
        public static string FriendlyErrorMessage(Exception ex)
        {
            if (ex == null) return "Something went wrong.";
            if (ex is PathTooLongException)
                return "That folder path is too long for Windows. " +
                       "Try saving to a folder closer to the top of the drive.";
            if (ex is DriveNotFoundException)
                return "That drive is not available anymore. " +
                       "It may have been unplugged or disconnected.";
            if (ex is DirectoryNotFoundException)
                return "The destination folder does not exist anymore.";
            if (ex is UnauthorizedAccessException)
                return "Windows did not allow writing there. The folder may be " +
                       "read-only or need permission. Try a different destination folder.";
            if (ex is FileNotFoundException)
            {
                // Our own messages (missing cwebp, missing codec helper)
                // explain themselves; a bare missing input does not.
                string message = ex.Message ?? "";
                if (message.IndexOf("cwebp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("dwebp", StringComparison.OrdinalIgnoreCase) >= 0)
                    return message;
                return "The file could not be found. It may have been moved or deleted.";
            }
            if (ex is IOException)
            {
                int code = ex.HResult & 0xFFFF;
                if (code == 0x20 || code == 0x21) // sharing / lock violation
                    return "The file is open in another app, so it could not be " +
                           "written. Close it there and try again.";
                if (code == 0x70 || code == 0x27) // disk full
                    return "There is not enough free space on the disk to save the copy.";
                if (code == 0x13) // write protect
                    return "That drive or folder is read-only, so nothing could be saved there.";
                return "The file could not be written. It may be open in another app, or the disk may be full.";
            }
            if (ex is OutOfMemoryException)
                return "This image is too large to process on this computer.";
            if (ex is InvalidOperationException || ex is ArgumentException ||
                ex is NotSupportedException)
                return ex.Message;
            return "Something went wrong while processing this image. " +
                   "Your original file was not changed.";
        }

        public static string StripMetadata(string inputPath, string outputDir = null)
        {
            if (!File.Exists(inputPath))
                throw new FileNotFoundException("File not found: " + inputPath);

            ImageFormatType currentFmt = DetectFormat(inputPath);
            if (currentFmt == ImageFormatType.Unknown)
                throw new InvalidOperationException(UnsupportedMessage(inputPath));

            // HEIC/AVIF can be opened (with the Windows codec) but not
            // saved, so the clean copy is a JPEG and its name says so.
            ImageFormatType outputFmt = CanSaveFormat(currentFmt)
                ? currentFmt : ImageFormatType.Jpeg;

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            // Extension follows the real format, not whatever the file was named.
            string ext = GetDefaultExtension(outputFmt);

            string candidate = UniqueCandidate(dir, baseName + "_clean", ext);
            string tempPath = TempPathIn(dir, ext);
            try
            {
                if (currentFmt == ImageFormatType.Tiff &&
                    CountTiffPages(inputPath) > 1)
                {
                    // A privacy clean must not silently drop pages.
                    SaveTiffPages(inputPath, tempPath, null);
                }
                else
                {
                    using (Bitmap src = LoadBitmap(inputPath))
                    {
                        PixelFormat pfmt = (outputFmt == ImageFormatType.Jpeg || outputFmt == ImageFormatType.Bmp)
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
                            EncodeBitmap(cleanBmp, outputFmt,
                                outputFmt == ImageFormatType.WebP ? 85 : 92,
                                true, tempPath);
                        }
                    }
                }

                VerifyEncoded(tempPath, outputFmt);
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
            if (fmt == ImageFormatType.Unknown)
                throw new InvalidOperationException(UnsupportedMessage(filePath));
            if (NeedsWindowsCodec(fmt))
            {
                if (ExternalDecoder == null)
                    throw new InvalidOperationException(CodecMissingMessage(fmt));
                try
                {
                    Bitmap decoded = ExternalDecoder(filePath);
                    if (decoded == null)
                        throw new InvalidOperationException(CodecMissingMessage(fmt));
                    return decoded;
                }
                catch (InvalidOperationException) { throw; }
                catch (Exception)
                {
                    throw new InvalidOperationException(CodecMissingMessage(fmt));
                }
            }
            if (fmt == ImageFormatType.Ico)
            {
                // GDI+ quietly picks a small size from a multi-size icon.
                // Parse the directory ourselves and use the largest entry,
                // which is the one the user actually sees in Explorer.
                Bitmap largest = LoadLargestIcoEntry(filePath);
                if (largest != null) return largest;
                // Fall through to GDI+ if the directory is unusual.
            }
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

        // Decodes the largest entry of a multi-size .ico. Entries are
        // either a whole PNG (Vista+) or a BMP DIB whose height covers
        // the colour image plus the 1-bit transparency mask.
        private static Bitmap LoadLargestIcoEntry(string filePath)
        {
            try
            {
                byte[] data = File.ReadAllBytes(filePath);
                if (data.Length < 6) return null;
                int count = data[4] | (data[5] << 8);
                int bestEntry = -1;
                int bestSize = -1;
                for (int i = 0; i < count; i++)
                {
                    int entry = 6 + i * 16;
                    if (entry + 16 > data.Length) break;
                    int w = data[entry] == 0 ? 256 : data[entry];
                    int h = data[entry + 1] == 0 ? 256 : data[entry + 1];
                    int size = Math.Max(w, h);
                    if (size > bestSize)
                    {
                        bestSize = size;
                        bestEntry = entry;
                    }
                }
                if (bestEntry < 0) return null;

                int bytesInRes = BitConverter.ToInt32(data, bestEntry + 8);
                int imageOffset = BitConverter.ToInt32(data, bestEntry + 12);
                if (imageOffset < 0 || bytesInRes <= 0 ||
                    imageOffset + bytesInRes > data.Length)
                    return null;

                // PNG entry?
                if (bytesInRes >= 8 &&
                    data[imageOffset] == 0x89 && data[imageOffset + 1] == 0x50 &&
                    data[imageOffset + 2] == 0x4E && data[imageOffset + 3] == 0x47)
                {
                    using (MemoryStream ms = new MemoryStream(data, imageOffset, bytesInRes))
                    using (Bitmap decoded = new Bitmap(ms))
                    {
                        return DetachBitmap(decoded);
                    }
                }

                // DIB entry: wrap it in a BMP file header. The DIB
                // height is doubled (colour + mask); halve it for the
                // colour image, then apply the mask as transparency
                // when the colour image has no real alpha.
                if (bytesInRes < 40) return null;
                int dibHeaderSize = BitConverter.ToInt32(data, imageOffset);
                if (dibHeaderSize < 40) return null;
                int width = BitConverter.ToInt32(data, imageOffset + 4);
                int doubledHeight = BitConverter.ToInt32(data, imageOffset + 8);
                int bitCount = BitConverter.ToUInt16(data, imageOffset + 14);
                if (width <= 0 || doubledHeight <= 0) return null;
                int height = doubledHeight / 2;

                byte[] bmpFile = new byte[14 + bytesInRes];
                bmpFile[0] = (byte)'B';
                bmpFile[1] = (byte)'M';
                BitConverter.GetBytes(bmpFile.Length).CopyTo(bmpFile, 2);
                // Pixel data offset: header + palette (when indexed).
                int paletteColors = 0;
                if (bitCount <= 8)
                {
                    int colorsUsed = BitConverter.ToInt32(data, imageOffset + 32);
                    paletteColors = colorsUsed > 0 ? colorsUsed : (1 << bitCount);
                }
                int pixelOffset = 14 + dibHeaderSize + paletteColors * 4;
                BitConverter.GetBytes(pixelOffset).CopyTo(bmpFile, 10);
                Array.Copy(data, imageOffset, bmpFile, 14, bytesInRes);
                // Halve the height inside the copied DIB header.
                BitConverter.GetBytes(height).CopyTo(bmpFile, 14 + 8);

                Bitmap result;
                using (MemoryStream ms = new MemoryStream(bmpFile))
                using (Bitmap decoded = new Bitmap(ms))
                {
                    result = DetachBitmap(decoded);
                }

                if (bitCount == 32 && BitmapHasAlpha(result))
                    return result; // real alpha channel, trust it

                // Apply the AND mask: 1 = transparent, rows bottom-up,
                // each row padded to a 32-bit boundary.
                int colorRowBytes = ((width * bitCount + 31) / 32) * 4;
                int maskOffset = imageOffset + dibHeaderSize +
                                 paletteColors * 4 + colorRowBytes * height;
                int maskRowBytes = ((width + 31) / 32) * 4;
                if (maskOffset + maskRowBytes * height > data.Length)
                    return result;

                Bitmap withAlpha = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(withAlpha))
                {
                    g.Clear(Color.Transparent);
                    g.DrawImage(result, 0, 0, width, height);
                }
                result.Dispose();
                for (int y = 0; y < height; y++)
                {
                    int maskRow = maskOffset + (height - 1 - y) * maskRowBytes;
                    for (int x = 0; x < width; x++)
                    {
                        int maskByte = data[maskRow + x / 8];
                        bool transparent = (maskByte & (0x80 >> (x % 8))) != 0;
                        if (transparent)
                            withAlpha.SetPixel(x, y, Color.Transparent);
                    }
                }
                return withAlpha;
            }
            catch { return null; }
        }

        // Every page of a TIFF as detached bitmaps, in order.
        private static List<Bitmap> LoadTiffPages(string filePath)
        {
            List<Bitmap> pages = new List<Bitmap>();
            byte[] bytes = File.ReadAllBytes(filePath);
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Bitmap decoded = new Bitmap(ms))
            {
                int count = Math.Max(1, decoded.GetFrameCount(FrameDimension.Page));
                for (int i = 0; i < count; i++)
                {
                    decoded.SelectActiveFrame(FrameDimension.Page, i);
                    Bitmap page = DetachBitmap(decoded);
                    ApplyExifOrientation(page, decoded);
                    pages.Add(page);
                }
            }
            return pages;
        }

        // Re-encodes every TIFF page (optionally transformed first),
        // so multi-page documents stay multi-page. Metadata is not
        // carried over: pages are redrawn pixels, like every copy.
        private delegate Bitmap PageTransform(Bitmap page);

        private static void SaveTiffPages(string inputPath, string outPath,
            PageTransform transform)
        {
            List<Bitmap> pages = LoadTiffPages(inputPath);
            List<Bitmap> outputs = new List<Bitmap>();
            try
            {
                foreach (Bitmap page in pages)
                {
                    Bitmap output = transform != null ? transform(page) : page;
                    if (!object.ReferenceEquals(output, page))
                        outputs.Add(output);
                    else
                        outputs.Add(page);
                }

                ImageCodecInfo tiffEncoder = GetEncoder(ImageFormat.Tiff);
                using (FileStream fs = new FileStream(outPath, FileMode.Create,
                    FileAccess.Write, FileShare.None))
                {
                    using (EncoderParameters ep = new EncoderParameters(2))
                    {
                        ep.Param[0] = new EncoderParameter(
                            System.Drawing.Imaging.Encoder.SaveFlag,
                            (long)EncoderValue.MultiFrame);
                        ep.Param[1] = new EncoderParameter(
                            System.Drawing.Imaging.Encoder.Compression,
                            (long)EncoderValue.CompressionLZW);
                        outputs[0].Save(fs, tiffEncoder, ep);
                    }

                    using (EncoderParameters ep = new EncoderParameters(1))
                    {
                        for (int i = 1; i < outputs.Count; i++)
                        {
                            ep.Param[0] = new EncoderParameter(
                                System.Drawing.Imaging.Encoder.SaveFlag,
                                (long)EncoderValue.FrameDimensionPage);
                            outputs[0].SaveAdd(outputs[i], ep);
                        }

                        ep.Param[0] = new EncoderParameter(
                            System.Drawing.Imaging.Encoder.SaveFlag,
                            (long)EncoderValue.Flush);
                        outputs[0].SaveAdd(ep);
                    }
                    fs.Flush(true);
                }
            }
            finally
            {
                foreach (Bitmap page in pages) page.Dispose();
                foreach (Bitmap output in outputs)
                {
                    bool isPage = false;
                    foreach (Bitmap page in pages)
                        if (object.ReferenceEquals(output, page)) isPage = true;
                    if (!isPage) output.Dispose();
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
            if (!CanSaveFormat(targetFormat))
                throw new NotSupportedException(
                    "Veqlo Quick cannot save " + GetFormatDisplayName(targetFormat) +
                    " files. It can open them (when Windows has the codec) and " +
                    "convert them to JPG, PNG or WebP.");

            ImageFormatType sourceFmt = DetectFormat(inputPath);
            if (sourceFmt == ImageFormatType.Unknown)
                throw new InvalidOperationException(UnsupportedMessage(inputPath));

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            string ext = GetDefaultExtension(targetFormat);
            // Same format in, same format out: say so in the name
            // instead of a mysterious "photo (1).png".
            string candidateName = sourceFmt == targetFormat
                ? baseName + "_converted" : baseName;
            string candidate = UniqueCandidate(dir, candidateName, ext);
            string tempPath = TempPathIn(dir, ext);

            try
            {
                if (sourceFmt == ImageFormatType.Tiff &&
                    targetFormat == ImageFormatType.Tiff &&
                    CountTiffPages(inputPath) > 1)
                {
                    SaveTiffPages(inputPath, tempPath, null);
                }
                else
                {
                    using (Bitmap srcBmp = LoadBitmap(inputPath))
                    {
                        EncodeBitmap(srcBmp, targetFormat, quality, preserveAlpha, tempPath);
                    }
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
                    case ImageFormatType.Gif: SaveAsGif(source, outPath); break;
                    default: throw new NotSupportedException(
                        "Veqlo Quick cannot save " + GetFormatDisplayName(format) + " files.");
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
                throw new InvalidOperationException(UnsupportedMessage(inputPath));
            if (currentFmt == ImageFormatType.Ico)
                throw new InvalidOperationException("ICO files cannot be compressed further. Convert to PNG or WebP instead.");
            if (NeedsWindowsCodec(currentFmt))
                throw new InvalidOperationException(
                    GetFormatDisplayName(currentFmt) + " is already a very compact format, " +
                    "and Veqlo Quick cannot save it. Convert it to JPG or WebP instead — " +
                    "that copy can be compressed like any other.");

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            string ext = GetDefaultExtension(currentFmt);
            string candidate = UniqueCandidate(dir, baseName + "_compressed", ext);
            string tempPath = TempPathIn(dir, ext);

            try
            {
                if (currentFmt == ImageFormatType.Tiff &&
                    CountTiffPages(inputPath) > 1)
                {
                    SaveTiffPages(inputPath, tempPath, null);
                    newSize = new FileInfo(tempPath).Length;
                }
                else
                {
                    using (Bitmap srcBmp = LoadBitmap(inputPath))
                    {
                        EncodeCompressed(srcBmp, currentFmt, qualityLevel, tempPath, stripMetadata ? null : ReadPropertyItems(inputPath));
                        newSize = new FileInfo(tempPath).Length;

                        if (newSize >= originalSize && qualityLevel > 20 &&
                            currentFmt != ImageFormatType.Gif)
                        {
                            // One more try, noticeably more aggressive, same format.
                            // (GIF has no quality dial, so retrying changes nothing.)
                            int aggressiveQuality = Math.Max(15, qualityLevel - 30);
                            EncodeCompressed(srcBmp, currentFmt, aggressiveQuality, tempPath, stripMetadata ? null : ReadPropertyItems(inputPath));
                            newSize = new FileInfo(tempPath).Length;
                        }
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
                case ImageFormatType.Gif: SaveAsGif(bmp, outPath); break;
                default: throw new NotSupportedException(
                    "Veqlo Quick cannot compress " + GetFormatDisplayName(format) +
                    " files. Convert to JPG or WebP instead.");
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
                throw new InvalidOperationException(UnsupportedMessage(inputPath));
            if (currentFmt == ImageFormatType.Ico)
                throw new InvalidOperationException("ICO files cannot be compressed further. Convert to PNG or WebP instead.");
            if (NeedsWindowsCodec(currentFmt))
                throw new InvalidOperationException(
                    GetFormatDisplayName(currentFmt) + " is already a very compact format, " +
                    "and Veqlo Quick cannot save it. Convert it to JPG or WebP instead.");
            if (currentFmt == ImageFormatType.Gif)
                throw new InvalidOperationException(
                    "A GIF has no quality dial to turn down, so Veqlo Quick cannot promise " +
                    "an exact size for it. Convert it to WebP, or resize it first.");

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
                throw new InvalidOperationException(UnsupportedMessage(inputPath));

            // HEIC/AVIF resize to a JPEG copy; the extension says so.
            ImageFormatType outputFmt = CanSaveFormat(currentFmt)
                ? currentFmt : ImageFormatType.Jpeg;

            string dir = ResolveOutputDir(inputPath, outputDir);
            string baseName = Path.GetFileNameWithoutExtension(inputPath);
            string ext = GetDefaultExtension(outputFmt);
            string tempPath = TempPathIn(dir, ext);

            try
            {
                int finalW = 0;
                int finalH = 0;

                if (currentFmt == ImageFormatType.Tiff &&
                    CountTiffPages(inputPath) > 1)
                {
                    // Every page resized, document stays a document.
                    SaveTiffPages(inputPath, tempPath, delegate(Bitmap page)
                    {
                        int pageW, pageH;
                        ComputeResizeDimensions(page.Width, page.Height,
                            targetWidth, targetHeight, fitMode,
                            autoSwapOrientation, preventUpscale,
                            out pageW, out pageH);
                        if (finalW == 0) { finalW = pageW; finalH = pageH; }
                        return ResizeBitmap(page, pageW, pageH, fitMode,
                            PixelFormat.Format32bppArgb);
                    });
                }
                else
                {
                    using (Bitmap srcBmp = LoadBitmap(inputPath))
                    {
                        ComputeResizeDimensions(srcBmp.Width, srcBmp.Height, targetWidth, targetHeight,
                            fitMode, autoSwapOrientation, preventUpscale, out finalW, out finalH);

                        PixelFormat pfmt = (outputFmt == ImageFormatType.Jpeg || outputFmt == ImageFormatType.Bmp) ?
                            PixelFormat.Format24bppRgb : PixelFormat.Format32bppArgb;

                        using (Bitmap resizedBmp = ResizeBitmap(
                            srcBmp, finalW, finalH, fitMode, pfmt))
                        {
                            EncodeBitmap(resizedBmp, outputFmt, 92, true, tempPath);
                        }
                    }
                }

                VerifyEncoded(tempPath, outputFmt);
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

        // Draws src into a new bitmap of exactly finalW x finalH,
        // cropping for Fill and stretching otherwise (Fit callers
        // pass already-proportional dimensions).
        private static Bitmap ResizeBitmap(Bitmap srcBmp, int finalW, int finalH,
            ResizeFitMode fitMode, PixelFormat pfmt)
        {
            Bitmap resizedBmp = new Bitmap(finalW, finalH, pfmt);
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
            return resizedBmp;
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

        // GIF via GDI+: 256-colour palette, on/off transparency.
        // Animated GIFs are written as a still first frame; the UI
        // says so before the user commits (see ImageInfo.Note).
        private static void SaveAsGif(Bitmap bmp, string outPath)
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
                    destBmp.Save(fs, ImageFormat.Gif);
                    fs.Flush(true);
                }
            }
        }

        private static void SaveAsIco(Bitmap bmp, string outPath)
        {
            // The sizes Windows actually asks for, largest first.
            int[] standardSizes = new int[] { 256, 128, 64, 48, 32, 24, 16 };
            List<int> validSizes = new List<int>();
            int longestSide = Math.Max(bmp.Width, bmp.Height);

            foreach (int sz in standardSizes)
            {
                if (longestSide >= sz)
                    validSizes.Add(sz);
            }
            // Keep the source's own size too when it is not standard,
            // so a 100px logo does not lose its exact rendering.
            if (longestSide >= 16 && longestSide < 256 &&
                !validSizes.Contains(longestSide))
            {
                validSizes.Add(longestSide);
                validSizes.Sort(delegate(int a, int b) { return b.CompareTo(a); });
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
                case ImageFormatType.Gif: return "GIF";
                case ImageFormatType.Heic: return "HEIC";
                case ImageFormatType.Avif: return "AVIF";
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
                case ImageFormatType.Gif: return ".gif";
                case ImageFormatType.Heic: return ".heic";
                case ImageFormatType.Avif: return ".avif";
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
            if (File.Exists(dir))
                throw new InvalidOperationException(
                    "The destination is a file, not a folder. Choose a folder to save into.");
            Directory.CreateDirectory(dir);
            EnsureWritable(dir);
            return dir;
        }

        // Fail before doing the work, with a clear sentence, when the
        // destination cannot be written (read-only folder, no
        // permission, locked-down drive). The probe file is removed
        // immediately and never touches the user's files.
        private static void EnsureWritable(string dir)
        {
            string probe = Path.Combine(dir,
                ".veqlo_probe_" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream fs = new FileStream(probe, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None))
                {
                    fs.WriteByte(0);
                }
            }
            catch (UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    "Windows did not allow saving into that folder. It may be " +
                    "read-only or need permission. Choose a different destination " +
                    "folder — your original file was not changed.");
            }
            catch (IOException)
            {
                throw new InvalidOperationException(
                    "That folder could not be written to. It may be read-only, " +
                    "full, or on a drive that is no longer available. Choose a " +
                    "different destination folder — your original file was not changed.");
            }
            finally
            {
                DeleteQuietly(probe);
            }
        }

        // Windows caps one file name at 255 characters. A very long
        // source name plus our suffix must still fit, so trim the
        // middle of the name and mark the trim honestly with "…".
        public static string TrimBaseName(string baseName, string ext)
        {
            const int MaxNameLength = 200;
            if (string.IsNullOrEmpty(baseName)) return "image";
            int budget = MaxNameLength - (ext != null ? ext.Length : 0);
            if (baseName.Length <= budget) return baseName;
            int keep = Math.Max(8, budget - 1);
            int head = keep * 2 / 3;
            int tail = keep - head;
            return baseName.Substring(0, head) + "…" +
                   baseName.Substring(baseName.Length - tail);
        }

        private static string UniqueCandidate(string dir, string baseName, string ext)
        {
            baseName = TrimBaseName(baseName, ext);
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
                // A multi-page TIFF estimate must encode every page,
                // or it promises a fraction of the real file.
                if (targetFormat == ImageFormatType.Tiff &&
                    DetectFormat(inputPath) == ImageFormatType.Tiff &&
                    CountTiffPages(inputPath) > 1)
                {
                    SaveTiffPages(inputPath, tempPath, null);
                    return new FileInfo(tempPath).Length;
                }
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

        // Full-resolution PNG bytes for the clipboard. Copying an
        // image must never silently shrink it.
        public static byte[] GetPngBytes(string inputPath)
        {
            using (Bitmap src = LoadBitmap(inputPath))
            using (MemoryStream ms = new MemoryStream())
            {
                src.Save(ms, ImageFormat.Png);
                return ms.ToArray();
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
