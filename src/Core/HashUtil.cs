using System;
using System.IO;
using System.Security.Cryptography;

namespace SilverSwitch.Core
{
    public static class HashUtil
    {
        public static string Sha256File(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                1024 * 1024, FileOptions.SequentialScan))
            {
                return ToHex(sha.ComputeHash(fs));
            }
        }

        public static string ToHex(byte[] hash)
        {
            char[] chars = new char[hash.Length * 2];
            const string digits = "0123456789abcdef";
            for (int i = 0; i < hash.Length; i++)
            {
                chars[i * 2] = digits[hash[i] >> 4];
                chars[i * 2 + 1] = digits[hash[i] & 0xF];
            }
            return new string(chars);
        }
    }
}
