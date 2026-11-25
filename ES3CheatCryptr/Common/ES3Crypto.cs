using System.Security.Cryptography;

namespace ES3CheatCryptr.Common;

internal static class ES3Crypto
{
    static public void Encrypt(Stream input, Stream output, string password)
    {
        input.Position = 0L;
        using Aes aes = Aes.Create();

        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.GenerateIV();
        aes.Key = Rfc2898DeriveBytes.Pbkdf2(password, aes.IV, 100, HashAlgorithmName.SHA1, 16);
        output.Write(aes.IV, 0, aes.IV.Length);

        using var cryptoStream = new CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write);
        input.CopyTo(cryptoStream);
    }

    static public void Decrypt(Stream input, Stream output, string password)
    {
        input.Position = 0L;
        using Aes aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        byte[] iv = new byte[16];
        input.ReadExactly(iv);
        aes.IV = iv;
        aes.Key = Rfc2898DeriveBytes.Pbkdf2(password, iv, 100, HashAlgorithmName.SHA1, 16);

        using var cryptoStream = new CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read);
        cryptoStream.CopyTo(output);
    }
}
