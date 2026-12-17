using System.Text;
using System.IO;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.IO;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;

namespace Pazzword_Manager
{
    internal class AESWrapper
    {
        private KeyParameter key_;
        private IBufferedCipher encryptCipher_;
        private IBufferedCipher decryptCipher_;

        /*
         How many characters do we need?

         10 digits:             0123456789
         26 lower case letters: abcdefghijklmnopqrstuvwxyz
         26 upper case letters: ABCDEFGHIJKLMNOPQRSTUVWXYZ
         33 special characters: `~!@#$%^&*()-_=+[]\{}|;':",./<>? 
         95 characters

         With a minimum of 8 characters there are 6634204312890625 combinations,
         in a brute force attack at 1 million attempts (per second), it would take 210 years 
         to try all possiblities (average of 105 years to crack)
         */

        internal void Init(string key)
        {
            Init(StringToBytes(key));
        }

        internal void Init(byte[] keyBytes)
        {
            if (keyBytes.Length != 256 / 8)
                keyBytes = Utility.Realloc(keyBytes, 256 / 8);

            key_ = ParameterUtilities.CreateKeyParameter("AES", keyBytes);
            encryptCipher_ = CipherUtilities.GetCipher("AES/ECB/NoPadding");
            encryptCipher_.Init(true, key_);
            decryptCipher_ = CipherUtilities.GetCipher("AES/ECB/NoPadding");
            decryptCipher_.Init(false, key_);
        }

        private static byte[] StringToBytes(string key)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(key);

            // turn it back:
            // string orig = Encoding.ASCII.GetString(bytes);

            return bytes;
        }

        // the resulting array length is a multiple of 16
        public byte[] Encrypt(byte[] data)
        {
            byte[] bytes = Resize16(data);
            for (int i = 0; i < bytes.Length; i += 16)
            {
                byte[] part = Utility.GetBytes(bytes, i, i + 16);
                part = Encrypt16(part);
                if (part == null)
                    return null;
                Utility.ReplaceBytes(bytes, i, part);
            }
            return bytes;
        }

        // the resulting array length is (still) a multiple of 16
        public byte[] Decrypt(byte[] data)
        {
            if (data == null)
                return null;
            byte[] bytes = new byte[data.Length];
            for (int i = 0; i < data.Length; i++)
                bytes[i] = data[i];
            for (int l = 0; l < data.Length; l += 16)
            {
                byte[] part = Utility.GetBytes(data, l, l + 16);
                part = Decrypt16(part);
                if (part == null)
                    return null;
                Utility.ReplaceBytes(bytes, l, part);
            }
            return bytes;
        }

        private byte[] Resize16(byte[] data)
        {
            int remain = (data.Length) % 16;
            if (remain == 0)
                return data;
            return Utility.Realloc(data, data.Length + (16 - remain));
        }

        private byte[] Encrypt16(byte[] data)
        {
            MemoryStream memStream = new MemoryStream();
            CipherStream cipherStream = new CipherStream(memStream, null, encryptCipher_);
            for (int i = 0; i != data.Length / 2; i++)
                cipherStream.WriteByte(data[i]);
            cipherStream.Write(data, data.Length / 2, data.Length - data.Length / 2);
            cipherStream.Close();
            byte[] bytes = memStream.ToArray();
            return bytes;
        }

        private byte[] Decrypt16(byte[] data)
        {
            MemoryStream memStream = new MemoryStream(data, false);
            CipherStream cipherStream = new CipherStream(memStream, decryptCipher_, null);
            BinaryReader dIn = new BinaryReader(cipherStream);
            byte[] bytes = new byte[data.Length];
            for (int i = 0; i != data.Length / 2; i++)
                bytes[i] = dIn.ReadByte();
            int remaining = bytes.Length - data.Length / 2;
            byte[] extra = dIn.ReadBytes(remaining);
            if (extra.Length < remaining)
                return null;
            extra.CopyTo(bytes, data.Length / 2);
            return bytes;
        }
    }
}
