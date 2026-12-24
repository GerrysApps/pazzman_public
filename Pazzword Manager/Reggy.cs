using System;
using Microsoft.Win32;

namespace Pazzword_Manager
{
    public class Reggy
    {
        static string EditMode = "em2";
        static string Private = "Prt";
        static string Simple = "Smp";
        static string PASSWORD = "A1.0";
        static string SAVE = "A1.n";
        static string VaultKey = "VK1";
        static string BackupFolder = "BkDir";
        static string DatabaseFolder = "DbDir";

        static string appDirectory = AppContext.BaseDirectory;
        static string _appDirectory = null;

        internal static string GetDatabaseFolder()
        {
            RegistryKey regkey = get();
            var val = regkey.GetValue(DatabaseFolder, null);
            return val?.ToString();
        }

        internal static void SetDatabaseFolder(string folder)
        {
            RegistryKey regkey = get();
            if (string.IsNullOrWhiteSpace(folder))
                regkey.DeleteValue(DatabaseFolder, false);
            else
                regkey.SetValue(DatabaseFolder, folder);
        }

        internal static string GetBackupFolder()
        {
            RegistryKey regkey = get();
            var val = regkey.GetValue(BackupFolder, null);
            return val?.ToString();
        }

        internal static void SetBackupFolder(string folder)
        {
            RegistryKey regkey = get();
            if (string.IsNullOrWhiteSpace(folder))
                regkey.DeleteValue(BackupFolder, false);
            else
                regkey.SetValue(BackupFolder, folder);
        }

        internal static string GetWrappedVaultKey()
        {
            RegistryKey regkey = get();
            var val = regkey.GetValue(VaultKey, null);
            return val?.ToString();
        }

        internal static void SaveWrappedVaultKey(string wrapped)
        {
            RegistryKey regkey = get();
            regkey.SetValue(VaultKey, wrapped);
        }

        internal static void DeleteWrappedVaultKey()
        {
            RegistryKey regkey = get();
            regkey.DeleteValue(VaultKey, false);
        }

        internal static void DeleteLegacyStoredPassword()
        {
            RegistryKey regkey = get();
            regkey.DeleteValue(PASSWORD, false);
            regkey.DeleteValue(SAVE, false);
        }
        internal static void SetPrivacy(bool check)
        {
            RegistryKey regkey = get();
            regkey.SetValue(Private, check.ToString());
        }
        internal static void SetSimple(bool check)
        {
            RegistryKey regkey = get();
            regkey.SetValue(Simple, check.ToString());
        }
        internal static void SetEditMode(int check)
        {
            RegistryKey regkey = get();
            regkey.SetValue(EditMode, check);
        }

        static RegistryKey get()
        {
            if (_appDirectory == null)
            {
                _appDirectory = appDirectory
                .Replace("C:\\", "")
                .Replace("Pazzword", "pz")
                .Replace("pazzword", "pz")
                .Replace(':', '_')
                .Replace('/', '_')
                .Replace('\\', '_')
                .Replace(' ', '_')
                .Replace('(', '_')
                .Replace(')', '_')
                .Replace('-', '_')
                .Replace('.', '_')
                .Trim('_');
            }

            RegistryKey baseKey = Registry.CurrentUser.CreateSubKey("Software");
            RegistryKey pazzKey = baseKey.CreateSubKey("pazz_23");
            RegistryKey userKey = pazzKey.CreateSubKey(_appDirectory);
            return userKey;
        }

        internal static bool GetPrivacy()
        {
            RegistryKey regkey = get();
            var save = regkey.GetValue(Private, null);
            if (save == null)
                return true;
            return save.ToString().ToUpper().Equals("TRUE");
        }

        internal static bool GetSimple()
        {
            RegistryKey regkey = get();
            var save = regkey.GetValue(Simple, null);
            if (save == null)
                return false;
            return save.ToString().ToUpper().Equals("TRUE");
        }

        internal static int GetEditMode()
        {
            RegistryKey regkey = get();
            return (int)regkey.GetValue(EditMode, 1);
        }

        internal static void SaveSizeLocation(int w, int h, int x, int y)
        {
            RegistryKey regkey = get();
            regkey.SetValue("w", w);
            regkey.SetValue("h", h);
            regkey.SetValue("x", x);
            regkey.SetValue("y", y);
        }
        internal static void GetSizeLocation(out int w, out int h, out int x, out int y)
        {
            RegistryKey regkey = get();
            w = (int)regkey.GetValue("w", 0);
            h = (int)regkey.GetValue("h", 0);
            x = (int)regkey.GetValue("x", 0);
            y = (int)regkey.GetValue("y", 0);
        }

        internal static void SaveColumnVisible(int index, int show, int editing)
        {
            string key = $"col.{editing}.{index}";
            RegistryKey regkey = get();
            regkey.SetValue(key, show);
        }

        internal static bool GetColumnVisible(int index, int editing)
        {
            string key = $"col.{editing}.{index}";
            RegistryKey regkey = get();
            return (int)regkey.GetValue(key, 1) == 1;
        }
    }
}
