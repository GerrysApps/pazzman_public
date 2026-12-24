using CsvHelper;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pazzword_Manager
{
    class FakeBean
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    internal class ImportExport
    {
        internal string Error = string.Empty;
        internal bool Export(string filepath, SortableBindingList<PasswordBean> beans)
        {
            if (beans.Count() == 0)
            {
                PasswordBean bean = new PasswordBean();
                bean.rowid = 0;
                bean.name = "Example (Disney)";
                bean.uri = "https://disney.com";
                bean.username = "MyUsername";
                bean.password = "MyPassword123!";
                bean.notes = "Use 0 for rowid for new entries; do not modify rowid for existing/exported entries.";
                beans.Add(bean);
            }
            try { 
               using (var writer = new StreamWriter(filepath)) 
                  using (var csv = CsvWriter.Create(writer, new CsvWriterOptions { FormatProvider = CultureInfo.InvariantCulture }, leaveOpen: true))
                  {
                     csv.WriteRecords(beans);
                  }
               return true;
            }
            catch(Exception ex)
            {
               Error = ex.Message;
               return false;
            }
        }

        internal IEnumerable<PasswordBean> Import(string filepath)
        {
            try 
            {
                using (var reader = new StreamReader(filepath))
                using (var csv = CsvReader.Create(reader, new CsvReaderOptions { FormatProvider = CultureInfo.InvariantCulture }, leaveOpen: true))
                {
                   return csv.GetRecords<PasswordBean>().ToList();
                }
            }
            catch (Exception ex)
            {
                Error = ex.Message;
                return null;
            }
        }

        private static readonly byte[] SqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");

        internal static bool HasSqliteHeader(string filepath)
        {
            try
            {
                using (var fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < SqliteHeader.Length)
                        return false;
                    byte[] header = new byte[SqliteHeader.Length];
                    int read = fs.Read(header, 0, header.Length);
                    if (read < SqliteHeader.Length)
                        return false;
                    for (int i = 0; i < SqliteHeader.Length; i++)
                    {
                        if (header[i] != SqliteHeader[i])
                            return false;
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        internal static bool IsSqliteFile(string filepath)
        {
            if (string.IsNullOrEmpty(filepath))
                return false;

            if (HasSqliteHeader(filepath))
                return true;

            string ext = Path.GetExtension(filepath);
            if (ext.Equals(".sqlite", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".db", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".s3db", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string fileName = Path.GetFileName(filepath);
            return fileName.IndexOf(".sqlite.", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal List<PasswordBean> ReadEncryptedSqlite(string filepath)
        {
            Error = string.Empty;

            if (!HasSqliteHeader(filepath))
            {
                Error = "The selected file is not a valid SQLite database.";
                return null;
            }

            try
            {
                string connStr = SqliteBase.BuildConnectionString(filepath, readOnly: true, failIfMissing: true);

                var rows = new List<PasswordBean>();
                using (var conn = new SQLiteConnection(connStr))
                {
                    conn.Open();

                    using (var checkCmd = new SQLiteCommand("SELECT name FROM sqlite_master WHERE type='table' AND name='passwords';", conn))
                    {
                        if (checkCmd.ExecuteScalar() == null)
                        {
                            Error = "The selected SQLite database does not contain a 'passwords' table.";
                            return null;
                        }
                    }

                    using (var cmd = new SQLiteCommand("SELECT rowid, * FROM passwords ORDER BY name, url, username;", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            string colName = reader.GetName(i);
                            if (!columns.ContainsKey(colName))
                                columns[colName] = i;
                        }

                        while (reader.Read())
                        {
                            var bean = new PasswordBean();

                            if (columns.TryGetValue("rowid", out int rowidIdx) && !reader.IsDBNull(rowidIdx))
                                bean.rowid = Utility.GetInt(reader.GetValue(rowidIdx));

                            bean.name = ReadStringColumn(reader, columns, "name");
                            bean.uri = ReadStringColumn(reader, columns, "url");
                            bean.username = ReadStringColumn(reader, columns, "username");
                            bean.password = ReadStringColumn(reader, columns, "password");
                            bean.group = ReadStringColumn(reader, columns, "group");
                            bean.notes = ReadStringColumn(reader, columns, "notes");

                            if (columns.TryGetValue("date", out int dateIdx) && !reader.IsDBNull(dateIdx))
                            {
                                object rawDate = reader.GetValue(dateIdx);
                                if (rawDate is DateTime dt)
                                    bean.datum = dt;
                                else if (DateTime.TryParse(rawDate.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)
                                         || DateTime.TryParse(rawDate.ToString(), out dt))
                                    bean.datum = dt;
                                bean.dats = bean.datum.ToString("yyyy-MM-dd HH:mm tt");
                            }

                            rows.Add(bean);
                        }
                    }
                }

                return rows;
            }
            catch (Exception ex)
            {
                Error = ex.Message;
                return null;
            }
        }

        internal bool TryDecryptRecords(List<PasswordBean> encryptedRows, string recoveryKey, out List<PasswordBean> decryptedRows)
        {
            return TryDecryptRecords(encryptedRows, recoveryKey, out decryptedRows, out _);
        }

        internal bool TryDecryptRecords(List<PasswordBean> encryptedRows, string recoveryKey, out List<PasswordBean> decryptedRows, out string matchedKey)
        {
            decryptedRows = null;
            matchedKey = null;
            if (encryptedRows == null || string.IsNullOrEmpty(recoveryKey))
                return false;

            if (TryDecryptRecordsWithExactKey(encryptedRows, recoveryKey, out decryptedRows))
            {
                matchedKey = recoveryKey;
                return true;
            }

            string trimmed = recoveryKey.Trim();
            if (!string.Equals(trimmed, recoveryKey, StringComparison.Ordinal) && trimmed.Length >= 5
                && TryDecryptRecordsWithExactKey(encryptedRows, trimmed, out decryptedRows))
            {
                matchedKey = trimmed;
                return true;
            }

            return false;
        }

        private static bool TryDecryptRecordsWithExactKey(List<PasswordBean> encryptedRows, string key, out List<PasswordBean> decryptedRows)
        {
            decryptedRows = null;
            if (string.IsNullOrEmpty(key) || key.Length < 5)
                return false;

            var codec = new Codec(key);
            var result = new List<PasswordBean>(encryptedRows.Count);

            foreach (var src in encryptedRows)
            {
                if (!TryDecryptField(codec, src.username, out string username))
                    return false;
                if (!TryDecryptField(codec, src.password, out string password))
                    return false;
                if (!TryDecryptField(codec, src.notes, out string notes))
                    return false;

                result.Add(new PasswordBean
                {
                    rowid = src.rowid,
                    name = src.name ?? string.Empty,
                    uri = src.uri,
                    username = username,
                    password = password,
                    group = src.group,
                    notes = notes,
                    datum = src.datum,
                    dats = src.dats
                });
            }

            decryptedRows = result;
            return true;
        }

        private static bool TryDecryptField(Codec codec, string text, out string decrypted)
        {
            if (string.IsNullOrEmpty(text))
            {
                decrypted = text;
                return true;
            }

            string decoded = codec.Decrypt(text);
            if (!codec.success)
            {
                decrypted = null;
                return false;
            }

            decrypted = decoded;
            return true;
        }

        private static string ReadStringColumn(SQLiteDataReader reader, Dictionary<string, int> columns, string name)
        {
            if (!columns.TryGetValue(name, out int idx) || reader.IsDBNull(idx))
                return string.Empty;
            object val = reader.GetValue(idx);
            return val == null ? string.Empty : val.ToString();
        }

    } // end class
}
