using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.SQLite;
using System.IO;
using System.Collections;

namespace Pazzword_Manager
{
    internal class SqliteBase
    {
        internal const string DefaultDatabaseFileName = "PazzwordSafe.sqlite";
        private static string projectFile = DefaultDatabaseFileName;
        private string projectFolder = @".\";

        private string connStr_ = null;
        private SQLiteConnection database_;
        private SQLiteTransaction transaction_ = null;

        internal bool LastErrorIsUniqueConstraint { get; private set; }
        internal string LastError { get; private set; }

        //       internal string path_;
        protected string[] columnNames_;

        //public const string DateFormat = "yyyy-MM-dd HH:mm:ss";
        //public const string DateFormatMs = "yyyy-MM-dd HH:mm:ss.ffff";

        //        string projectRoot_ = null;
        //       string projectName_ = null;

        //string oldversion = "";
        // string currversion = "0023";
        //        string suffix = ".sqlite";

        public SqliteBase(string folderOverride = null)
        {
            projectFolder = !string.IsNullOrWhiteSpace(folderOverride)
                ? EnsureTrailingSeparator(folderOverride.Trim())
                : FindWorkingFolder(projectFile);
            string path = Path.Combine(ProjectRootFolder, projectFile);
            if (Directory.Exists(projectFolder))
            {
                if (!File.Exists(path))
                {
                    try
                    {
                        SQLiteConnection.CreateFile(path);
                    }
                    catch (Exception ex)
                    {
                        LastError = ex.Message;
                    }
                }
            }
            else
            {
                LastError = "Database folder not found: " + projectFolder;
            }
            ConnectionString = path;
        }

        public string ProjectFile   // property
        {
            get { return projectFile; }   // get method
            private set { projectFile = value; }  // set method
        }

        public string ProjectRootFolder   // property
        {
            get { return projectFolder; }   // get method
            private set { projectFolder = value; }  // set method
        }

        protected string ConnectionString
        {
            get
            {
                return connStr_;
            }
            set
            {
                connStr_ = BuildConnectionString(value);
            }
        }

        internal static string BuildConnectionString(string dbPath, bool readOnly = false, bool failIfMissing = false)
        {
            // System.Data.SQLite requires leading \\\\ for UNC paths in Data Source
            string dataSource = !string.IsNullOrEmpty(dbPath) && dbPath.StartsWith(@"\\", StringComparison.Ordinal)
                ? @"\\" + dbPath
                : dbPath;

            var csb = new SQLiteConnectionStringBuilder
            {
                DataSource = dataSource,
                ReadOnly = readOnly,
                FailIfMissing = failIfMissing,
                Pooling = false
            };
            return csb.ConnectionString;
        }

        internal static string EnsureTrailingSeparator(string folder)
        {
            if (string.IsNullOrEmpty(folder))
                return folder;
            return folder.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                || folder.EndsWith(Path.AltDirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? folder
                : folder + Path.DirectorySeparatorChar;
        }

        internal static string NormalizeFolderPath(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
                return string.Empty;
            try
            {
                string full = Path.GetFullPath(folder.Trim());
                return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return folder.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
        }

        internal static bool PathsEqual(string folderA, string folderB)
        {
            return string.Equals(NormalizeFolderPath(folderA), NormalizeFolderPath(folderB), StringComparison.OrdinalIgnoreCase);
        }

        internal static string GetDefaultLocalFolder(string project = null)
        {
            if (project == null)
                project = projectFile;
            string exeDir = AppContext.BaseDirectory;
            if (!string.IsNullOrWhiteSpace(exeDir) && Utility.CanWriteToFolder(exeDir))
                return EnsureTrailingSeparator(exeDir);
            if (Utility.CanWriteToCurrentFolder())
                return EnsureTrailingSeparator(Path.GetFullPath(@".\"));
            string projectFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "OrangeSoftware.net",
                project);
            if (!Directory.Exists(projectFolder))
                Directory.CreateDirectory(projectFolder);
            return EnsureTrailingSeparator(projectFolder);
        }

        internal static string FindWorkingFolder(string project = null)
        {
            string configured = Reggy.GetDatabaseFolder();
            if (!string.IsNullOrWhiteSpace(configured))
                return EnsureTrailingSeparator(configured.Trim());
            return GetDefaultLocalFolder(project);
        }

        internal static bool IsDatabaseFolderAvailable(out string folder)
        {
            folder = FindWorkingFolder();
            return !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder);
        }

        internal static string GetDatabaseFilePath(string folderOverride = null)
        {
            string folder = !string.IsNullOrWhiteSpace(folderOverride)
                ? EnsureTrailingSeparator(folderOverride.Trim())
                : FindWorkingFolder();
            return Path.Combine(folder, projectFile);
        }

        // returns true if the table was created, false otherwise
        protected bool _createTable(string name, string sql)
        {
            object o = SelectOne("SELECT name FROM sqlite_master WHERE type='table' AND name='" + name + "';");
            if (o != null)
                return false;
            Execute(sql);
            return true;
        }

        private bool Open()
        {
            try
            {
                if (!Directory.Exists(projectFolder))
                {
                    LastError = "Database folder not found: " + projectFolder;
                    database_ = null;
                    return false;
                }
                database_ = new SQLiteConnection(ConnectionString);
                database_.Open();

                // required for math functions:
                // 				new SqliteTable().Execute("SELECT load_extension('./libsqlitefunctions.so');");
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Logger.Instance.Error("Database.Open() " + ex);
                //	EventRouter.Instance.FireGeneric(eventTypeIds.error, "Open database: " + ex.Message);
                database_ = null;
                return false;
            }
        }

        // TODO don't do it this way?
        public bool IsOpen()
        {
            return database_ != null;
        }

        // TODO make this thread safe; also: call this
        public void Close()
        {
            if (database_ != null)
            {
                database_.Close();
                database_.Dispose();
            }
            database_ = null;
        }

        internal static void ReleaseAllConnections()
        {
            try
            {
                SQLiteConnection.ClearAllPools();
            }
            catch { }
        }

        // ALTER TABLE mytable ADD COLUMN group TEXT;
        internal void EnsureColumnExists(string table, string column, string alter)
        {
            try
            {
                if (!Directory.Exists(projectFolder))
                    return;
                if (database_ == null && !Open())
                    return;
                string checkColumn = $"PRAGMA table_info({table});";
                using (var command = new SQLiteCommand(checkColumn, database_))
                {
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                            if (reader["name"].ToString() == column)
                                return;
                    }
                }

                using (var command = new SQLiteCommand(alter, database_))
                {
                    command.ExecuteNonQuery();
                }
            }
            catch (Exception)
            {
                // Logger.Instance.Err("Failed to update database with new column " + ex.Message);
            }
            finally
            {
                Close();
            }
        }

        void ViewTest()
        {
            /* Select that also does some random math statements
			Select Analogs.Serial as Serial,
				Analogs.utc as Utc,
				cos(Analogs.Analog1 + DigitalInputs.Digital1) as Analog1Cos,
				Analogs.Analog1 as Analog1,
				Analogs.Analog2 as Analog2,
				DigitalInputs.Digital1 as Digital1
				From Analogs
			Left Join Digitalinputs Where
				Analogs.serial = Digitalinputs.serial
				And Analogs.utc = digitalinputs.utc
			 */
        }

        // TODO isn't this already in Utility?
        protected string getSafeString(Hashtable hash, string name)
        {
            if (hash == null || hash.Count == 0 || hash[name] == null)
                return string.Empty;
            if (hash[name].GetType() != typeof(System.DBNull))
                return (string)hash[name];
            return string.Empty;
        }

        void LoadMath_Test()
        {
            Execute("SELECT load_extension('./libsqlitefunctions.so');");
            // List<object[]> x = Select("select cos(radians(45))");
            // Console.WriteLine(x);
        }

        protected bool BeginTransaction()
        {
            try
            {
                if (database_ == null)
                    Open();
                transaction_ = database_.BeginTransaction();
                return true;
            }
            catch (Exception)
            {
                // Logger.Instance.Error("BeginTransaction() " + ex);
                return false;
            }
        }

        protected void CommitTransaction()
        {
            try
            {
                if (transaction_ != null)
                    transaction_.Commit();
            }
            catch (Exception)
            {
                // Logger.Instance.Error("CommitTransaction() " + ex);
            }
        }

        protected SQLiteCommand GetCommand()
        {
            if (database_ == null)
                Open();
            return new SQLiteCommand(database_);
        }

        //		public int Execute(SQLiteCommand command)
        //		{
        //			return 0;
        //		}

        void Insert_with_parameter_example()
        {
            using (SQLiteTransaction mytransaction = database_.BeginTransaction())
            {
                using (SQLiteCommand mycommand = new SQLiteCommand(database_))
                {
                    SQLiteParameter myparam = new SQLiteParameter();
                    int n;

                    mycommand.CommandText = "INSERT INTO MyTable (Id) VALUES(?)";
                    mycommand.Parameters.Add(myparam);

                    for (n = 0; n < 100000; n++)
                    {
                        myparam.Value = n + 1;
                        mycommand.ExecuteNonQuery();
                    }
                }
                mytransaction.Commit();
            }
        }

        public bool Execute(string sql, object[] parms)
        {
            LastErrorIsUniqueConstraint = false;
            LastError = null;
            try
            {
                if (database_ == null)
                    Open();
                using (SQLiteCommand command = new SQLiteCommand(database_))
                {
                    command.CommandText = sql;
                    for (int i = 0; i < parms.Length; i++)
                        command.Parameters.Add(new SQLiteParameter("@p" + i) { Value = parms[i], });

                    int rowsUpdated = command.ExecuteNonQuery();
                    return rowsUpdated == 1;
                }
            }
            catch (SQLiteException sex)
            {
                LastError = sex.Message;
                if (sex.ResultCode == SQLiteErrorCode.Constraint
                    || sex.ResultCode == SQLiteErrorCode.Constraint_Unique
                    || sex.ResultCode == SQLiteErrorCode.Constraint_PrimaryKey
                    || sex.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase)
                    || sex.Message.Contains("are not unique", StringComparison.OrdinalIgnoreCase)
                    || sex.Message.Contains("must be unique", StringComparison.OrdinalIgnoreCase))
                {
                    LastErrorIsUniqueConstraint = true;
                    return false;
                }
                return false;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        public int Execute(string sql, string[] paramNames, object[] parms)
        {
            try
            {
                if (database_ == null)
                    Open();
                SQLiteCommand command = new SQLiteCommand(database_);
                command.CommandText = sql;
                for (int i = 0; i < paramNames.Length && i < parms.Length; i++)
                    command.Parameters.Add(new SQLiteParameter(paramNames[i], parms[i]));
                int rowsUpdated = command.ExecuteNonQuery();
                return rowsUpdated;
            }
            catch (SQLiteException sex)
            {
                if (sex.Message.Contains("are not unique") || sex.Message.Contains("must be unique"))
                {
                    // garbage in, ignore
                    return 0;
                }
                // Logger.Instance.Error("SQLite exception Update(" + sql + ") " + sex);
                return 0;
            }
            catch (Exception)
            {
                // Logger.Instance.Error("Database.Update(" + sql + ") " + ex);
                return 0;
            }
        }

        public string sanitize(string sql)
        {
            return sql.Replace('"', '\"').Replace("\'", "\\'");
        }

        public int Execute(string sql)
        {
            SQLiteCommand command = null;
            try
            {
                if (database_ == null)
                    Open();
                command = new SQLiteCommand(database_);
                command.CommandText = sql;
                int rowsUpdated = command.ExecuteNonQuery();
                return rowsUpdated;
            }
            catch (SQLiteException sex)
            {
                if (sex.Message.Contains("are not unique") || sex.Message.Contains("must be unique"))
                {
                    // garbage in, ignore
                    return 0;
                }
                // Logger.Instance.Error("SQLite exception Update(" + sql + ") " + sex);
                return 0;
            }
            catch (Exception)
            {
                // Logger.Instance.Error("Database.Update(" + sql + ") " + ex);
                return 0;
            }
            finally
            {
                if (command != null)
                    command.Dispose();
            }
        }

        public object SelectOne(string select)
        {
            List<object[]> rows = pSelect(select);
            if (rows.Count == 1 && rows[0].Length == 1)
                return rows[0][0];
            return null;
        }

        //public List<object[]> Select(string sql) // , int columns, object[] parms)
        public List<Hashtable> Select(string sql, object[] parms = null) // , int columns, object[] parms)
        {
            columnNames_ = null;
            List<object[]> rows = new List<object[]>();
            List<Hashtable> rows2 = new List<Hashtable>();
            try
            {
                if (database_ == null)
                    Open();
                if (database_ == null)
                    return rows2;
                using (SQLiteCommand command = new SQLiteCommand(database_))
                {
                    command.CommandText = sql;
                    if (parms != null)
                        for (int i = 0; i < parms.Length; i++)
                            command.Parameters.Add(new SQLiteParameter("@p" + i) { Value = parms[i], });
                    using (SQLiteDataReader dr = command.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            object[] row = new object[dr.FieldCount];
                            if (columnNames_ == null && dr.FieldCount > 0)
                            {
                                columnNames_ = new string[dr.FieldCount];
                                for (int i = 0; i < dr.FieldCount; i++)
                                    columnNames_[i] = dr.GetName(i);
                            }
                            Hashtable ht = new Hashtable();
                            for (int i = 0; i < dr.FieldCount; i++)
                            {
                                row[i] = dr.GetValue(i);
                                ht.Add(dr.GetName(i), dr.GetValue(i));
                            }
                            rows2.Add(ht);
                            if (EmptyRow(row))
                                continue;
                            rows.Add(row);
                        }
                    }
                }
            }
            catch (Exception)
            {
                string p = string.Empty;
                if (parms != null)
                    foreach (string s in parms)
                        p += s + ",";
                // Logger.Instance.Error("Database.Read(" + sql + "," + p + ") " + ex);
            }
            return rows2;
        }

        private List<object[]> pSelect(string sql) // , int columns, object[] parms)
        {
            columnNames_ = null;
            List<object[]> rows = new List<object[]>();
            try
            {
                if (database_ == null)
                    Open();
                if (database_ == null)
                    return rows;
                using (SQLiteCommand command = new SQLiteCommand(database_))
                {
                    command.CommandText = sql;
                    using (SQLiteDataReader dr = command.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            object[] row = new object[dr.FieldCount];
                            if (columnNames_ == null && dr.FieldCount > 0)
                            {
                                columnNames_ = new string[dr.FieldCount];
                                for (int i = 0; i < dr.FieldCount; i++)
                                    columnNames_[i] = dr.GetName(i);
                            }
                            for (int i = 0; i < dr.FieldCount; i++)
                            {
                                row[i] = dr.GetValue(i);
                            }
                            if (EmptyRow(row))
                                continue;
                            rows.Add(row);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Logger.Instance.Error("Database.Read() " + ex);
            }
            return rows;
        }

        private bool EmptyRow(object[] row)
        {
            if (row == null || row.Length == 0)
                return true;
            object n = row[0];
            if (n.GetType().ToString().Equals("System.DBNull"))
                return true;
            return false;
        }
    } // end of class
} // end of namespace

