using NetVips;

namespace PZ.Tools.Modules.ImageResize;

public enum ImageResizerFormat
{
    Jpeg,
    Png,
    Webp,
    Avif
}

internal sealed class ImageResizer
{
    static public bool IsImageFile(string file)
    {
        var ext = Path.GetExtension(file).ToLower();
        return ext == ".jpg" || ext == ".jpeg" || ext == ".png";
    }
    public static string GetExtention(ImageResizerFormat format)
    {
        return format switch
        {
            ImageResizerFormat.Jpeg => ".jpg",
            ImageResizerFormat.Png => ".png",
            ImageResizerFormat.Webp => ".webp",
            ImageResizerFormat.Avif => ".avif",
            _ => throw new System.NotImplementedException(),
        };
    }

    public ImageResizerFormat Format { get; init; }
    public int Quality { get; init; }
    public int MaxSize { get; init; }
    public bool Lossless { get; init; }
    public string Extension { get; init; }

    public ImageResizer(ImageResizerFormat format, int quality, int maxSize, bool lossless)
    {
        Format = format;
        Quality = quality;
        MaxSize = maxSize;
        Lossless = lossless;
        Extension = GetExtention(format);
    }
    private double ComputeResizeScale(int w, int h)
    {
        int large = w > h ? w : h;
        if (large <= MaxSize || MaxSize <= 0) return 1;

        return MaxSize / (double)large;
    }

    public void Resize(string source, string dest)
    {
        using var img = NetVips.Image.NewFromFile(source, access: Enums.Access.Sequential);
        var scale = ComputeResizeScale(img.Width, img.Height);
        if (scale < 1)
        {
            using var resized = img.Resize(scale);
            SaveTo(resized, dest);
        }
        else
        {
            SaveTo(img, dest);
        }
    }
    private void SaveTo(NetVips.Image img, string dest)
    {
        var ext = Path.GetExtension(dest);
        if (ext != Extension)
        {
            dest = Path.ChangeExtension(dest, Extension);
        }

        var dir = Path.GetDirectoryName(dest);
        if (File.Exists(dest))
        {
            var count = 1;
            while (File.Exists(dest))
            {
                dest = Path.Combine(dir!, Path.GetFileNameWithoutExtension(dest) + "_" + count + Extension);
                count++;
            }
        }

        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir!);
        }

        switch (Format)
        {
            case ImageResizerFormat.Jpeg:
                img.Jpegsave(dest, q: Quality);
                break;
            case ImageResizerFormat.Png:
                img.Pngsave(dest, compression: 9, q: Quality);
                break;
            case ImageResizerFormat.Webp:
                img.Webpsave(dest, q: Quality, lossless: Lossless);
                break;
            case ImageResizerFormat.Avif:
                img.Heifsave(dest, q: Quality, lossless: Lossless, compression: Enums.ForeignHeifCompression.Av1);
                break;
            default:
                throw new System.NotImplementedException();
        }
    }
}
