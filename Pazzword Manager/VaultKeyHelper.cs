using System;
using System.Security.Cryptography;
using System.Text;

namespace Pazzword_Manager
{
    internal static class VaultKeyHelper
    {
        private const string WrappedPrefix = "vkw1:";
        private const byte FormatVersion = 1;
        private const int SaltSize = 16;
        private const int NonceSize = 12;
        private const int TagSize = 16;
        private const int KeySize = 32;
        private const int Pbkdf2Iterations = 600_000;
        internal const int VaultKeyLength = 32;

        // Unambiguous ASCII alphanumeric alphabet (58 chars => ~187 bits of entropy at 32 chars)
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";

        private static readonly byte[] DpapiEntropy = Encoding.UTF8.GetBytes("Pazzword_Manager.VaultKey.v1");

        internal static string GenerateVaultKey()
        {
            char[] chars = new char[VaultKeyLength];
            for (int i = 0; i < VaultKeyLength; i++)
            {
                chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            }
            return new string(chars);
        }

        internal static bool LooksLikeVaultKey(string candidate)
        {
            if (string.IsNullOrEmpty(candidate) || candidate.Length != VaultKeyLength)
                return false;

            foreach (char c in candidate)
            {
                if (Alphabet.IndexOf(c) < 0)
                    return false;
            }
            return true;
        }

        internal static string WrapVaultKey(string vaultKey, string userPassword)
        {
            if (string.IsNullOrEmpty(vaultKey))
                throw new ArgumentException("Vault key cannot be empty.", nameof(vaultKey));
            if (string.IsNullOrEmpty(userPassword))
                throw new ArgumentException("User password cannot be empty.", nameof(userPassword));

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
            byte[] plainBytes = Encoding.UTF8.GetBytes(vaultKey);
            byte[] ciphertext = new byte[plainBytes.Length];
            byte[] tag = new byte[TagSize];
            byte[] kek = Rfc2898DeriveBytes.Pbkdf2(userPassword, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeySize);

            try
            {
                using (var aesGcm = new AesGcm(kek, TagSize))
                {
                    aesGcm.Encrypt(nonce, plainBytes, ciphertext, tag);
                }

                byte[] payload = new byte[1 + SaltSize + NonceSize + TagSize + ciphertext.Length];
                int offset = 0;
                payload[offset++] = FormatVersion;
                Buffer.BlockCopy(salt, 0, payload, offset, SaltSize);
                offset += SaltSize;
                Buffer.BlockCopy(nonce, 0, payload, offset, NonceSize);
                offset += NonceSize;
                Buffer.BlockCopy(tag, 0, payload, offset, TagSize);
                offset += TagSize;
                Buffer.BlockCopy(ciphertext, 0, payload, offset, ciphertext.Length);

                byte[] dpapiBytes = ProtectedData.Protect(payload, DpapiEntropy, DataProtectionScope.CurrentUser);
                CryptographicOperations.ZeroMemory(payload);
                return WrappedPrefix + Convert.ToBase64String(dpapiBytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(kek);
                CryptographicOperations.ZeroMemory(plainBytes);
            }
        }

        internal static bool TryUnwrapVaultKey(string wrappedBlob, string userPassword, out string vaultKey)
        {
            vaultKey = null;
            if (string.IsNullOrEmpty(wrappedBlob) || string.IsNullOrEmpty(userPassword))
                return false;
            if (!wrappedBlob.StartsWith(WrappedPrefix, StringComparison.Ordinal))
                return false;

            byte[] kek = null;
            byte[] plainBytes = null;
            byte[] payload = null;
            try
            {
                byte[] dpapiBytes = Convert.FromBase64String(wrappedBlob.Substring(WrappedPrefix.Length));
                payload = ProtectedData.Unprotect(dpapiBytes, DpapiEntropy, DataProtectionScope.CurrentUser);

                int headerSize = 1 + SaltSize + NonceSize + TagSize;
                if (payload.Length <= headerSize || payload[0] != FormatVersion)
                    return false;

                byte[] salt = new byte[SaltSize];
                byte[] nonce = new byte[NonceSize];
                byte[] tag = new byte[TagSize];
                byte[] ciphertext = new byte[payload.Length - headerSize];

                int offset = 1;
                Buffer.BlockCopy(payload, offset, salt, 0, SaltSize);
                offset += SaltSize;
                Buffer.BlockCopy(payload, offset, nonce, 0, NonceSize);
                offset += NonceSize;
                Buffer.BlockCopy(payload, offset, tag, 0, TagSize);
                offset += TagSize;
                Buffer.BlockCopy(payload, offset, ciphertext, 0, ciphertext.Length);

                kek = Rfc2898DeriveBytes.Pbkdf2(userPassword, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeySize);
                plainBytes = new byte[ciphertext.Length];

                using (var aesGcm = new AesGcm(kek, TagSize))
                {
                    aesGcm.Decrypt(nonce, ciphertext, tag, plainBytes);
                }

                vaultKey = Encoding.UTF8.GetString(plainBytes);
                return !string.IsNullOrEmpty(vaultKey);
            }
            catch (Exception ex) when (ex is FormatException || ex is CryptographicException)
            {
                return false;
            }
            finally
            {
                if (kek != null) CryptographicOperations.ZeroMemory(kek);
                if (plainBytes != null) CryptographicOperations.ZeroMemory(plainBytes);
                if (payload != null) CryptographicOperations.ZeroMemory(payload);
            }
        }
    }
}
