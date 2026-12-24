using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Org.BouncyCastle.Utilities.Encoders;

namespace Pazzword_Manager
{
    public class Utility
    {

        public static bool CanWriteToFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                return false;

            string tmp = Path.Combine(folderPath, $".pazzword_write_test_{Guid.NewGuid():N}.tmp");
            try
            {
                using (var file = File.OpenWrite(tmp))
                {
                }
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                try
                {
                    if (File.Exists(tmp))
                        File.Delete(tmp);
                }
                catch { }
            }
        }

        public static bool CanWriteToCurrentFolder()
        {
            return CanWriteToFolder(@".\");
        }

        internal static void Backup(string from, string to)
        {
            if (!File.Exists(from))
                return;

            string dir = Path.GetDirectoryName(to);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string temp = to + ".tmp";
            try
            {
                File.Copy(from, temp, true);
                File.Move(temp, to, true);
            }
            catch
            {
                try
                {
                    if (File.Exists(temp))
                        File.Delete(temp);
                }
                catch { }
                throw;
            }
        }

        /*
        public static bool hasWriteAccessToFolder(string folderPath)
        {
            try
            {
                System.Security.AccessControl.DirectorySecurity ds = Directory.GetAccessControl(folderPath);
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }
        */

        static public int GetInt(object thing)
        {
            if (thing == null)
                return 0;
            if (thing.GetType() == typeof(int))
                return (int)thing;
            if (thing.GetType() == typeof(short))
                return (short)thing;
            if (thing.GetType() == typeof(float))
                return (int)thing;
            if (thing.GetType() == typeof(double))
                return (int)thing;
            if (thing.GetType() == typeof(byte))
                return (int)thing;
            if (thing.GetType() == typeof(System.Int64))
                return (int)(System.Int64)thing;
            if (thing.GetType() == typeof(System.Int32))
                return (int)(System.Int32)thing;
            if (thing.GetType() == typeof(System.Int16))
                return (int)(System.Int16)thing;
            if (thing.GetType() == typeof(System.UInt16))
                return (int)(System.UInt16)thing;
            try
            {
                if (thing.GetType() == typeof(System.String))
                    return Int32.Parse((string)thing);
                return Int32.Parse(thing.ToString());
            }
            catch (Exception)
            {
                return 0;
            }
        }

        static public string GetString(object thing)
        {
            if (thing == null)
                return string.Empty;
            if (thing.GetType() == typeof(string))
                return (string)thing;
            if (thing.GetType() == typeof(System.DBNull))
                return string.Empty;
            if (thing.GetType() == typeof(byte[]))
            {
                byte[] bytes = (byte[])thing;
                StringBuilder hex = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                    if (bytes[i] < 16)
                        hex.Append("0" + bytes[i].ToString("X"));
                    else
                        hex.Append(bytes[i].ToString("X"));
                return hex.ToString();
            }
            return thing.ToString();
        }

        static public bool GetBool(object thing)
        {
            if (thing == null)
                return false;
            if (thing.GetType() == typeof(bool))
                return (bool)thing;
            if (thing.GetType() == typeof(Boolean))
                return (Boolean)thing;
            return thing.ToString().ToLower().Equals("true");
        }

        static internal double GetDouble(object thing)
        {
            if (thing == null)
                return 0;
            if (thing.GetType() == typeof(double))
                return (double)thing;
            if (thing.GetType() == typeof(int))
                return (int)thing;
            if (thing.GetType() == typeof(short))
                return (short)thing;
            if (thing.GetType() == typeof(float))
                return (int)thing;
            if (thing.GetType() == typeof(byte))
                return (int)thing;
            if (thing.GetType() == typeof(System.Int64))
                return (int)(System.Int64)thing;
            if (thing.GetType() == typeof(System.Int32))
                return (int)(System.Int32)thing;
            if (thing.GetType() == typeof(System.Int16))
                return (int)(System.Int16)thing;
            return GetDoubleFromString(thing);
        }

        static internal float GetFloat(object thing)
        {
            if (thing == null)
                return 0;
            if (thing.GetType() == typeof(double))
                return (float)(double)thing;
            if (thing.GetType() == typeof(int))
                return (int)thing;
            if (thing.GetType() == typeof(short))
                return (short)thing;
            if (thing.GetType() == typeof(float))
                return (int)thing;
            if (thing.GetType() == typeof(byte))
                return (int)thing;
            if (thing.GetType() == typeof(System.Int64))
                return (int)(System.Int64)thing;
            if (thing.GetType() == typeof(System.Int32))
                return (int)(System.Int32)thing;
            if (thing.GetType() == typeof(System.Int16))
                return (int)(System.Int16)thing;
            return (float)GetDoubleFromString(thing);
        }

        static double GetDoubleFromString(object thing)
        {
            if (thing == null)
                return 0;
            try
            {
                return Double.Parse(thing.ToString());
            }
            catch (Exception)
            {
                return 0;
            }
        }

        static internal void ReplaceBytes(byte[] bytes, int start, byte[] with)
        {
            if (start < 0 || bytes == null || with == null || bytes.Length < 1 || with.Length < 1)
                return;
            for (int i = 0; i < with.Length && start + i < bytes.Length; i++)
                bytes[start + i] = with[i];
        }

        static public byte[] GetBytes(byte[] bytes, int start, int stop)
        {
            if (start >= stop)
                return null;
            byte[] tmp = new byte[stop - start];
            for (int i = 0; i < tmp.Length; i++)
                tmp[i] = bytes[i + start];
            return tmp;
        }

        static public byte[] Realloc(byte[] bytes, int newSize)
        {
            byte[] tmp = new byte[newSize];
            for (int i = 0; i < tmp.Length; i++)
                if (i < bytes.Length)
                    tmp[i] = bytes[i];
                else
                    tmp[i] = 0;
            return tmp;
        }

        static public byte[] HexStringToBytes(string text)
        {
            if (text == null || text.Length == 0)
                return null;
            try
            {
                return Hex.Decode(text);
            }
            catch(Exception ex)
            {
                Console.WriteLine("HexStringToBytes failed " + ex.Message);
                return null;
            }
        }
    }
}

