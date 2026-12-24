using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using static System.Net.Mime.MediaTypeNames;

namespace Pazzword_Manager
{
    // Note: SQLite does not return rowid unless explicitly selected.
    class PasswordTable : SqliteBase
    {
        readonly string TableName = @"passwords";

        internal bool Created = false;

        public PasswordTable(string folderOverride = null) : base(folderOverride)
        {
            if (!System.IO.Directory.Exists(ProjectRootFolder))
                return;

            // march 15 remove 'not null' from username (untested)
            string TableSQL = $"CREATE TABLE {TableName} ([name] VARCHAR, [url] VARCHAR, [username] VARCHAR, [password] VARCHAR," +
                              $"[group] VARCHAR, [notes] VARCHAR, [date] DATETIME NOT NULL, PRIMARY KEY ([url], [username], [date]))";

            Created = base._createTable(TableName, TableSQL);
        }

        private void ChangeUsernameAllowNull()
        {
            string mod = $"ALTER TABLE {TableName} ALTER COLUMN username TEXT NULL";
        }

        public SortableBindingList<PasswordBean> GetAll()
        {
//          string sql = $"Select rowid, name, url, username, password, `group`, notes, date From {TableName} Order By name, url, username";
            string sql = $"Select rowid,* From {TableName} Order By name, url, username";
            return hashList2PasswordList(base.Select(sql));
        }

        internal PasswordBean GetAnyOne()
        {
            if (IsEmpty())
                return null;
            string sql = $"Select rowid, name, url, username, password, `group`, notes, date From {TableName} Where password IS NOT null OR username IS NOT null OR notes IS NOT null Limit 1";
            SortableBindingList<PasswordBean> list = hashList2PasswordList(base.Select(sql));
            return list.First();
        }

        public bool IsEmpty()
        {
            if (Created)
                return true;
            string sql = $"Select rowid From {TableName} Limit 1";
            var rows = base.Select(sql);
            return rows.Count == 0;
        }

        public int MaxRowId()
        {
            string sql = $"Select rowid From {TableName} Order By rowid desc Limit 1";
            var rows = base.Select(sql);
            var row = rows[0];
            return Utility.GetInt(row["rowid"]);
        }

        private SortableBindingList<PasswordBean> hashList2PasswordList(List<Hashtable> rows)
        {
            SortableBindingList<PasswordBean> beans = new SortableBindingList<PasswordBean>();
            for (int i = 0; i < rows.Count; i++)
                beans.Add(hash2Passbean(null, rows[i]));
            return beans;
        }

        private PasswordBean hash2Passbean(Codec encryptor, Hashtable row)
        {
            PasswordBean pm = new PasswordBean();

            pm.rowid = Utility.GetInt(row["rowid"]);
            if (row.ContainsKey("date"))
            {
                pm.datum = (DateTime)row["date"];
                pm.dats = pm.datum.ToString("yyyy-MM-dd HH:mm tt");
            }
            if (row.ContainsKey("name") && row["name"].GetType() != typeof(System.DBNull))
                pm.name = getSafeString(row, "name");
            if (row.ContainsKey("url") && row["url"].GetType() != typeof(System.DBNull))
                pm.uri = getSafeString(row, "url");
            if (row.ContainsKey("username") && row["username"].GetType() != typeof(System.DBNull))
            {
                pm.username = getSafeString(row, "username");
                ////                if (encryptor != null)
                ////                    pm.dusername = encryptor.Decrypt(pm.eusername);
            }
            if (row.ContainsKey("password") && row["password"].GetType() != typeof(System.DBNull))
            {
                pm.password = getSafeString(row, "password");
                ////                if (encryptor != null)
                ////                    pm.dpassword = encryptor.Decrypt(pm.epassword);
            }
            if (row.ContainsKey("notes") && row["notes"].GetType() != typeof(System.DBNull))
                pm.notes = getSafeString(row, "notes");
            if (row.ContainsKey("group") && row["group"].GetType() != typeof(System.DBNull))
                pm.group = getSafeString(row, "group");

            return pm;
        }

        internal int Insert(PasswordBean pb, string username, string password, string notes)
        {
            if (pb.datum == default(DateTime))
            {
                pb.datum = DateTime.Now;
                pb.dats = pb.datum.ToString("yyyy-MM-dd HH:mm tt");
            }

            string sql = $"Insert Into {TableName} (name, url, username, password, `group`, notes, `date`) Values (@p0,  @p1, @p2, @p3, @p4, @p5, @p6)";

            for (int attempt = 0; attempt < 1000; attempt++)
            {
                if (Execute(sql, new object[] { pb.name, pb.uri, username, password, pb.group, notes, pb.datum }))
                {
                    object lastId = SelectOne("SELECT last_insert_rowid();");
                    int id = Utility.GetInt(lastId);
                    return id > 0 ? id : MaxRowId();
                }

                if (!LastErrorIsUniqueConstraint)
                    return -1;

                // Resolve PRIMARY KEY (url, username, date) collision by nudging the timestamp
                pb.datum = pb.datum.AddSeconds(1);
                pb.dats = pb.datum.ToString("yyyy-MM-dd HH:mm tt");
            }

            return -1;
        }

        //____________________________________________________________________________________
        internal bool Update(PasswordBean pb, string username, string password, string notes)
        {
            string sql = $"Update {TableName} Set name = @p0, url = @p1, username = @p2, password = @p3, `group` = @p4, notes = @p5, `date` = @p6 Where rowid = @p7";

            for (int attempt = 0; attempt < 1000; attempt++)
            {
                if (Execute(sql, new object[] { pb.name, pb.uri, username, password, pb.group, notes, pb.datum, pb.rowid }))
                    return true;

                if (!LastErrorIsUniqueConstraint)
                    return false;

                pb.datum = pb.datum.AddSeconds(1);
                pb.dats = pb.datum.ToString("yyyy-MM-dd HH:mm tt");
            }

            return false;
        }

        internal bool Update(PasswordBean bean)
        {
            return Update(bean, bean.username, bean.password, bean.notes);
        }

        //____________________________________________________________________________________
        internal void Delete(int p)
        {
            if (p < 0)
                return;
            string sql = $"Delete From {TableName} Where rowid = @p0";
            Execute(sql, new object[] { p });
        }
    }
}

