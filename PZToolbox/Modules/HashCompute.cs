using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

namespace PZToolBox.Modules;

public record HashResult
{
    public byte[] MD5 { get; init; }
    public string MD5text => Convert.ToHexString(MD5);

    public byte[] SHA1 { get; init; }
    public string SHA1text => Convert.ToHexString(SHA1);

    public byte[] SHA256 { get; init; }
    public string SHA256text => Convert.ToHexString(SHA256);

    public byte[] SHA512 { get; init; }
    public string SHA512text => Convert.ToHexString(SHA512);

    public long Size { get; init; }

    public HashResult(byte[] md5, byte[] sha1, byte[] sha256, byte[] sha512, long size)
    {
        MD5 = md5;
        SHA1 = sha1;
        SHA256 = sha256;
        SHA512 = sha512;
        Size = size;
    }
}

public class HashCompute
{
    public static HashResult? ComputeFileHash(string path, IProgress<(long, long)>? progress, CancellationToken? ct)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException();
        }

        using var source = File.OpenRead(path);

        return GenerateHashes(source, progress, ct);
    }

    public static HashResult? GenerateHashes(Stream source, IProgress<(long, long)>? progress, CancellationToken? ct)
    {
        using MD5 md5 = MD5.Create();
        using SHA1 sha1 = SHA1.Create();
        using SHA256 sha256 = SHA256.Create();
        using SHA512 sha512 = SHA512.Create();

        long offset = 0;
        int size = 1024 * 1024;
        int readed = 0;
        byte[] buffer = new byte[size];
        byte[] outputBuffer = new byte[size];

        DateTime lastProgressTime = DateTime.Now;
        TimeSpan frequencyTime = TimeSpan.FromMilliseconds(333);

        while (source.Length - offset >= size)
        {
            if (ct.HasValue && ct.Value.IsCancellationRequested)
            {
                break;
            } 

            readed = source.Read(buffer, 0, size);

            md5.TransformBlock(buffer, 0, size, outputBuffer, 0);
            sha1.TransformBlock(buffer, 0, size, outputBuffer, 0);
            sha256.TransformBlock(buffer, 0, size, outputBuffer, 0);
            sha512.TransformBlock(buffer, 0, size, outputBuffer, 0);

            offset += readed;
            if (progress != null && DateTime.Now - lastProgressTime > frequencyTime)
            {
                progress.Report((offset, source.Length));
                lastProgressTime = DateTime.Now;
            }
        }
        if (ct.HasValue && ct.Value.IsCancellationRequested)
        {
            Debug.WriteLine("Hash computation cancelled.");
            return null;
        }

        readed = source.Read(buffer, 0, size);
        md5.TransformFinalBlock(buffer, 0, readed);
        sha1.TransformFinalBlock(buffer, 0, readed);
        sha256.TransformFinalBlock(buffer, 0, readed);
        sha512.TransformFinalBlock(buffer, 0, readed);
        progress?.Report((source.Length, source.Length));

        return new HashResult(
            md5.Hash,
            sha1.Hash,
            sha256.Hash,
            sha512.Hash,
            source.Length
        );
    }

    public static HashResult ComputeTextHash(string text)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(text);
        using var source = new MemoryStream(bytes);
        return GenerateHashes(source, null, null)!;
    }
}
