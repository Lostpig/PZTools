using System.IO;
using System.Drawing;
using ZXing.QrCode;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ZXing.Windows.Compatibility;
using ZXing;
using ZXing.Common;

namespace PZToolBox.Modules;

internal class QRCode
{
    public static Bitmap GenerateQrCode(string text, int errorCorrection)
    {
        var ec = errorCorrection switch
        {
            7 => ZXing.QrCode.Internal.ErrorCorrectionLevel.L,
            15 => ZXing.QrCode.Internal.ErrorCorrectionLevel.M,
            25 => ZXing.QrCode.Internal.ErrorCorrectionLevel.Q,
            30 => ZXing.QrCode.Internal.ErrorCorrectionLevel.H,
            _ => ZXing.QrCode.Internal.ErrorCorrectionLevel.M,
        };

        var qrCodeWriter = new BarcodeWriterPixelData
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions
            {
                Height = 480,
                Width = 480,
                Margin = 1,
                ErrorCorrection = ec
            }
        };
        var pixelData = qrCodeWriter.Write(text);

        var bitmap = new Bitmap(pixelData.Width, pixelData.Height, PixelFormat.Format32bppRgb);
        using var ms = new MemoryStream();

        var bitmapData = bitmap.LockBits(new Rectangle(0, 0, pixelData.Width, pixelData.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        try
        {
            // we assume that the row stride of the bitmap is aligned to 4 byte multiplied by the width of the image
            Marshal.Copy(pixelData.Pixels, 0, bitmapData.Scan0, pixelData.Pixels.Length);
        }
        finally
        {
            bitmap.UnlockBits(bitmapData);
        }
        
        return bitmap;
    }

    public static string ReadQrCode(string file)
    {
        var reader = new BarcodeReader(null, null, (source) => new GlobalHistogramBinarizer(source)) { 
            Options =
            {
                PossibleFormats = [BarcodeFormat.QR_CODE],
                TryHarder = true,
                // PureBarcode = true,
            }
        };
        var barcodeBitmap = (Bitmap)Image.FromFile(file);
        // PreProcessImage(barcodeBitmap, file);

        Result? result = reader.Decode(barcodeBitmap);
        if (result != null)
        {
            barcodeBitmap.Dispose();
            return result.Text;
        }
        else
        {
            throw new ArgumentException("No QR code found in the image.");
        }
    }

    public static void PreProcessImage(Bitmap bitmap, string orgFile)
    {
        var w = bitmap.Width;
        var h = bitmap.Height;
        for (int i = 0; i < w; i++)
        {
            for (int j = 0; j < h; j++)
            {
                var pixel = bitmap.GetPixel(i, j);
                if (pixel.R > 220 && pixel.G > 220 && pixel.B > 220)
                {
                    bitmap.SetPixel(i, j, Color.White);
                }
                else
                {
                    bitmap.SetPixel(i, j, Color.Black);
                }
            }
        }

        // var dir = Path.GetDirectoryName(orgFile);
        // string saveFile = Path.Join(dir, "preprocessed.png");
        // bitmap.Save(saveFile, ImageFormat.Png);
    }

    public static Bitmap ResizeImage(Bitmap bitmap, int newWidth, int newHeight, string orgFile)
    {
        var resized = new Bitmap(newWidth, newHeight);
        using (var graphics = Graphics.FromImage(resized))
        {
            graphics.DrawImage(bitmap, 0, 0, newWidth, newHeight);
        }
        bitmap.Dispose();

        var dir = Path.GetDirectoryName(orgFile);
        string saveFile = Path.Join(dir, $"resize-{newWidth}.png");
        resized.Save(saveFile, ImageFormat.Png);
        return resized;
    }
}
