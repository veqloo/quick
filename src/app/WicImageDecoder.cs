using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VeqloQuick
{
    // HEIC/AVIF decoding through Windows Imaging Component, reached
    // via WPF's BitmapDecoder. Windows ships the plumbing; the actual
    // codecs are Microsoft's free Store extensions (HEIF Image
    // Extensions, AV1 Video Extension). When they are missing,
    // BitmapDecoder throws and the engine turns that into a plain
    // explanation. Nothing here uploads or phones home: decoding is
    // done by Windows, on this computer, like Explorer's thumbnails.
    public static class WicImageDecoder
    {
        public static void Install()
        {
            ImageEngine.ExternalDecoder = Decode;
        }

        private static Bitmap Decode(string filePath)
        {
            BitmapDecoder decoder;
            using (FileStream fs = new FileStream(filePath, FileMode.Open,
                FileAccess.Read, FileShare.ReadWrite))
            {
                decoder = BitmapDecoder.Create(fs,
                    BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad);
                if (decoder.Frames.Count == 0)
                    throw new InvalidOperationException("No image frame found.");

                BitmapFrame frame = decoder.Frames[0];
                FormatConvertedBitmap converted = new FormatConvertedBitmap();
                converted.BeginInit();
                converted.Source = frame;
                converted.DestinationFormat = PixelFormats.Bgra32;
                converted.EndInit();

                int width = converted.PixelWidth;
                int height = converted.PixelHeight;
                if (width <= 0 || height <= 0)
                    throw new InvalidOperationException("Empty image frame.");

                int stride = width * 4;
                byte[] pixels = new byte[stride * height];
                converted.CopyPixels(pixels, stride, 0);

                Bitmap bitmap = new Bitmap(width, height,
                    System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                BitmapData data = null;
                try
                {
                    data = bitmap.LockBits(
                        new Rectangle(0, 0, width, height),
                        ImageLockMode.WriteOnly,
                        System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    int destStride = Math.Abs(data.Stride);
                    for (int y = 0; y < height; y++)
                    {
                        IntPtr row = new IntPtr(
                            data.Scan0.ToInt64() + (long)y * data.Stride);
                        Marshal.Copy(pixels, y * stride, row,
                            Math.Min(stride, destStride));
                    }
                }
                finally
                {
                    if (data != null) bitmap.UnlockBits(data);
                }

                try
                {
                    if (frame.DpiX > 0 && frame.DpiY > 0)
                        bitmap.SetResolution((float)frame.DpiX, (float)frame.DpiY);
                }
                catch { }

                ApplyOrientation(bitmap, frame);
                return bitmap;
            }
        }

        // Phone HEICs are often stored rotated with an orientation
        // tag, same as JPEG. WIC exposes it through metadata when
        // the codec provides it; when it does not, pixels are used
        // as stored rather than guessed at.
        private static void ApplyOrientation(Bitmap bitmap, BitmapFrame frame)
        {
            try
            {
                BitmapMetadata metadata = frame.Metadata as BitmapMetadata;
                if (metadata == null) return;
                object value = null;
                string[] queries = new string[]
                {
                    "/app1/ifd/{ushort=274}",
                    "/ifd/{ushort=274}",
                    "System.Photo.Orientation"
                };
                foreach (string query in queries)
                {
                    try
                    {
                        if (metadata.ContainsQuery(query))
                        {
                            value = metadata.GetQuery(query);
                            if (value != null) break;
                        }
                    }
                    catch { }
                }
                if (value == null) return;
                int orientation = Convert.ToInt32(value);
                switch (orientation)
                {
                    case 2: bitmap.RotateFlip(RotateFlipType.RotateNoneFlipX); break;
                    case 3: bitmap.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
                    case 4: bitmap.RotateFlip(RotateFlipType.Rotate180FlipX); break;
                    case 5: bitmap.RotateFlip(RotateFlipType.Rotate90FlipX); break;
                    case 6: bitmap.RotateFlip(RotateFlipType.Rotate90FlipNone); break;
                    case 7: bitmap.RotateFlip(RotateFlipType.Rotate270FlipX); break;
                    case 8: bitmap.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
                }
            }
            catch { }
        }
    }
}
