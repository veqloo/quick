using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;
using VeqloQuick;

namespace VeqloQuickTests
{
    class Program
    {
        static int totalTests = 0;
        static int passedTests = 0;
        static int failedTests = 0;

        static void Assert(bool condition, string testName, string details = "")
        {
            totalTests++;
            if (condition)
            {
                passedTests++;
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("[PASS] " + testName + (string.IsNullOrEmpty(details) ? "" : " (" + details + ")"));
            }
            else
            {
                failedTests++;
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[FAIL] " + testName + (string.IsNullOrEmpty(details) ? "" : " (" + details + ")"));
            }
            Console.ResetColor();
        }

        static void Main()
        {
            Console.WriteLine("==============================================================");
            Console.WriteLine("   Veqlo Quick v1.3 - Comprehensive Test Suite                ");
            Console.WriteLine("==============================================================");

            string tempDir = Path.Combine(Path.GetTempPath(), "VeqloQuick_Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            try
            {
                Test_JpgToPng(tempDir);
                Test_PngToJpg(tempDir);
                Test_TransparentPngToJpg(tempDir);
                Test_PngToWebp(tempDir);
                Test_WebpToPng(tempDir);
                Test_PngToIco(tempDir);
                Test_PngToBmp(tempDir);
                Test_BmpToTiff(tempDir);
                Test_Compression(tempDir);
                Test_Resizing(tempDir);
                Test_OriginalFilePreservation(tempDir);
                Test_CollisionAvoidance(tempDir);
                Test_InvalidAndCorruptFiles(tempDir);
                Test_LargeHighResolutionImage(tempDir);
                Test_MetadataInspection(tempDir);
                Test_MetadataStripping(tempDir);
                Test_ResizeFitMode(tempDir);
                Test_ResizeFillMode(tempDir);
                Test_ResizeAutoSwapOrientation(tempDir);
                Test_CompressToTargetSize(tempDir);
                Test_PngCompressionQuantizes(tempDir);
                Test_BmpCompressStaysBmpOrRefuses(tempDir);
                Test_TiffCompressStaysTiff(tempDir);
                Test_IcoStripMetadataStaysIco(tempDir);
                Test_RenamedCorruptFileRejected(tempDir);
                Test_UnicodeAndSpacePath(tempDir);
                Test_ExifOrientationApplied(tempDir);
                Test_GpsMetadataParsed(tempDir);
                Test_TargetSizeUnreachableThrows(tempDir);
                Test_ResizeNameReflectsRealSize(tempDir);
                Test_PreventUpscaleFit(tempDir);
                Test_PreserveAlphaOffFlattens(tempDir);
                Test_EstimateAndThumbnail(tempDir);
                Test_OutputDirCreated(tempDir);
                Test_GifRoundTrip(tempDir);
                Test_AnimatedGifHonestNote(tempDir);
                Test_ApngFrameCount(tempDir);
                Test_MultiPageTiffPreserved(tempDir);
                Test_IcoMultiSizeLargestUsed(tempDir);
                Test_IcoDibEntryWithMask(tempDir);
                Test_HeicAvifDetectionAndCodecMessage(tempDir);
                Test_SvgExplainedNotCrashed(tempDir);
                Test_SameFormatConvertSuffix(tempDir);
                Test_LongFileNameTrimmed(tempDir);
                Test_ColorProfileDetected(tempDir);
                Test_FriendlyErrorMessages(tempDir);
                Test_FullSizePngBytes(tempDir);
                Test_OutputDirIsFileRefused(tempDir);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }

            Console.WriteLine("==============================================================");
            Console.WriteLine(string.Format("Total Tests: {0} | Passed: {1} | Failed: {2}", totalTests, passedTests, failedTests));
            Console.WriteLine("==============================================================");

            if (failedTests > 0)
            {
                Environment.Exit(1);
            }
        }

        static string ComputeFileSha256(string filePath)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(filePath))
            {
                byte[] hash = sha.ComputeHash(fs);
                return BitConverter.ToString(hash).Replace("-", "");
            }
        }

        static void Test_JpgToPng(string dir)
        {
            string jpg = Path.Combine(dir, "photo.jpg");
            using (Bitmap bmp = new Bitmap(200, 150))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.CornflowerBlue); }
                bmp.Save(jpg, ImageFormat.Jpeg);
            }

            string outPng = ImageEngine.Convert(jpg, ImageFormatType.Png);
            Assert(File.Exists(outPng), "JPG -> PNG exists");
            Assert(ImageEngine.DetectFormat(outPng) == ImageFormatType.Png, "JPG -> PNG format signature valid");

            byte[] header = new byte[8];
            using (FileStream fs = File.OpenRead(outPng)) { fs.Read(header, 0, 8); }
            Assert(header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47, "JPG -> PNG has 8-byte PNG magic header");

            using (Image check = Image.FromFile(outPng))
            {
                Assert(check.Width == 200 && check.Height == 150, "JPG -> PNG decoded dimensions match 200x150");
            }
        }

        static void Test_PngToJpg(string dir)
        {
            string png = Path.Combine(dir, "graphic.png");
            using (Bitmap bmp = new Bitmap(180, 120))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.MediumPurple); }
                bmp.Save(png, ImageFormat.Png);
            }

            string outJpg = ImageEngine.Convert(png, ImageFormatType.Jpeg);
            Assert(File.Exists(outJpg), "PNG -> JPG exists");
            Assert(ImageEngine.DetectFormat(outJpg) == ImageFormatType.Jpeg, "PNG -> JPG format signature valid");

            byte[] header = new byte[3];
            using (FileStream fs = File.OpenRead(outJpg)) { fs.Read(header, 0, 3); }
            Assert(header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF, "PNG -> JPG has JPEG SOI 0xFFD8FF");

            using (Image check = Image.FromFile(outJpg))
            {
                Assert(check.Width == 180 && check.Height == 120, "PNG -> JPG decoded dimensions match 180x120");
            }
        }

        static void Test_TransparentPngToJpg(string dir)
        {
            string png = Path.Combine(dir, "alpha_logo.png");
            using (Bitmap bmp = new Bitmap(100, 100, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillEllipse(Brushes.Crimson, 20, 20, 60, 60);
                }
                bmp.Save(png, ImageFormat.Png);
            }

            string outJpg = ImageEngine.Convert(png, ImageFormatType.Jpeg);
            Assert(File.Exists(outJpg), "Transparent PNG -> JPG exists");

            // Verify corner pixel is white (composited over white, not ugly black)
            using (Bitmap check = new Bitmap(outJpg))
            {
                Color corner = check.GetPixel(5, 5);
                Assert(corner.R > 240 && corner.G > 240 && corner.B > 240, "Transparent area composited with white matte", string.Format("RGB={0},{1},{2}", corner.R, corner.G, corner.B));
            }
        }

        static void Test_PngToWebp(string dir)
        {
            string png = Path.Combine(dir, "source_webp.png");
            using (Bitmap bmp = new Bitmap(240, 160))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.DarkSeaGreen); }
                bmp.Save(png, ImageFormat.Png);
            }

            string outWebp = ImageEngine.Convert(png, ImageFormatType.WebP);
            Assert(File.Exists(outWebp), "PNG -> WebP exists");
            Assert(ImageEngine.DetectFormat(outWebp) == ImageFormatType.WebP, "PNG -> WebP detected as genuine WebP");

            byte[] header = new byte[12];
            using (FileStream fs = File.OpenRead(outWebp)) { fs.Read(header, 0, 12); }
            Assert(header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                   header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50, "PNG -> WebP has RIFF...WEBP header");

            ImageInfo info = ImageEngine.Inspect(outWebp);
            Assert(info.Width == 240 && info.Height == 160, "WebP inspected dimensions match 240x160");
        }

        static void Test_WebpToPng(string dir)
        {
            string webp = Path.Combine(dir, "source.webp");
            using (Bitmap bmp = new Bitmap(160, 160))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Gold); }
                string tempPng = Path.Combine(dir, "temp_for_webp.png");
                bmp.Save(tempPng, ImageFormat.Png);
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = ImageEngine.GetCWebpPath(),
                    Arguments = string.Format("-q 80 \"{0}\" -o \"{1}\"", tempPng, webp),
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using (Process p = Process.Start(psi)) { p.WaitForExit(); }
                File.Delete(tempPng);
            }

            string outPng = ImageEngine.Convert(webp, ImageFormatType.Png);
            Assert(File.Exists(outPng), "WebP -> PNG exists");
            Assert(ImageEngine.DetectFormat(outPng) == ImageFormatType.Png, "WebP -> PNG detected as genuine PNG");

            using (Image img = Image.FromFile(outPng))
            {
                Assert(img.Width == 160 && img.Height == 160, "WebP -> PNG decoded dimensions match 160x160");
            }
        }

        static void Test_PngToIco(string dir)
        {
            string png = Path.Combine(dir, "app_icon.png");
            using (Bitmap bmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillEllipse(Brushes.RoyalBlue, 20, 20, 216, 216);
                }
                bmp.Save(png, ImageFormat.Png);
            }

            string outIco = ImageEngine.Convert(png, ImageFormatType.Ico);
            Assert(File.Exists(outIco), "PNG -> ICO exists");
            Assert(ImageEngine.DetectFormat(outIco) == ImageFormatType.Ico, "PNG -> ICO detected as genuine ICO");

            byte[] header = new byte[4];
            using (FileStream fs = File.OpenRead(outIco)) { fs.Read(header, 0, 4); }
            Assert(header[0] == 0x00 && header[1] == 0x00 && header[2] == 0x01 && header[3] == 0x00, "ICO header is 00 00 01 00");

            using (Icon ico = new Icon(outIco))
            {
                Assert(ico.Width > 0 && ico.Height > 0, "Icon loaded natively by Windows Icon class");
            }
        }

        static void Test_PngToBmp(string dir)
        {
            string png = Path.Combine(dir, "raster.png");
            using (Bitmap bmp = new Bitmap(100, 100))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.SlateGray); }
                bmp.Save(png, ImageFormat.Png);
            }

            string outBmp = ImageEngine.Convert(png, ImageFormatType.Bmp);
            Assert(File.Exists(outBmp), "PNG -> BMP exists");
            Assert(ImageEngine.DetectFormat(outBmp) == ImageFormatType.Bmp, "PNG -> BMP detected as BMP");

            byte[] header = new byte[2];
            using (FileStream fs = File.OpenRead(outBmp)) { fs.Read(header, 0, 2); }
            Assert(header[0] == 0x42 && header[1] == 0x4D, "BMP header signature is 'BM'");
        }

        static void Test_BmpToTiff(string dir)
        {
            string bmpPath = Path.Combine(dir, "image.bmp");
            using (Bitmap bmp = new Bitmap(100, 100))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Teal); }
                bmp.Save(bmpPath, ImageFormat.Bmp);
            }

            string outTiff = ImageEngine.Convert(bmpPath, ImageFormatType.Tiff);
            Assert(File.Exists(outTiff), "BMP -> TIFF exists");
            Assert(ImageEngine.DetectFormat(outTiff) == ImageFormatType.Tiff, "BMP -> TIFF detected as TIFF");
        }

        static void Test_Compression(string dir)
        {
            string jpg = Path.Combine(dir, "uncompressed.jpg");
            using (Bitmap bmp = new Bitmap(1200, 900))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    for (int i = 0; i < 200; i++)
                    {
                        g.DrawLine(Pens.Navy, i * 6, 0, i * 6, 900);
                        g.DrawLine(Pens.Orange, 0, i * 4, 1200, i * 4);
                    }
                }
                // Save at 100% quality
                ImageCodecInfo encoder = null;
                foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.FormatID == ImageFormat.Jpeg.Guid) encoder = c;
                EncoderParameters ep = new EncoderParameters(1);
                ep.Param[0] = new EncoderParameter(Encoder.Quality, 100L);
                bmp.Save(jpg, encoder, ep);
            }

            long origSize, compSize;
            string compJpg = ImageEngine.Compress(jpg, 60, out origSize, out compSize);

            Assert(File.Exists(compJpg), "Compressed file exists");
            Assert(compSize < origSize, "Compressed file size is strictly smaller than original", string.Format("{0} -> {1} bytes", origSize, compSize));

            using (Image check = Image.FromFile(compJpg))
            {
                Assert(check.Width == 1200 && check.Height == 900, "Compressed image dimensions preserved");
            }
        }

        static void Test_Resizing(string dir)
        {
            string png = Path.Combine(dir, "to_resize.png");
            using (Bitmap bmp = new Bitmap(1600, 1200))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.DodgerBlue); }
                bmp.Save(png, ImageFormat.Png);
            }

            int rW, rH;
            string resized = ImageEngine.Resize(png, 800, 600, out rW, out rH);

            Assert(File.Exists(resized), "Resized file exists");
            Assert(rW == 800 && rH == 600, "Resize returned correct dimensions (800x600)");

            using (Image check = Image.FromFile(resized))
            {
                Assert(check.Width == 800 && check.Height == 600, "Resized image file has exact dimensions 800x600");
            }
        }

        static void Test_OriginalFilePreservation(string dir)
        {
            string orig = Path.Combine(dir, "immutable.jpg");
            using (Bitmap bmp = new Bitmap(400, 300))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.IndianRed); }
                bmp.Save(orig, ImageFormat.Jpeg);
            }

            string hashBefore = ComputeFileSha256(orig);

            // Run convert, compress, and resize
            ImageEngine.Convert(orig, ImageFormatType.Png);
            long o, c;
            try { ImageEngine.Compress(orig, 50, out o, out c); } catch { }
            int rw, rh;
            ImageEngine.Resize(orig, 200, 150, out rw, out rh);

            string hashAfter = ComputeFileSha256(orig);
            Assert(hashBefore == hashAfter, "Original file hash is 100% unchanged after operations");
        }

        static void Test_CollisionAvoidance(string dir)
        {
            string src = Path.Combine(dir, "test_file.jpg");
            using (Bitmap bmp = new Bitmap(100, 100))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Crimson); }
                bmp.Save(src, ImageFormat.Jpeg);
            }

            string out1 = ImageEngine.Convert(src, ImageFormatType.Png);
            string out2 = ImageEngine.Convert(src, ImageFormatType.Png);
            string out3 = ImageEngine.Convert(src, ImageFormatType.Png);

            Assert(out1 != out2 && out2 != out3, "Auto-increment collision naming produced unique files");
            Assert(File.Exists(out1) && File.Exists(out2) && File.Exists(out3), "All collision copies exist simultaneously");
        }

        static void Test_InvalidAndCorruptFiles(string dir)
        {
            string emptyFile = Path.Combine(dir, "empty.jpg");
            File.WriteAllBytes(emptyFile, new byte[0]);

            bool threwEmpty = false;
            try { ImageEngine.Inspect(emptyFile); } catch { threwEmpty = true; }
            Assert(threwEmpty, "Empty file (0 bytes) rejected safely");

            string corruptFile = Path.Combine(dir, "corrupt.png");
            File.WriteAllText(corruptFile, "Not a real PNG at all!");

            bool threwCorrupt = false;
            try { ImageEngine.Convert(corruptFile, ImageFormatType.Jpeg); } catch { threwCorrupt = true; }
            Assert(threwCorrupt, "Corrupt file rejected safely");
        }

        static void Test_LargeHighResolutionImage(string dir)
        {
            string largeJpg = Path.Combine(dir, "large_4k.jpg");
            using (Bitmap bmp = new Bitmap(3840, 2160))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.DarkBlue); }
                bmp.Save(largeJpg, ImageFormat.Jpeg);
            }

            string outPng = ImageEngine.Convert(largeJpg, ImageFormatType.Png);
            Assert(File.Exists(outPng), "4K image converted to PNG successfully");

            using (Image check = Image.FromFile(outPng))
            {
                Assert(check.Width == 3840 && check.Height == 2160, "4K image dimensions preserved (3840x2160)");
            }
        }

        static void Test_MetadataInspection(string dir)
        {
            string src = Path.Combine(dir, "meta_test.jpg");
            using (Bitmap bmp = new Bitmap(1920, 1080))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.DarkOliveGreen); }
                bmp.Save(src, ImageFormat.Jpeg);
            }

            ImageMetadata meta = ImageEngine.GetMetadata(src);
            Assert(meta.Width == 1920 && meta.Height == 1080, "Metadata dimensions match 1920x1080");
            Assert(meta.AspectRatio == 1.78, "Metadata aspect ratio matches 1.78");
            Assert(meta.MegaPixels == 2.1, "Metadata megapixels matches 2.1");
            Assert(!string.IsNullOrEmpty(meta.ColorDepth), "Metadata color depth reported");
        }

        static void Test_MetadataStripping(string dir)
        {
            string src = Path.Combine(dir, "strip_test.jpg");
            using (Bitmap bmp = new Bitmap(500, 400))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Purple); }
                bmp.Save(src, ImageFormat.Jpeg);
            }

            string clean = ImageEngine.StripMetadata(src);
            Assert(File.Exists(clean), "Stripped metadata file exists");
            Assert(clean.EndsWith("_clean.jpg"), "Stripped file has clean suffix");
            using (Image img = Image.FromFile(clean))
            {
                Assert(img.Width == 500 && img.Height == 400, "Clean image dimensions preserved (500x400)");
            }
        }

        static void Test_ResizeFitMode(string dir)
        {
            string src = Path.Combine(dir, "fit_test.png");
            using (Bitmap bmp = new Bitmap(800, 600))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Coral); }
                bmp.Save(src, ImageFormat.Png);
            }

            int outW, outH;
            string res = ImageEngine.Resize(src, 400, 400, ResizeFitMode.Fit, false, false, out outW, out outH);
            Assert(File.Exists(res), "Resize Fit file exists");
            Assert(outW == 400 && outH == 300, "Resize Fit preserved 4:3 aspect ratio (400x300)");
        }

        static void Test_ResizeFillMode(string dir)
        {
            string src = Path.Combine(dir, "fill_test.png");
            using (Bitmap bmp = new Bitmap(800, 600))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.MediumSeaGreen); }
                bmp.Save(src, ImageFormat.Png);
            }

            int outW, outH;
            string res = ImageEngine.Resize(src, 400, 400, ResizeFitMode.Fill, false, false, out outW, out outH);
            Assert(File.Exists(res), "Resize Fill file exists");
            Assert(outW == 400 && outH == 400, "Resize Fill cropped to exact 400x400 box");
        }

        static void Test_ResizeAutoSwapOrientation(string dir)
        {
            string src = Path.Combine(dir, "portrait_test.jpg");
            using (Bitmap bmp = new Bitmap(600, 800))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Gold); }
                bmp.Save(src, ImageFormat.Jpeg);
            }

            int outW, outH;
            string res = ImageEngine.Resize(src, 400, 300, ResizeFitMode.Fit, true, false, out outW, out outH);
            Assert(File.Exists(res), "Resize AutoSwap file exists");
            Assert(outW == 300 && outH == 400, "Auto-swap orientation correctly swapped landscape target to portrait (300x400)");
        }

        static void Test_CompressToTargetSize(string dir)
        {
            string src = Path.Combine(dir, "target_size.jpg");
            using (Bitmap bmp = new Bitmap(1400, 1000))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    for (int i = 0; i < 200; i++)
                    {
                        g.DrawLine(Pens.Indigo, i * 7, 0, i * 7, 1000);
                        g.DrawLine(Pens.Crimson, 0, i * 5, 1400, i * 5);
                    }
                }
                ImageCodecInfo encoder = null;
                foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.FormatID == ImageFormat.Jpeg.Guid) encoder = c;
                EncoderParameters ep = new EncoderParameters(1);
                ep.Param[0] = new EncoderParameter(Encoder.Quality, 100L);
                bmp.Save(src, encoder, ep);
            }

            long targetBytes = 450 * 1024;
            long o, n;
            string comp = ImageEngine.CompressToTargetSize(src, targetBytes, true, out o, out n);
            Assert(File.Exists(comp), "Target size compressed file exists");
            Assert(n <= targetBytes || n < o, "Target size compressed file size is below ceiling or minimized", string.Format("{0} -> {1} bytes (target {2})", o, n, targetBytes));
        }

        static Bitmap MakeNoisyBitmap(int width, int height, int seed)
        {
            Bitmap bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            Random random = new Random(seed);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bmp.SetPixel(x, y, Color.FromArgb(255,
                        random.Next(256), random.Next(256), random.Next(256)));
                }
            }
            return bmp;
        }

        static void Test_PngCompressionQuantizes(string dir)
        {
            string png = Path.Combine(dir, "noisy.png");
            using (Bitmap bmp = MakeNoisyBitmap(400, 300, 42))
            {
                bmp.Save(png, ImageFormat.Png);
            }

            long origSize, compSize;
            string comp = ImageEngine.Compress(png, 50, out origSize, out compSize);
            Assert(File.Exists(comp), "PNG compress output exists");
            Assert(ImageEngine.DetectFormat(comp) == ImageFormatType.Png,
                "PNG compress output is really PNG");
            Assert(compSize < origSize,
                "PNG quantization makes the file smaller",
                string.Format("{0} -> {1} bytes", origSize, compSize));
            using (Image check = Image.FromFile(comp))
            {
                Assert(check.Width == 400 && check.Height == 300,
                    "PNG compress keeps dimensions");
            }
        }

        static void Test_BmpCompressStaysBmpOrRefuses(string dir)
        {
            string bmpPath = Path.Combine(dir, "plain.bmp");
            using (Bitmap bmp = MakeNoisyBitmap(200, 150, 7))
            {
                bmp.Save(bmpPath, ImageFormat.Bmp);
            }

            long origSize, compSize;
            try
            {
                string comp = ImageEngine.Compress(bmpPath, 50, out origSize, out compSize);
                Assert(ImageEngine.DetectFormat(comp) == ImageFormatType.Bmp,
                    "BMP compress output is really BMP (not renamed JPEG)");
                Assert(comp.EndsWith(".bmp"), "BMP compress keeps .bmp extension");
            }
            catch (InvalidOperationException)
            {
                Assert(true, "BMP compress honestly refuses when it cannot shrink");
            }
        }

        static void Test_TiffCompressStaysTiff(string dir)
        {
            string tiff = Path.Combine(dir, "scan.tiff");
            using (Bitmap bmp = MakeNoisyBitmap(300, 200, 9))
            {
                bmp.Save(tiff, ImageFormat.Tiff);
            }

            long origSize, compSize;
            try
            {
                string comp = ImageEngine.Compress(tiff, 50, out origSize, out compSize);
                Assert(ImageEngine.DetectFormat(comp) == ImageFormatType.Tiff,
                    "TIFF compress output is really TIFF");
            }
            catch (InvalidOperationException)
            {
                Assert(true, "TIFF compress honestly refuses when it cannot shrink");
            }
        }

        static void Test_IcoStripMetadataStaysIco(string dir)
        {
            string png = Path.Combine(dir, "icon_source.png");
            using (Bitmap bmp = new Bitmap(128, 128, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.RoyalBlue); }
                bmp.Save(png, ImageFormat.Png);
            }
            string ico = ImageEngine.Convert(png, ImageFormatType.Ico);
            string clean = ImageEngine.StripMetadata(ico);
            Assert(ImageEngine.DetectFormat(clean) == ImageFormatType.Ico,
                "ICO privacy clean output is really ICO (not renamed PNG)");
            Assert(clean.EndsWith(".ico"), "ICO privacy clean keeps .ico extension");
        }

        static void Test_RenamedCorruptFileRejected(string dir)
        {
            string fake = Path.Combine(dir, "fake.png");
            File.WriteAllText(fake, "this is not a png, whatever the name says");
            Assert(ImageEngine.DetectFormat(fake) == ImageFormatType.Unknown,
                "Renamed corrupt file is not trusted by extension");

            bool threw = false;
            try { ImageEngine.Inspect(fake); } catch { threw = true; }
            Assert(threw, "Inspect rejects renamed corrupt file");
        }

        static void Test_UnicodeAndSpacePath(string dir)
        {
            string subDir = Path.Combine(dir, "diseño rápido — fotos");
            Directory.CreateDirectory(subDir);
            string jpg = Path.Combine(subDir, "foto ñandú (1).jpg");
            using (Bitmap bmp = new Bitmap(120, 90))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Teal); }
                bmp.Save(jpg, ImageFormat.Jpeg);
            }

            string png = ImageEngine.Convert(jpg, ImageFormatType.Png);
            Assert(File.Exists(png), "Convert works with spaces and unicode in path");
            string webp = ImageEngine.Convert(jpg, ImageFormatType.WebP);
            Assert(File.Exists(webp) &&
                   ImageEngine.DetectFormat(webp) == ImageFormatType.WebP,
                "WebP convert works with spaces and unicode in path");
        }

        static PropertyItem MakePropertyItem(int id, short type, byte[] value)
        {
            PropertyItem item = (PropertyItem)System.Runtime.Serialization
                .FormatterServices.GetUninitializedObject(typeof(PropertyItem));
            item.Id = id;
            item.Type = type;
            item.Value = value;
            item.Len = value.Length;
            return item;
        }

        static void Test_ExifOrientationApplied(string dir)
        {
            string jpg = Path.Combine(dir, "sideways.jpg");
            using (Bitmap bmp = new Bitmap(200, 100))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Orange); }
                // Orientation 6 = stored sideways, display rotated 90 degrees.
                bmp.SetPropertyItem(MakePropertyItem(0x0112, 3,
                    BitConverter.GetBytes((ushort)6)));
                bmp.Save(jpg, ImageFormat.Jpeg);
            }

            ImageInfo info = ImageEngine.Inspect(jpg);
            Assert(info.Width == 100 && info.Height == 200,
                "Inspect reports oriented dimensions",
                string.Format("{0}x{1}", info.Width, info.Height));

            string png = ImageEngine.Convert(jpg, ImageFormatType.Png);
            using (Image check = Image.FromFile(png))
            {
                Assert(check.Width == 100 && check.Height == 200,
                    "Converted copy is upright (100x200)");
            }
        }

        static byte[] Rational(uint numerator, uint denominator)
        {
            byte[] bytes = new byte[8];
            Array.Copy(BitConverter.GetBytes(numerator), 0, bytes, 0, 4);
            Array.Copy(BitConverter.GetBytes(denominator), 0, bytes, 4, 4);
            return bytes;
        }

        static void Test_GpsMetadataParsed(string dir)
        {
            string jpg = Path.Combine(dir, "located.jpg");
            using (Bitmap bmp = new Bitmap(100, 100))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Green); }
                bmp.SetPropertyItem(MakePropertyItem(0x0001, 2,
                    System.Text.Encoding.ASCII.GetBytes("N\0")));
                byte[] lat = new byte[24];
                Array.Copy(Rational(40, 1), 0, lat, 0, 8);
                Array.Copy(Rational(26, 1), 0, lat, 8, 8);
                Array.Copy(Rational(3000, 100), 0, lat, 16, 8);
                bmp.SetPropertyItem(MakePropertyItem(0x0002, 5, lat));
                bmp.SetPropertyItem(MakePropertyItem(0x0003, 2,
                    System.Text.Encoding.ASCII.GetBytes("W\0")));
                byte[] lon = new byte[24];
                Array.Copy(Rational(3, 1), 0, lon, 0, 8);
                Array.Copy(Rational(42, 1), 0, lon, 8, 8);
                Array.Copy(Rational(0, 1), 0, lon, 16, 8);
                bmp.SetPropertyItem(MakePropertyItem(0x0004, 5, lon));
                bmp.Save(jpg, ImageFormat.Jpeg);
            }

            ImageMetadata meta = ImageEngine.GetMetadata(jpg);
            Assert(!string.IsNullOrEmpty(meta.GpsCoordinates),
                "GPS coordinates are parsed from EXIF",
                meta.GpsCoordinates ?? "null");
            Assert(meta.GpsCoordinates != null &&
                   meta.GpsCoordinates.StartsWith("40.44") &&
                   meta.GpsCoordinates.Contains("-3.7"),
                "GPS coordinates are correct (40.44..., -3.7...)",
                meta.GpsCoordinates ?? "null");
        }

        static void Test_TargetSizeUnreachableThrows(string dir)
        {
            string jpg = Path.Combine(dir, "huge_noise.jpg");
            using (Bitmap bmp = MakeNoisyBitmap(800, 600, 123))
            {
                bmp.Save(jpg, ImageFormat.Jpeg);
            }

            bool threw = false;
            long origSize, newSize;
            try
            {
                ImageEngine.CompressToTargetSize(jpg, 1024, true,
                    out origSize, out newSize);
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }
            Assert(threw, "Impossible target size fails honestly instead of lying");
        }

        static void Test_ResizeNameReflectsRealSize(string dir)
        {
            string png = Path.Combine(dir, "named.png");
            using (Bitmap bmp = new Bitmap(800, 600))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Coral); }
                bmp.Save(png, ImageFormat.Png);
            }

            int outW, outH;
            string res = ImageEngine.Resize(png, 400, 400,
                ResizeFitMode.Fit, false, false, out outW, out outH);
            Assert(Path.GetFileName(res).Contains("_400x300"),
                "Resized file name carries the real output size",
                Path.GetFileName(res));
        }

        static void Test_PreventUpscaleFit(string dir)
        {
            int finalW, finalH;
            ImageEngine.ComputeResizeDimensions(200, 100, 800, 800,
                ResizeFitMode.Fit, false, true, out finalW, out finalH);
            Assert(finalW == 200 && finalH == 100,
                "Prevent-upscale keeps original size in Fit mode");

            ImageEngine.ComputeResizeDimensions(200, 100, 800, 800,
                ResizeFitMode.Fit, false, false, out finalW, out finalH);
            Assert(finalW == 800 && finalH == 400,
                "Fit without prevent-upscale scales up proportionally");
        }

        static void Test_PreserveAlphaOffFlattens(string dir)
        {
            string png = Path.Combine(dir, "transparent.png");
            using (Bitmap bmp = new Bitmap(100, 100, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.Red, 25, 25, 50, 50);
                }
                bmp.Save(png, ImageFormat.Png);
            }

            string flattened = ImageEngine.Convert(png, ImageFormatType.Png,
                90, false, null);
            using (Bitmap check = new Bitmap(flattened))
            {
                Color corner = check.GetPixel(2, 2);
                Assert(corner.A == 255 && corner.R > 240 && corner.G > 240,
                    "Preserve-alpha off flattens transparency onto white");
            }
        }

        static void Test_EstimateAndThumbnail(string dir)
        {
            string jpg = Path.Combine(dir, "estimate.jpg");
            using (Bitmap bmp = MakeNoisyBitmap(300, 200, 5))
            {
                bmp.Save(jpg, ImageFormat.Jpeg);
            }

            long estimate = ImageEngine.EstimateEncodedSize(
                jpg, ImageFormatType.WebP, 80, true);
            Assert(estimate > 0, "Size estimate encodes for real",
                estimate + " bytes");

            byte[] thumb = ImageEngine.GetThumbnailPngBytes(jpg, 64);
            Assert(thumb.Length > 8 && thumb[0] == 0x89 && thumb[1] == 0x50,
                "Thumbnail is a real PNG");
            using (MemoryStream ms = new MemoryStream(thumb))
            using (Image img = Image.FromStream(ms))
            {
                Assert(img.Width <= 64 && img.Height <= 64,
                    "Thumbnail respects the max dimension");
            }
        }

        static void Test_OutputDirCreated(string dir)
        {
            string jpg = Path.Combine(dir, "elsewhere.jpg");
            using (Bitmap bmp = new Bitmap(80, 80))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Navy); }
                bmp.Save(jpg, ImageFormat.Jpeg);
            }

            string outDir = Path.Combine(dir, "new folder", "nested");
            string png = ImageEngine.Convert(jpg, ImageFormatType.Png,
                90, true, outDir);
            Assert(File.Exists(png), "Missing output directory is created");
        }


        static void Test_GifRoundTrip(string dir)
        {
            string png = Path.Combine(dir, "gif_source.png");
            using (Bitmap bmp = new Bitmap(120, 80, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.Teal, 10, 10, 100, 60);
                }
                bmp.Save(png, ImageFormat.Png);
            }

            string gif = ImageEngine.Convert(png, ImageFormatType.Gif);
            Assert(File.Exists(gif) && gif.EndsWith(".gif"), "PNG -> GIF exists");
            Assert(ImageEngine.DetectFormat(gif) == ImageFormatType.Gif,
                "PNG -> GIF is really GIF");

            ImageInfo info = ImageEngine.Inspect(gif);
            Assert(info.Width == 120 && info.Height == 80 && !info.IsAnimated,
                "GIF inspected as still 120x80");

            string backPng = ImageEngine.Convert(gif, ImageFormatType.Png);
            Assert(ImageEngine.DetectFormat(backPng) == ImageFormatType.Png,
                "GIF -> PNG is really PNG");

            string clean = ImageEngine.StripMetadata(gif);
            Assert(clean.EndsWith("_clean.gif") &&
                   ImageEngine.DetectFormat(clean) == ImageFormatType.Gif,
                "GIF privacy clean stays GIF");

            int rw, rh;
            string resized = ImageEngine.Resize(gif, 60, 40,
                ResizeFitMode.Fit, false, false, out rw, out rh);
            Assert(resized.EndsWith(".gif") && rw == 60 && rh == 40,
                "GIF resize stays GIF at 60x40");

            bool threw = false;
            long o, n;
            try
            {
                ImageEngine.CompressToTargetSize(gif, 10 * 1024, true, out o, out n);
            }
            catch (InvalidOperationException) { threw = true; }
            Assert(threw, "GIF target-size compression refuses honestly");
        }

        static void Test_AnimatedGifHonestNote(string dir)
        {
            // Two-frame 20x20 GIF89a.
            byte[] gifBytes = Convert.FromBase64String(
                "R0lGODlhFAAUAIEAAP8AAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQACgAAACwAAAAAFAAUAAAIIgABCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLFixgzatxoMSAAIfkEAQoAAQAsAAAAABQAFACBAAD/AAAAAAAAAAAACCIAAQgcSLCgwYMIEypcyLChw4cQI0qcSLGixYsYM2rcaDEgADs=");
            string gif = Path.Combine(dir, "animated.gif");
            File.WriteAllBytes(gif, gifBytes);

            ImageInfo info = ImageEngine.Inspect(gif);
            Assert(info.IsAnimated && info.FrameCount == 2,
                "Animated GIF reports 2 frames",
                "frames=" + info.FrameCount);
            Assert(info.Note != null && info.Note.Contains("first frame"),
                "Animated GIF warns copies keep the first frame");

            string png = ImageEngine.Convert(gif, ImageFormatType.Png);
            using (Image check = Image.FromFile(png))
            {
                Assert(check.Width == 20 && check.Height == 20,
                    "Animated GIF converts its first frame");
            }
        }

        static uint Crc32(byte[] data, int offset, int length)
        {
            uint crc = 0xFFFFFFFF;
            for (int i = offset; i < offset + length; i++)
            {
                crc ^= data[i];
                for (int bit = 0; bit < 8; bit++)
                    crc = (crc >> 1) ^ (0xEDB88320 & (uint)-(int)(crc & 1));
            }
            return crc ^ 0xFFFFFFFF;
        }

        static byte[] InsertPngChunk(byte[] png, string type, byte[] chunkData)
        {
            // Insert right after IHDR (8 signature + 25 IHDR chunk).
            using (MemoryStream ms = new MemoryStream())
            {
                ms.Write(png, 0, 33);
                byte[] length = BitConverter.GetBytes(chunkData.Length);
                if (BitConverter.IsLittleEndian) Array.Reverse(length);
                ms.Write(length, 0, 4);
                byte[] typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
                ms.Write(typeBytes, 0, 4);
                ms.Write(chunkData, 0, chunkData.Length);
                byte[] crcInput = new byte[4 + chunkData.Length];
                Array.Copy(typeBytes, crcInput, 4);
                Array.Copy(chunkData, 0, crcInput, 4, chunkData.Length);
                byte[] crc = BitConverter.GetBytes(Crc32(crcInput, 0, crcInput.Length));
                if (BitConverter.IsLittleEndian) Array.Reverse(crc);
                ms.Write(crc, 0, 4);
                ms.Write(png, 33, png.Length - 33);
                return ms.ToArray();
            }
        }

        static void Test_ApngFrameCount(string dir)
        {
            string png = Path.Combine(dir, "apng_source.png");
            using (Bitmap bmp = new Bitmap(40, 30))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Red); }
                bmp.Save(png, ImageFormat.Png);
            }
            byte[] actl = new byte[8];
            actl[3] = 12; // 12 frames, big-endian
            string apng = Path.Combine(dir, "animated.png");
            File.WriteAllBytes(apng, InsertPngChunk(File.ReadAllBytes(png), "acTL", actl));

            ImageInfo info = ImageEngine.Inspect(apng);
            Assert(info.IsAnimated && info.FrameCount == 12,
                "APNG reports 12 frames", "frames=" + info.FrameCount);
        }

        static void Test_MultiPageTiffPreserved(string dir)
        {
            string tiff = Path.Combine(dir, "document.tiff");
            ImageCodecInfo encoder = null;
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders())
                if (c.FormatID == ImageFormat.Tiff.Guid) encoder = c;

            using (Bitmap page1 = new Bitmap(200, 100))
            using (Bitmap page2 = new Bitmap(200, 100))
            using (Bitmap page3 = new Bitmap(100, 100))
            {
                using (Graphics g = Graphics.FromImage(page1)) { g.Clear(Color.White); }
                using (Graphics g = Graphics.FromImage(page2)) { g.Clear(Color.LightGray); }
                using (Graphics g = Graphics.FromImage(page3)) { g.Clear(Color.Gray); }
                using (EncoderParameters ep = new EncoderParameters(1))
                {
                    ep.Param[0] = new EncoderParameter(Encoder.SaveFlag,
                        (long)EncoderValue.MultiFrame);
                    page1.Save(tiff, encoder, ep);
                    ep.Param[0] = new EncoderParameter(Encoder.SaveFlag,
                        (long)EncoderValue.FrameDimensionPage);
                    page1.SaveAdd(page2, ep);
                    page1.SaveAdd(page3, ep);
                    ep.Param[0] = new EncoderParameter(Encoder.SaveFlag,
                        (long)EncoderValue.Flush);
                    page1.SaveAdd(ep);
                }
            }

            ImageInfo info = ImageEngine.Inspect(tiff);
            Assert(info.PageCount == 3, "Multi-page TIFF reports 3 pages",
                "pages=" + info.PageCount);
            Assert(info.Note != null && info.Note.Contains("every page"),
                "Multi-page TIFF note promises pages are kept");

            string clean = ImageEngine.StripMetadata(tiff);
            Assert(ImageEngine.Inspect(clean).PageCount == 3,
                "TIFF privacy clean keeps all 3 pages");

            string converted = ImageEngine.Convert(tiff, ImageFormatType.Tiff);
            Assert(converted.Contains("_converted") &&
                   ImageEngine.Inspect(converted).PageCount == 3,
                "TIFF -> TIFF keeps all 3 pages");

            int rw, rh;
            string resized = ImageEngine.Resize(tiff, 100, 100,
                ResizeFitMode.Fit, false, false, out rw, out rh);
            ImageInfo resizedInfo = ImageEngine.Inspect(resized);
            Assert(resizedInfo.PageCount == 3 && rw == 100 && rh == 50,
                "TIFF resize keeps all 3 pages, first page 100x50",
                rw + "x" + rh + ", pages=" + resizedInfo.PageCount);

            string png = ImageEngine.Convert(tiff, ImageFormatType.Png);
            using (Image check = Image.FromFile(png))
            {
                Assert(check.Width == 200 && check.Height == 100,
                    "TIFF -> PNG keeps the first page");
            }
        }

        static void Test_IcoMultiSizeLargestUsed(string dir)
        {
            string png = Path.Combine(dir, "big_icon.png");
            using (Bitmap bmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillEllipse(Brushes.RoyalBlue, 10, 10, 236, 236);
                }
                bmp.Save(png, ImageFormat.Png);
            }
            string ico = ImageEngine.Convert(png, ImageFormatType.Ico);
            System.Collections.Generic.List<int> sizes = ImageEngine.ReadIcoSizes(ico);
            Assert(sizes.Contains(256) && sizes.Contains(128) &&
                   sizes.Contains(64) && sizes.Contains(48) &&
                   sizes.Contains(32) && sizes.Contains(24) &&
                   sizes.Contains(16),
                "ICO carries the standard Windows sizes",
                string.Join(",", sizes.ConvertAll(
                    delegate(int s) { return s.ToString(); }).ToArray()));

            ImageInfo info = ImageEngine.Inspect(ico);
            Assert(info.Width == 256 && info.Height == 256,
                "ICO inspect uses the largest entry, not a small one",
                info.Width + "x" + info.Height);
            Assert(info.Note != null && info.Note.Contains("sizes"),
                "ICO note lists its sizes");

            string backPng = ImageEngine.Convert(ico, ImageFormatType.Png);
            using (Image check = Image.FromFile(backPng))
            {
                Assert(check.Width == 256 && check.Height == 256,
                    "ICO -> PNG decodes at 256x256");
            }
        }

        static void Test_IcoDibEntryWithMask(string dir)
        {
            // Hand-built 2x2 ICO with a BMP/DIB entry: red pixels with
            // zero alpha, mask says the top-left pixel is transparent.
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                int dibSize = 40 + 2 * 2 * 4 + 4 * 2; // header+pixels+mask
                bw.Write((ushort)0); bw.Write((ushort)1); bw.Write((ushort)1);
                bw.Write((byte)2); bw.Write((byte)2);
                bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((ushort)1); bw.Write((ushort)32);
                bw.Write(dibSize);
                bw.Write(6 + 16);
                // BITMAPINFOHEADER, height doubled (colour + mask)
                bw.Write(40); bw.Write(2); bw.Write(4);
                bw.Write((ushort)1); bw.Write((ushort)32);
                bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
                bw.Write(0); bw.Write(0);
                // Pixels bottom-up, BGRA, alpha 0 (mask decides)
                for (int i = 0; i < 4; i++)
                {
                    bw.Write((byte)0); bw.Write((byte)0);
                    bw.Write((byte)255); bw.Write((byte)0);
                }
                // Mask bottom-up: bottom row opaque, top row left transparent
                bw.Write(new byte[] { 0x00, 0, 0, 0 });
                bw.Write(new byte[] { 0x80, 0, 0, 0 });

                string ico = Path.Combine(dir, "dib_icon.ico");
                File.WriteAllBytes(ico, ms.ToArray());

                using (Bitmap bmp = ImageEngine.LoadBitmap(ico))
                {
                    Assert(bmp.Width == 2 && bmp.Height == 2,
                        "DIB ICO decodes at 2x2");
                    Assert(bmp.GetPixel(1, 1).R > 200 &&
                           bmp.GetPixel(1, 1).A == 255,
                        "DIB ICO mask keeps opaque pixels opaque");
                    Assert(bmp.GetPixel(0, 0).A == 0,
                        "DIB ICO mask makes masked pixel transparent");
                }
            }
        }

        static byte[] MakeFtypFile(string brand, int width, int height)
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                // ftyp box
                bw.Write(new byte[] { 0, 0, 0, 24 });
                bw.Write(System.Text.Encoding.ASCII.GetBytes("ftyp"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes(brand));
                bw.Write(new byte[] { 0, 0, 0, 0 });
                bw.Write(System.Text.Encoding.ASCII.GetBytes(brand));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("mif1"));
                // meta box wrapping an ispe box
                bw.Write(new byte[] { 0, 0, 0, 32 });
                bw.Write(System.Text.Encoding.ASCII.GetBytes("meta"));
                bw.Write(new byte[] { 0, 0, 0, 20 });
                bw.Write(System.Text.Encoding.ASCII.GetBytes("ispe"));
                bw.Write(new byte[] { 0, 0, 0, 0 }); // version/flags
                byte[] w = BitConverter.GetBytes(width);
                byte[] h = BitConverter.GetBytes(height);
                if (BitConverter.IsLittleEndian) { Array.Reverse(w); Array.Reverse(h); }
                bw.Write(w); bw.Write(h);
                return ms.ToArray();
            }
        }

        static void Test_HeicAvifDetectionAndCodecMessage(string dir)
        {
            string heic = Path.Combine(dir, "iphone_photo.heic");
            File.WriteAllBytes(heic, MakeFtypFile("heic", 4032, 3024));
            Assert(ImageEngine.DetectFormat(heic) == ImageFormatType.Heic,
                "HEIC detected by brand, not extension");

            ImageInfo info = ImageEngine.Inspect(heic);
            Assert(info.Width == 4032 && info.Height == 3024,
                "HEIC dimensions read without a codec",
                info.Width + "x" + info.Height);
            Assert(info.Note != null && info.Note.Contains("HEIF Image Extensions"),
                "HEIC without codec explains what to install");

            bool threw = false;
            string message = "";
            try { ImageEngine.Convert(heic, ImageFormatType.Jpeg); }
            catch (InvalidOperationException ex) { threw = true; message = ex.Message; }
            Assert(threw && message.Contains("HEIF Image Extensions"),
                "HEIC convert without codec fails with a human explanation");

            string avif = Path.Combine(dir, "web_image.avif");
            File.WriteAllBytes(avif, MakeFtypFile("avif", 1920, 1080));
            Assert(ImageEngine.DetectFormat(avif) == ImageFormatType.Avif,
                "AVIF detected by brand");
            ImageInfo avifInfo = ImageEngine.Inspect(avif);
            Assert(avifInfo.Width == 1920 && avifInfo.Height == 1080,
                "AVIF dimensions read without a codec");
            Assert(avifInfo.Note != null && avifInfo.Note.Contains("AV1 Video Extension"),
                "AVIF without codec explains what to install");

            bool saveThrew = false;
            string png = Path.Combine(dir, "heic_target.png");
            using (Bitmap bmp = new Bitmap(50, 50))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Red); }
                bmp.Save(png, ImageFormat.Png);
            }
            try { ImageEngine.Convert(png, ImageFormatType.Heic); }
            catch (NotSupportedException) { saveThrew = true; }
            Assert(saveThrew, "Saving HEIC is refused, never faked");

            Assert(ImageEngine.IsSupportedExtension("photo.jfif") &&
                   ImageEngine.IsSupportedExtension("photo.heic") &&
                   ImageEngine.IsSupportedExtension("photo.avif") &&
                   ImageEngine.IsSupportedExtension("photo.gif") &&
                   !ImageEngine.IsSupportedExtension("photo.svg"),
                "Supported extensions include jfif/heic/avif/gif, not svg");
        }

        static void Test_SvgExplainedNotCrashed(string dir)
        {
            string svg = Path.Combine(dir, "logo.svg");
            File.WriteAllText(svg,
                "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\"></svg>");
            Assert(ImageEngine.LooksLikeSvg(svg), "SVG recognised by content");
            bool threw = false;
            string message = "";
            try { ImageEngine.Inspect(svg); }
            catch (InvalidOperationException ex) { threw = true; message = ex.Message; }
            Assert(threw && message.Contains("vector drawing"),
                "SVG gets a plain explanation, not a crash");
        }

        static void Test_SameFormatConvertSuffix(string dir)
        {
            string png = Path.Combine(dir, "already.png");
            using (Bitmap bmp = new Bitmap(60, 40))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Navy); }
                bmp.Save(png, ImageFormat.Png);
            }
            string output = ImageEngine.Convert(png, ImageFormatType.Png);
            Assert(Path.GetFileName(output) == "already_converted.png",
                "Same-format convert says so in the name",
                Path.GetFileName(output));
        }

        static void Test_LongFileNameTrimmed(string dir)
        {
            string longName = new string('a', 180) + "_photo";
            string jpg = Path.Combine(dir, longName + ".jpg");
            using (Bitmap bmp = new Bitmap(50, 50))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Green); }
                bmp.Save(jpg, ImageFormat.Jpeg);
            }
            string output = ImageEngine.Convert(jpg, ImageFormatType.Png);
            Assert(File.Exists(output) &&
                   Path.GetFileName(output).Length <= 200,
                "Very long names still produce a valid copy",
                Path.GetFileName(output).Length + " chars");
            Assert(ImageEngine.TrimBaseName(new string('x', 300), ".png").Length <= 196,
                "TrimBaseName respects the budget");
        }

        static void Test_ColorProfileDetected(string dir)
        {
            string png = Path.Combine(dir, "profile_source.png");
            using (Bitmap bmp = new Bitmap(40, 40))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Red); }
                bmp.Save(png, ImageFormat.Png);
            }
            Assert(!ImageEngine.HasEmbeddedColorProfile(png, ImageFormatType.Png),
                "Plain PNG has no colour profile");

            byte[] iccp = System.Text.Encoding.ASCII.GetBytes("fake-profile\0\0xxxx");
            string withProfile = Path.Combine(dir, "with_profile.png");
            File.WriteAllBytes(withProfile,
                InsertPngChunk(File.ReadAllBytes(png), "iCCP", iccp));
            Assert(ImageEngine.HasEmbeddedColorProfile(withProfile, ImageFormatType.Png),
                "PNG iCCP chunk detected as embedded colour profile");
            ImageMetadata meta = ImageEngine.GetMetadata(withProfile);
            Assert(meta.HasColorProfile, "Metadata reports the colour profile");
        }

        private class FakeIoException : IOException
        {
            public FakeIoException(int hresult) { HResult = hresult; }
        }

        static void Test_FriendlyErrorMessages(string dir)
        {
            Assert(ImageEngine.FriendlyErrorMessage(
                new PathTooLongException()).Contains("too long"),
                "Path-too-long explained plainly");
            Assert(ImageEngine.FriendlyErrorMessage(
                new UnauthorizedAccessException()).Contains("read-only"),
                "Permission error explained plainly");
            IOException locked = new FakeIoException(unchecked((int)0x80070020));
            Assert(ImageEngine.FriendlyErrorMessage(locked)
                .Contains("open in another app"),
                "Locked file explained plainly");
            IOException full = new FakeIoException(unchecked((int)0x80070070));
            Assert(ImageEngine.FriendlyErrorMessage(full)
                .Contains("free space"),
                "Disk-full explained plainly");
            Assert(ImageEngine.FriendlyErrorMessage(
                new FileNotFoundException("cwebp.exe not found next to Veqlo Quick."))
                .Contains("cwebp"),
                "Missing WebP helper message is not masked");
        }

        static void Test_FullSizePngBytes(string dir)
        {
            string jpg = Path.Combine(dir, "clipboard.jpg");
            using (Bitmap bmp = new Bitmap(3000, 2000))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.SteelBlue); }
                bmp.Save(jpg, ImageFormat.Jpeg);
            }
            byte[] png = ImageEngine.GetPngBytes(jpg);
            using (MemoryStream ms = new MemoryStream(png))
            using (Image check = Image.FromStream(ms))
            {
                Assert(check.Width == 3000 && check.Height == 2000,
                    "Clipboard PNG keeps full size, never shrunk",
                    check.Width + "x" + check.Height);
            }
        }

        static void Test_OutputDirIsFileRefused(string dir)
        {
            string jpg = Path.Combine(dir, "dest_test.jpg");
            using (Bitmap bmp = new Bitmap(50, 50))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Red); }
                bmp.Save(jpg, ImageFormat.Jpeg);
            }
            string notAFolder = Path.Combine(dir, "not_a_folder.txt");
            File.WriteAllText(notAFolder, "x");
            bool threw = false;
            string message = "";
            try
            {
                ImageEngine.Convert(jpg, ImageFormatType.Png, 90, true, notAFolder);
            }
            catch (InvalidOperationException ex) { threw = true; message = ex.Message; }
            Assert(threw && message.Contains("not a folder"),
                "Destination that is a file is refused plainly");
        }
    }
}
