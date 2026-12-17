using System.Text;

namespace Pazzword_Manager
{
    internal class Codec
    {
        AESWrapper aesw;
        AESWrapper legacyAesw;

        string Delimiter = "<||^1^||>";

        public bool success = true;

        internal Codec(string passcode)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(passcode);

            // Use up to 32 bytes directly for the AES-256 key
            aesw = new AESWrapper();
            aesw.Init(bytes);

            // Legacy key derivation (hex-encoded, effectively max 16 bytes) kept for backwards-compatible decryption
            string legacyKey = Utility.GetString(bytes).PadRight(32, '0');
            legacyAesw = new AESWrapper();
            legacyAesw.Init(legacyKey);
        }

        internal string Encrypt(string data)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(data + Delimiter); // why did I add the delimiter? some kind of check?
            byte[] output = aesw.Encrypt(bytes);
            return Utility.GetString(output);
        }

        internal string Decrypt(string data)
        {
            byte[] bytes = Utility.HexStringToBytes(data);
            if (bytes == null)
            {
                success = false;
                return null;
            }

            string result = TryDecrypt(aesw, bytes) ?? TryDecrypt(legacyAesw, bytes);
            if (result != null)
            {
                success = true;
                return result;
            }

            success = false;
            return null;
        }

        private string TryDecrypt(AESWrapper wrapper, byte[] bytes)
        {
            byte[] decrypted = wrapper.Decrypt(bytes);
            if (decrypted == null)
                return null;

            string text = Encoding.UTF8.GetString(decrypted);
            var delim = text.IndexOf(Delimiter);
            if (delim > 0)
                return text.Substring(0, delim);
            return null;
        }
    }
}


