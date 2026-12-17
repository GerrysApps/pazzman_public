
using System;
using System.IO;

namespace Pazzword_Manager
{
    public class Logger
    {
        static public readonly Logger Instance = new Logger();

        public enum Level { Debug, Info, Error };

        private StreamWriter stream_ = null;

        private string prefix_ = "Log";
        private string logName_ = string.Empty;
        private bool showExc = true;	// display an exception 1 time only
        private bool flush = true;

        private static string GetLogFolder()
        {
            string root = System.IO.Path.GetDirectoryName(Environment.ProcessPath);
            string folder = $"{root}/Pazzmanager/".Replace("\\", "/");
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);
            return folder;
        }

        private void Init()
        {
            // logName_ = "program_log.txt";

            var today = DateTimeOffset.Now;
            var day = string.Empty;
            switch (today.DayOfWeek)
            {
                case DayOfWeek.Sunday: day = "Sun"; break;
                case DayOfWeek.Monday: day = "Mon"; break;
                case DayOfWeek.Tuesday: day = "Tue"; break;
                case DayOfWeek.Wednesday: day = "Wed"; break;
                case DayOfWeek.Thursday: day = "Thu"; break;
                case DayOfWeek.Friday: day = "Fri"; break;
                case DayOfWeek.Saturday: day = "Sat"; break;
            }

            try
            {
                logName_ = $"{GetLogFolder()}log.{day}.txt";
                File.Delete(logName_);

                stream_ = new StreamWriter(logName_, true);
            }
            catch (Exception)
            {
                // continue on...             why?
            }

            if (stream_ == null)
                try
                {
                    // fallback...
                    logName_ = prefix_ + ".txt";
                    stream_ = new StreamWriter(logName_, true);
                }
                catch (Exception)
                {
                    //                    if (!warned)
                    //                       System.Windows.Forms.MessageBox.Show("Failed to open log file: " + logName_);
                    //                  warned = true;
                }
        }

        internal static string Path()
        {
            if (Instance.stream_ == null)
                Instance.Init();
            Flush();
            return Instance.logName_;
        }

        internal void ViewLog()
        {
            try
            {
                if (stream_ == null)
                    Init();
                Close();
                /*
				String tmp = @System.Windows.Forms.Application.UserAppDataPath + "\\Log.txt";
				if (File.Exists(tmp))
					File.Delete(tmp);
				File.Copy(logName_, tmp);
				System.Diagnostics.Process.Start("Notepad.exe", tmp);
                */
                Init();
            }
            catch (Exception)
            {
                //System.Windows.Forms.MessageBox.Show(ex.ToString());
            }
        }

        internal void Debug(string str)
        {
#if DEBUG
            Right(Level.Debug, str);
#endif
        }

        internal void Error(string str)
        {
            Right(Level.Error, str);
        }

        internal void Info(string str)
        {
            Right(Level.Info, str);
        }

        private void Right(Level level, string str)
        {
            try
            {
                lock (this)
                {
                    if (stream_ == null)
                        Init();
                    if (stream_ == null)
                        return;

                    var timestamp = 
                        string.Format("{0:00}", DateTime.Now.Hour) +
                        ":" + string.Format("{0:00}", DateTime.Now.Minute) +
                        ":" + string.Format("{0:00}", DateTime.Now.Second) +
                        "." + string.Format("{0000}", DateTime.Now.Millisecond) +
                        " " + level.ToString() + " ";

                    System.Diagnostics.Debug.Write(timestamp);
                    System.Diagnostics.Debug.WriteLine(str);

                    stream_.Write(timestamp);
                    stream_.WriteLine(str);

                    if (flush || level == Level.Error)
                        stream_.Flush();
                }
            }
            catch (Exception)
            {
                if (showExc)
                {
                    //System.Windows.Forms.MessageBox.Show(ex.Message);
                    showExc = false;
                }
            }
        }

        internal void Close()
        {
            if (stream_ == null)
                return;
            try
            {
                stream_.Close();
                stream_ = null;
            }
            catch (Exception)
            {
            }
        }

        internal static void Flush()
        {
            if (Instance.stream_ == null)
                return;
            Instance.stream_.Flush();
        }
    }
}
