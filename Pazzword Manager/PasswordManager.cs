using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace Pazzword_Manager
{
    class PasswordManager
    {
        private int Min = 5;
        internal string error1 = "Master password is too short";
        internal string error2 = "Decryption failed";

        private const string LowerChars = "abcdefghijklmnopqrstuvwxyz";
        private const string UpperChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string DigitChars = "0123456789";
        // Widely accepted special characters across websites (avoids quotes, slashes, angle brackets, *, &, spaces)
        private const string SafeSpecialChars = "!@#$%-_+=?";
        private const string AllPasswordChars = LowerChars + UpperChars + DigitChars + SafeSpecialChars;

        public PasswordManager()
        {
            Logger.Instance.Info("Startup");
        }

        private static string GetDaySuffix(DayOfWeek dayOfWeek)
        {
            switch (dayOfWeek)
            {
                case DayOfWeek.Sunday: return "Sun";
                case DayOfWeek.Monday: return "Mon";
                case DayOfWeek.Tuesday: return "Tue";
                case DayOfWeek.Wednesday: return "Wed";
                case DayOfWeek.Thursday: return "Thu";
                case DayOfWeek.Friday: return "Fri";
                case DayOfWeek.Saturday: return "Sat";
                default: return dayOfWeek.ToString().Substring(0, 3);
            }
        }

        internal static string GetEffectiveBackupFolder()
        {
            string configured = Reggy.GetBackupFolder();
            return string.IsNullOrWhiteSpace(configured)
                ? SqliteBase.FindWorkingFolder()
                : configured;
        }

        private static string GetBackupFilePath(string folder, DateTime date)
        {
            return Path.Combine(folder, SqliteBase.DefaultDatabaseFileName + "." + GetDaySuffix(date.DayOfWeek));
        }

        internal bool IsTodayBackupNeeded()
        {
            if (IsEmpty())
                return false;

            string targetFolder = GetEffectiveBackupFolder();
            string todayFile = GetBackupFilePath(targetFolder, DateTime.Now);
            if (!File.Exists(todayFile))
                return true;

            return File.GetLastWriteTime(todayFile).Date < DateTime.Now.Date;
        }

        internal bool TryBackUp(out string destinationOrError, string folderOverride = null)
        {
            string workingFolder = SqliteBase.FindWorkingFolder();
            string from = Path.Combine(workingFolder, SqliteBase.DefaultDatabaseFileName);

            if (!File.Exists(from))
            {
                destinationOrError = "Database file not found: " + from;
                return false;
            }

            string targetFolder = string.IsNullOrWhiteSpace(folderOverride)
                ? GetEffectiveBackupFolder()
                : folderOverride;

            if (!string.IsNullOrWhiteSpace(folderOverride) || !string.IsNullOrWhiteSpace(Reggy.GetBackupFolder()))
            {
                if (!Directory.Exists(targetFolder))
                {
                    // Keep a local fallback backup when the configured external/custom folder is unavailable.
                    if (string.IsNullOrWhiteSpace(folderOverride))
                    {
                        try
                        {
                            Utility.Backup(from, GetBackupFilePath(workingFolder, DateTime.Now));
                        }
                        catch { }
                    }
                    destinationOrError = "Backup folder not found: " + targetFolder;
                    return false;
                }
            }

            string to = GetBackupFilePath(targetFolder, DateTime.Now);
            try
            {
                Utility.Backup(from, to);
                destinationOrError = to;
                return true;
            }
            catch (Exception ex)
            {
                destinationOrError = "Failed to backup " + from + " to " + to + " " + ex.Message;
                return false;
            }
        }

        // return filename or "Failed..."
        public string BackUp()
        {
            TryBackUp(out string result);
            return result;
        }

        internal bool IsEmpty()
        {
            var pt = new PasswordTable();
            try
            {
                return pt.IsEmpty();
            }
            finally
            {
                pt.Close();
            }
        }

        /*
        public async void SaveAsync(string passcode, IEnumerator<PasswordBean> passwords, PasswordTable passwordTable)
        {
            if (passcode.Length < 8)
                throw new Exception(error1);

            await Task.Run(() => Save(passcode, passwords, passwordTable));
        }
        */

        /*
        private int Save(string passcode, IEnumerator<PasswordBean> passwords, PasswordTable passwordTable)
        {
            Codec codec = new Codec(passcode);
            while (passwords.MoveNext())
            {
                PasswordBean bean = passwords.Current;
                if (bean.rowid < 0)
                {
                    Encode(codec, bean);
                    passwordTable.Insert(bean);
                }
                else if (bean.dirty)
                {
                    Encode(codec, bean);
                    passwordTable.Update(bean);
                }
            }
            return 0;
        }
        */

        /*
        TODO replace this with something that returns data? or fills the UI?
        */
        internal SortableBindingList<PasswordBean> Load(string passcode)
        {
            if (passcode.Length < Min)
                throw new Exception(error1);
            Codec codec = new Codec(passcode);

            PasswordTable pt = new PasswordTable();
            SortableBindingList<PasswordBean> rows;
            try
            {
                rows = pt.GetAll();
            }
            finally
            {
                pt.Close();
            }
            foreach (PasswordBean bean in rows)
                PDecode(codec, bean);
            return rows;
        }

        internal void Encode(string passcode, SortableBindingList<PasswordBean> beans)
        {
            PasswordTable pt = new PasswordTable();
            Codec codec = new Codec(passcode);
            try
            {
                foreach (PasswordBean bean in beans)
                {
                    try
                    {
                        PEncode(codec, bean);
                        pt.Update(bean);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine(ex.Message);
                    }
                }
            }
            finally
            {
                pt.Close();
            }
        }

        private void PEncode(Codec codec, PasswordBean bean)
        {
            bean.username = Incrypt(codec, bean.username);
            bean.password = Incrypt(codec, bean.password);
            bean.notes = Incrypt(codec, bean.notes);
        }

        private void PDecode(Codec codec, PasswordBean bean)
        {
            bean.username = Deecrypt(codec, Utility.GetString(bean.username));
            if (!codec.success) throw new Exception(error2);
            bean.password = Deecrypt(codec, Utility.GetString(bean.password));
            if (!codec.success) throw new Exception(error2);
            bean.notes = Deecrypt(codec, Utility.GetString(bean.notes));  //   why is notes not encrypted?
            if (!codec.success) throw new Exception(error2);
        }

        private string Incrypt(Codec codec, string text)
        {
            if (text != null && text.Length > 0)
                return codec.Encrypt(text);
            return text;
        }

        internal string Encrypt(string passcode, string password)
        {
            Codec codec = new Codec(passcode);
            return Incrypt(codec, password);
        }

        private string Deecrypt(Codec codec, string text)
        {
            if (text == null || text.Length < 1)
                return text;
            string decoded = codec.Decrypt(text);
            if (codec.success)
                return decoded;
            throw new Exception("Decryption failed");
        }

        internal string GeneratePassword(int length = 16)
        {
            if (length < 4)
                length = 16;

            char[] result = new char[length];
            result[0] = LowerChars[RandomNumberGenerator.GetInt32(LowerChars.Length)];
            result[1] = UpperChars[RandomNumberGenerator.GetInt32(UpperChars.Length)];
            result[2] = DigitChars[RandomNumberGenerator.GetInt32(DigitChars.Length)];
            result[3] = SafeSpecialChars[RandomNumberGenerator.GetInt32(SafeSpecialChars.Length)];

            for (int i = 4; i < length; i++)
                result[i] = AllPasswordChars[RandomNumberGenerator.GetInt32(AllPasswordChars.Length)];

            // Fisher-Yates shuffle so guaranteed character classes are randomly distributed
            for (int i = length - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (result[i], result[j]) = (result[j], result[i]);
            }

            return new string(result);
        }

        internal bool GoodMaster(string passcode)
        {
            PasswordTable pt = new PasswordTable();
            PasswordBean record;
            try
            {
                record = pt.GetAnyOne();
            }
            finally
            {
                pt.Close();
            }
            if (record == null)
                return true;
            Codec codec = new Codec(passcode);
            string decoded = "";
            if (record.password != null)
            {
                decoded = codec.Decrypt(record.password);
                return codec.success;
            }
            if (record.username != null)
            {
                decoded = codec.Decrypt(record.username);
                return codec.success;
            }
            if (record.notes != null)
            {
                decoded = codec.Decrypt(record.notes);
                return codec.success;
            }
            return false;
        }

        internal sealed class MergeResult
        {
            public SortableBindingList<PasswordBean> Beans { get; set; }
            public bool Cancelled { get; set; }
            public bool DialogShown { get; set; }
            public int ImportedTotal { get; set; }
            public int AddedCount { get; set; }
            public int UpdatedCount { get; set; }
            public int RemovedExistingCount { get; set; }
            public int ExactDuplicatesRemoved { get; set; }
            public int SkippedExactImported { get; set; }
            public int FailedCount { get; set; }
            public List<string> Errors { get; } = new List<string>();

            public bool HasChanges =>
                AddedCount > 0 || UpdatedCount > 0 || RemovedExistingCount > 0 || ExactDuplicatesRemoved > 0;
        }

        private static void EncryptBeanFields(Codec codec, PasswordBean bean, out string usernameEncrypted, out string passwordEncrypted, out string notesEncrypted)
        {
            string trimmedUser = (bean.username ?? string.Empty).Trim();
            usernameEncrypted = trimmedUser.Length > 0 ? codec.Encrypt(trimmedUser) : string.Empty;
            passwordEncrypted = !string.IsNullOrEmpty(bean.password) ? codec.Encrypt(bean.password) : null;
            notesEncrypted = !string.IsNullOrEmpty(bean.notes) ? codec.Encrypt(bean.notes) : null;
        }

        private static void DeduplicateExact(
            List<PasswordBean> source,
            out List<PasswordBean> kept,
            out List<PasswordBean> exactToRemove)
        {
            kept = new List<PasswordBean>();
            exactToRemove = new List<PasswordBean>();
            var visited = new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);

            for (int i = 0; i < source.Count; i++)
            {
                var current = source[i];
                if (current == null || visited.Contains(current))
                    continue;

                var group = new List<PasswordBean> { current };
                for (int j = i + 1; j < source.Count; j++)
                {
                    var other = source[j];
                    if (other != null && !visited.Contains(other) && current.SameData(other))
                        group.Add(other);
                }

                PasswordBean newest = group[0];
                for (int g = 1; g < group.Count; g++)
                {
                    if (group[g].datum > newest.datum)
                        newest = group[g];
                }

                kept.Add(newest);
                foreach (var bean in group)
                {
                    if (!ReferenceEquals(bean, newest))
                        exactToRemove.Add(bean);
                    visited.Add(bean);
                }
            }
        }

        // Silent, thread-safe exact-duplicate cleanup (safe to call on startup background thread)
        internal SortableBindingList<PasswordBean> RemoveExactDuplicates(SortableBindingList<PasswordBean> beans)
        {
            if (beans == null || beans.Count < 2)
                return beans;

            DeduplicateExact(new List<PasswordBean>(beans), out var kept, out var exactToRemove);
            if (exactToRemove.Count == 0)
                return beans;

            var pt = new PasswordTable();
            try
            {
                foreach (var bean in exactToRemove)
                {
                    if (bean.rowid >= 0)
                        pt.Delete(bean.rowid);
                }
            }
            finally
            {
                pt.Close();
            }

            return new SortableBindingList<PasswordBean>(kept);
        }

        internal MergeResult ImportAndResolve(
            IWin32Window owner,
            SortableBindingList<PasswordBean> existingBeans,
            IEnumerable<PasswordBean> externalData,
            string vaultKey,
            bool showPasswordsInitially = false,
            string targetDatabaseFolder = null)
        {
            var existingList = existingBeans != null ? new List<PasswordBean>(existingBeans) : new List<PasswordBean>();
            var importedList = new List<PasswordBean>();

            if (externalData != null)
            {
                foreach (var ext in externalData)
                {
                    if (ext == null || ext.IsBlank())
                        continue;
                    ext.NormalizeImportedMetadata();
                    importedList.Add(ext);
                }
            }

            var result = new MergeResult
            {
                Beans = existingBeans ?? new SortableBindingList<PasswordBean>(),
                ImportedTotal = importedList.Count
            };

            if (importedList.Count == 0)
                return result;

            DeduplicateExact(existingList, out var workingList, out var exactExistingToRemove);

            var importedSet = new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);
            foreach (var imp in importedList)
            {
                int matchIndex = -1;
                for (int i = 0; i < workingList.Count; i++)
                {
                    if (imp.SameData(workingList[i]))
                    {
                        matchIndex = i;
                        break;
                    }
                }

                if (matchIndex >= 0)
                {
                    result.SkippedExactImported++;
                    var existingMatch = workingList[matchIndex];
                    // If duplicate occurred within the imported file itself, keep the newer timestamp
                    if (importedSet.Contains(existingMatch) && imp.datum > existingMatch.datum)
                    {
                        importedSet.Remove(existingMatch);
                        workingList[matchIndex] = imp;
                        importedSet.Add(imp);
                    }
                    continue;
                }

                workingList.Add(imp);
                importedSet.Add(imp);
            }

            var removedBeans = new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);
            var modifiedBeans = new Dictionary<PasswordBean, PasswordBean>(ReferenceEqualityComparer.Instance);

            using (var dlg = new DuplicateResolverDialog(workingList, importedSet, isImportMode: true, showPasswordsInitially: showPasswordsInitially))
            {
                if (dlg.DuplicateCount > 0)
                {
                    result.DialogShown = true;
                    DialogResult dr = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
                    if (dr != DialogResult.OK)
                    {
                        result.Cancelled = true;
                        return result;
                    }

                    removedBeans = dlg.GetRemovedBeans();
                    modifiedBeans = dlg.GetModifiedBeans();
                }
            }

            return CommitMergeChanges(workingList, importedSet, exactExistingToRemove, removedBeans, modifiedBeans, vaultKey, result, targetDatabaseFolder);
        }

        internal MergeResult ResolveDuplicates(
            IWin32Window owner,
            SortableBindingList<PasswordBean> existingBeans,
            string vaultKey,
            bool showPasswordsInitially = false)
        {
            var result = new MergeResult
            {
                Beans = existingBeans ?? new SortableBindingList<PasswordBean>()
            };

            if (existingBeans == null || existingBeans.Count < 2)
                return result;

            DeduplicateExact(new List<PasswordBean>(existingBeans), out var workingList, out var exactExistingToRemove);

            var importedSet = new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);
            var removedBeans = new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);
            var modifiedBeans = new Dictionary<PasswordBean, PasswordBean>(ReferenceEqualityComparer.Instance);

            using (var dlg = new DuplicateResolverDialog(workingList, importedSet, isImportMode: false, showPasswordsInitially: showPasswordsInitially))
            {
                if (dlg.DuplicateCount > 0)
                {
                    result.DialogShown = true;
                    DialogResult dr = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
                    if (dr != DialogResult.OK)
                    {
                        result.Cancelled = true;
                        return result;
                    }

                    removedBeans = dlg.GetRemovedBeans();
                    modifiedBeans = dlg.GetModifiedBeans();
                }
            }

            if (exactExistingToRemove.Count == 0 && removedBeans.Count == 0 && modifiedBeans.Count == 0)
                return result;

            return CommitMergeChanges(workingList, importedSet, exactExistingToRemove, removedBeans, modifiedBeans, vaultKey, result);
        }

        internal MergeResult CommitMergeChanges(
            List<PasswordBean> workingList,
            HashSet<PasswordBean> importedSet,
            List<PasswordBean> exactExistingToRemove,
            HashSet<PasswordBean> removedBeans,
            Dictionary<PasswordBean, PasswordBean> modifiedBeans,
            string vaultKey,
            MergeResult result,
            string targetDatabaseFolder = null)
        {
            var failedInserts = new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);
            var codec = new Codec(vaultKey);
            var pt = new PasswordTable(targetDatabaseFolder);

            try
            {
                // 1. Delete exact duplicates and removed existing rows FIRST to prevent PRIMARY KEY (url, username, date) collisions
                foreach (var bean in exactExistingToRemove)
                {
                    if (bean.rowid >= 0)
                    {
                        pt.Delete(bean.rowid);
                        result.ExactDuplicatesRemoved++;
                    }
                }

                foreach (var bean in removedBeans)
                {
                    if (!importedSet.Contains(bean) && bean.rowid >= 0)
                    {
                        pt.Delete(bean.rowid);
                        result.RemovedExistingCount++;
                    }
                }

                // 2. Update surviving existing rows that were modified/merged in the dialog
                foreach (var kvp in modifiedBeans)
                {
                    var original = kvp.Key;
                    var updated = kvp.Value;
                    if (removedBeans.Contains(original) || importedSet.Contains(original))
                        continue;

                    original.CopyEditableFieldsFrom(updated);
                    if (string.IsNullOrEmpty(original.username))
                        original.username = " ";

                    EncryptBeanFields(codec, original, out string uenc, out string penc, out string nenc);
                    if (original.rowid >= 0)
                    {
                        if (pt.Update(original, uenc, penc, nenc))
                        {
                            result.UpdatedCount++;
                        }
                        else
                        {
                            result.FailedCount++;
                            result.Errors.Add($"Failed to update \"{original.name ?? original.uri}\": {pt.LastError ?? "database error"}");
                        }
                    }
                }

                // 3. Insert surviving imported rows (applying any field edits/merges made to them)
                foreach (var bean in workingList)
                {
                    if (removedBeans.Contains(bean) || !importedSet.Contains(bean))
                        continue;

                    if (modifiedBeans.TryGetValue(bean, out var updated))
                        bean.CopyEditableFieldsFrom(updated);

                    if (string.IsNullOrEmpty(bean.username))
                        bean.username = " ";

                    EncryptBeanFields(codec, bean, out string uenc, out string penc, out string nenc);
                    int newRowId = pt.Insert(bean, uenc, penc, nenc);
                    if (newRowId >= 0)
                    {
                        bean.rowid = newRowId;
                        result.AddedCount++;
                    }
                    else
                    {
                        failedInserts.Add(bean);
                        result.FailedCount++;
                        result.Errors.Add($"Failed to import \"{bean.name ?? bean.uri}\": {pt.LastError ?? "database error"}");
                    }
                }
            }
            finally
            {
                pt.Close();
            }

            var finalList = new List<PasswordBean>();
            foreach (var bean in workingList)
            {
                if (!removedBeans.Contains(bean) && !failedInserts.Contains(bean))
                    finalList.Add(bean);
            }

            result.Beans = new SortableBindingList<PasswordBean>(finalList);
            return result;
        }
    }
}
