using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace PZ.Tools.Modules.HashCompute;

public record HashResult(string Name, byte[] Bytes)
{
    public string Hex => Convert.ToHexString(Bytes);
}

internal class HashUtils
{
    private static IReadOnlyList<HashResult> GenerateHashes(Stream source, Dictionary<string, HashAlgorithm> algorithms, IProgress<(long, long)>? progress, CancellationToken? ct)
    {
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

            foreach (var al in algorithms)
            {
                al.Value.TransformBlock(buffer, 0, size, outputBuffer, 0);
            }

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
            return [];
        }

        readed = source.Read(buffer, 0, size);
        foreach(var al in algorithms)
        {
            al.Value.TransformFinalBlock(buffer, 0, readed);
        }
        progress?.Report((source.Length, source.Length));

        return [.. algorithms.Select(al => new HashResult(al.Key, al.Value.Hash!))];
    }
    private static Dictionary<string, HashAlgorithm> GetAlgorithms(string hashAlgorithms)
    {
        var hashs = new Dictionary<string, HashAlgorithm>();
        if (hashAlgorithms == "MD5" || hashAlgorithms == "ALL") hashs.Add("MD5", MD5.Create());
        if (hashAlgorithms == "SHA1" || hashAlgorithms == "ALL") hashs.Add("SHA1", SHA1.Create());
        if (hashAlgorithms == "SHA256" || hashAlgorithms == "ALL") hashs.Add("SHA256", SHA256.Create());
        if (hashAlgorithms == "SHA512" || hashAlgorithms == "ALL") hashs.Add("SHA512", SHA512.Create());

        return hashs;
    }

    public static IReadOnlyList<HashResult> ComputeTextHash(string text, string hashAlgorithms)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        using var source = new MemoryStream(bytes);
        return GenerateHashes(source, GetAlgorithms(hashAlgorithms), null, null)!;
    }
    public static IReadOnlyList<HashResult> ComputeFileHash(string path, string hashAlgorithms, IProgress<(long, long)>? progress, CancellationToken? ct)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException();
        }

        using var source = File.OpenRead(path);

        return GenerateHashes(source, GetAlgorithms(hashAlgorithms), progress, ct);
    }
}
