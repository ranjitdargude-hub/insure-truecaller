using insure_truecaller.Models;
using System.Security.Cryptography;
using System.Text;

namespace insure_truecaller.Helpers
{
    public static class AesCryptoHelper
    {
        // Encrypt a JSON string
        public static CipherPayload Encrypt(string plainJson, string secretKey)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(secretKey);

            using Aes aes = Aes.Create();
            aes.Key = keyBytes;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.GenerateIV();

            byte[] encryptedBytes;
            using (MemoryStream ms = new MemoryStream())
            {
                ms.Write(aes.IV, 0, aes.IV.Length);
                using CryptoStream cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write);
                using StreamWriter sw = new StreamWriter(cs);
                sw.Write(plainJson);
                sw.Close();

                encryptedBytes = ms.ToArray();
            }

            return new CipherPayload
            {
                Payload = Uri.EscapeDataString(Convert.ToBase64String(encryptedBytes)),
                IV = Uri.EscapeDataString(Convert.ToBase64String(aes.IV))
            };
        }

        // Decrypt payload using IV and secret key
        public static string Decrypt(string payloadEncoded, string ivEncoded, string secretKey)
        {
            byte[] cipherText = Convert.FromBase64String(Uri.UnescapeDataString(payloadEncoded));
            byte[] iv = Convert.FromBase64String(Uri.UnescapeDataString(ivEncoded));
            byte[] keyBytes = Encoding.UTF8.GetBytes(secretKey);

            using Aes aes = Aes.Create();
            aes.Key = keyBytes;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using MemoryStream ms = new MemoryStream(cipherText, 16, cipherText.Length - 16);
            using CryptoStream cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
            using StreamReader sr = new StreamReader(cs);

            return sr.ReadToEnd();
        }
    }
}
