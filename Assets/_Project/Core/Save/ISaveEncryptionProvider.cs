using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ShipSim.Core
{
    public interface ISaveEncryptionProvider
    {
        byte[] Protect(byte[] plaintext);
        byte[] Unprotect(byte[] protectedBytes);
    }

    /// <summary>
    /// Authenticated encryption (AES-256-CBC + HMAC-SHA256) with random per-write IV
    /// for tamper-evident local mobile save persistence.
    /// </summary>
    public sealed class AesSaveEncryptionProvider : ISaveEncryptionProvider
    {
        private const byte FormatVersion = 1;
        private const int IvSize = 16;
        private const int HmacSize = 32;

        private readonly byte[] _encryptionKey;
        private readonly byte[] _macKey;

        public AesSaveEncryptionProvider(string deviceEntropy, string appSalt = "RiverOceanShipSim_v1_Salt")
        {
            byte[] saltBytes = Encoding.UTF8.GetBytes(appSalt);
            string secretMaterial = string.IsNullOrEmpty(deviceEntropy) ? "DefaultLocalProfile" : deviceEntropy;

            using (var kdf = new Rfc2898DeriveBytes(secretMaterial, saltBytes, 10000, HashAlgorithmName.SHA256))
            {
                _encryptionKey = kdf.GetBytes(32);
                _macKey = kdf.GetBytes(32);
            }
        }

        public byte[] Protect(byte[] plaintext)
        {
            if (plaintext == null) throw new ArgumentNullException(nameof(plaintext));

            byte[] iv = new byte[IvSize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(iv);
            }

            byte[] ciphertext;
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = _encryptionKey;
                aes.IV = iv;

                using (var encryptor = aes.CreateEncryptor())
                using (var ms = new MemoryStream())
                using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                {
                    cs.Write(plaintext, 0, plaintext.Length);
                    cs.FlushFinalBlock();
                    ciphertext = ms.ToArray();
                }
            }

            // Frame layout: [version:1][iv:16][ciphertext:N][hmac:32]
            int payloadLength = 1 + IvSize + ciphertext.Length;
            byte[] output = new byte[payloadLength + HmacSize];
            output[0] = FormatVersion;
            Buffer.BlockCopy(iv, 0, output, 1, IvSize);
            Buffer.BlockCopy(ciphertext, 0, output, 1 + IvSize, ciphertext.Length);

            using (var hmac = new HMACSHA256(_macKey))
            {
                byte[] tag = hmac.ComputeHash(output, 0, payloadLength);
                Buffer.BlockCopy(tag, 0, output, payloadLength, HmacSize);
            }

            return output;
        }

        public byte[] Unprotect(byte[] protectedBytes)
        {
            if (protectedBytes == null || protectedBytes.Length <= 1 + IvSize + HmacSize)
            {
                throw new CryptographicException("Save payload is truncated or invalid.");
            }

            if (protectedBytes[0] != FormatVersion)
            {
                throw new CryptographicException($"Unsupported save encryption format version: {protectedBytes[0]}.");
            }

            int payloadLength = protectedBytes.Length - HmacSize;
            byte[] expectedTag;
            using (var hmac = new HMACSHA256(_macKey))
            {
                expectedTag = hmac.ComputeHash(protectedBytes, 0, payloadLength);
            }

            if (!FixedTimeEquals(expectedTag, 0, protectedBytes, payloadLength, HmacSize))
            {
                throw new CryptographicException("Save payload integrity check failed (HMAC mismatch).");
            }

            byte[] iv = new byte[IvSize];
            Buffer.BlockCopy(protectedBytes, 1, iv, 0, IvSize);

            int cipherOffset = 1 + IvSize;
            int cipherLength = payloadLength - cipherOffset;

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = _encryptionKey;
                aes.IV = iv;

                using (var decryptor = aes.CreateDecryptor())
                using (var ms = new MemoryStream())
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Write))
                {
                    cs.Write(protectedBytes, cipherOffset, cipherLength);
                    cs.FlushFinalBlock();
                    return ms.ToArray();
                }
            }
        }

        private static bool FixedTimeEquals(byte[] a, int aOffset, byte[] b, int bOffset, int length)
        {
            int diff = 0;
            for (int i = 0; i < length; i++)
            {
                diff |= a[aOffset + i] ^ b[bOffset + i];
            }
            return diff == 0;
        }
    }
}
