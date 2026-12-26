using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;

namespace Pazzword_Manager
{
    public partial class MainForm : Form
    {
        private static bool pbcs = false;
        private const int MinLoginPasswordLength = 4;

        const int MONIKER = 1;
        const int URL = 2;
        const int USERNAME = 3;
        const int PASSWORD = 4;
        const int GROUP = 5;
        const int NOTES = 6;
        const int DATUM = 7;

        const string exportimport = "pazzwords_import_export.csv";

        private PasswordManager _pm = new PasswordManager();
        private PasswordTable _pt = new PasswordTable();

        private const int ClipboardClearDelayMs = 2 * 60 * 1000;
        private const int AutoLoginPauseMs = 600;
        private const int MaxAutoFitColumnWidth = 400;
        // ~20 rows at ~21-22px each plus window chrome fills roughly 50% of a typical screen height
        private const int MinRowsForEzSearch = 20;
        private Timer decryptTimer = new Timer();
        private Timer continueStartupTimer = new Timer();
        private Timer _clipboardClearTimer = new Timer();
        private Timer _backupTimer = new Timer();
        private Timer _autoLoginTimer = new Timer();
        private int _autoLoginVersion = 0;
        private bool _backupNeeded = false;
        private bool _newpassword = false;
        private bool _newnewpassword = false;
        private string _vaultKey = null;
        private string _pendingLoginInput = null;
        private string _preVerifiedVaultKey = null;
        private bool _showRecoveryDialogOnUnlock = false;
        private bool _unlockedViaRecoveryKey = false;

        private SortableBindingList<PasswordBean> beans;
        private Exception beanException = null;
        private string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        private BackgroundWorker _worker = new BackgroundWorker();

        private StatusLabel _status = new StatusLabel();

        private bool _editing = false;
        private bool _guiEnabled = false;
        private long _lastCellMouseDownTick = 0;
        private Point _lastCellMouseDownPos;
        private int _lastCellMouseDownRow = -1;
        private int _lastCellMouseDownCol = -1;
        private int _pendingDoubleClickRow = -1;
        private int _pendingDoubleClickCol = -1;
        private Color bgcolor;
        private string clippassword;
        private string _lastClipboardPassword;
        private ContextMenuStrip columnsMenu;
        private ToolStripMenuItem[] columnMenuItems;
        private bool _syncingColumnMenu = false;
        private ContextMenuStrip toolsMenu;
        private ToolStripMenuItem databaseFolderMenuItem;
        private ToolStripMenuItem backupMenuItem;
        private ToolStripMenuItem importMenuItem;
        private ToolStripMenuItem exportMenuItem;
        private ToolStripMenuItem resolveMenuItem;
        private ToolStripMenuItem recoveryKeyMenuItem;
        private ToolStripMenuItem changeMasterPasswordMenuItem;

        public MainForm()
        {
            InitializeComponent();
            _status.Init(statusLabel);

            // make sure database is ready with new column(s)
            if (SqliteBase.IsDatabaseFolderAvailable(out _))
                new SqliteBase().EnsureColumnExists("passwords", "group", "ALTER TABLE passwords ADD COLUMN `group` VARCHAR"); // group is reserved word
            _pt.Close();

            continueStartupTimer.Interval = 99;
            continueStartupTimer.Tick += new EventHandler(ContinueStartup);

            decryptTimer.Interval = 250;
            decryptTimer.Tick += new EventHandler(LetsDecrypt);

            _clipboardClearTimer.Interval = ClipboardClearDelayMs;
            _clipboardClearTimer.Tick += ClipboardClearTimer_Tick;

            _backupTimer.Interval = 3000;
            _backupTimer.Tick += BackupTimer_Tick;

            _autoLoginTimer.Interval = AutoLoginPauseMs;
            _autoLoginTimer.Tick += AutoLoginTimer_Tick;

            // Keep
            // dataGridView.Columns["Http"].DefaultCellStyle.BackColor = Color.Beige;

            dataGridView.AutoGenerateColumns = false;
            dataGridView.ReadOnly = true;

            this.Shown += MainFormShown;

            var moniker = dataGridView.Columns[1];
            moniker.SortMode = DataGridViewColumnSortMode.Automatic;
            var url = dataGridView.Columns[2];
            url.SortMode = DataGridViewColumnSortMode.Automatic;

            if (x > 0 && y > 0 && x < 5000 && y < 5000)
                this.Location = new Point(x, y);

            InitializeDropdownMenus();

            // NOTE: setup global exception handlers to capture crashes coming from WinForms internal processing
            SetupExceptionHandlers();
        }

        private void InitializeDropdownMenus()
        {
            string[] columnLabels = { "Web Address", "Username", "Password", "Group", "Notes", "Date" };
            columnsMenu = new ContextMenuStrip(components);
            columnsMenu.Font = new Font("Segoe UI", 9.5F);
            columnsMenu.Closing += (s, e) =>
            {
                if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked)
                    e.Cancel = true;
            };

            columnMenuItems = new ToolStripMenuItem[columnLabels.Length];
            for (int i = 0; i < columnLabels.Length; i++)
            {
                var item = new ToolStripMenuItem(columnLabels[i])
                {
                    CheckOnClick = true,
                    Tag = i
                };
                item.CheckedChanged += ColumnMenuItem_CheckedChanged;
                columnMenuItems[i] = item;
                columnsMenu.Items.Add(item);
            }

            toolsMenu = new ContextMenuStrip(components);
            toolsMenu.Font = new Font("Segoe UI", 9.5F);
            toolsMenu.ShowItemToolTips = true;
            toolsMenu.Opening += (s, e) => UpdateToolsMenuItemStates();

            databaseFolderMenuItem = new ToolStripMenuItem("Database Folder...");
            databaseFolderMenuItem.Click += databaseFolderBtn_Click;

            backupMenuItem = new ToolStripMenuItem("Backup...");
            backupMenuItem.Click += backupBtn_Click;

            importMenuItem = new ToolStripMenuItem("Import...");
            importMenuItem.ToolTipText = "Smart Import passwords from a CSV file or a SQLite database (hold Ctrl to browse)";
            importMenuItem.Click += importBtn_Click;

            exportMenuItem = new ToolStripMenuItem("Export...");
            exportMenuItem.ToolTipText = "Export all password data in plain-text CSV format (hold Ctrl to choose folder)";
            exportMenuItem.Click += exportBtn_Click;

            resolveMenuItem = new ToolStripMenuItem("Resolve Duplicates...");
            resolveMenuItem.ToolTipText = "Find and resolve duplicate password records";
            resolveMenuItem.Click += resolveBtn_Click;

            recoveryKeyMenuItem = new ToolStripMenuItem("Recovery Key...");
            recoveryKeyMenuItem.ToolTipText = "View or export your 32-character Recovery Key";
            recoveryKeyMenuItem.Click += recoveryKeyBtn_Click;

            changeMasterPasswordMenuItem = new ToolStripMenuItem("Change Master Password...");
            changeMasterPasswordMenuItem.ToolTipText = "Change your Pazzword Manager login password";
            changeMasterPasswordMenuItem.Click += masterPzChgButtonClick;

            toolsMenu.Items.AddRange(new ToolStripItem[]
            {
                backupMenuItem,
                resolveMenuItem,
                importMenuItem,
                exportMenuItem,
                databaseFolderMenuItem,
                new ToolStripSeparator(),
                recoveryKeyMenuItem,
                changeMasterPasswordMenuItem
            });
            UpdateToolsMenuItemStates();
        }

        private void UpdateToolsMenuItemStates()
        {
            if (databaseFolderMenuItem == null)
                return;

            databaseFolderMenuItem.Enabled = !_worker.IsBusy;
            backupMenuItem.Enabled = _guiEnabled;
            importMenuItem.Enabled = _guiEnabled;
            exportMenuItem.Enabled = _guiEnabled;
            resolveMenuItem.Enabled = _guiEnabled;
            recoveryKeyMenuItem.Enabled = _guiEnabled;
            changeMasterPasswordMenuItem.Enabled = _guiEnabled && !_newpassword && !_newnewpassword;
        }

        private void columnsBtn_Click(object sender, EventArgs e)
        {
            columnsMenu.Show(columnsBtn, new Point(0, 0), ToolStripDropDownDirection.AboveRight);
        }

        private void toolsBtn_Click(object sender, EventArgs e)
        {
            toolsMenu.Show(toolsBtn, new Point(0, 0), ToolStripDropDownDirection.AboveRight);
        }

        private void MainFormShown(object sender, EventArgs e)
        {
            masterPasswordTxt.Select(); // move focus to master password input

            // ------- start gui method registration -----------------------------------------------------------
            dataGridView.SelectionChanged += DataGridViewSelectionChanged;
            dataGridView.CellMouseDown += dataGridViewCellMouseDown;
            dataGridView.CellMouseUp += dataGridViewCellMouseUp;
            dataGridView.CellValueChanged += CellValueChanged;

            // dataGridView.CellEndEdit += CellValueChanged;
            dataGridView.CellFormatting += new DataGridViewCellFormattingEventHandler(dataGridViewCellFormatting); // why is this different???
            dataGridView.UserDeletingRow += UserDeletingRow;
            dataGridView.UserDeletedRow += UserDeletedRow;
            masterPasswordTxt.KeyDown += MasterPassKeyDown;
            masterPasswordTxt.TextChanged += MasterPassTextChanged;
            searchTextbox.KeyUp += SearchTxtKeyUp;
            _worker.DoWork += LoadAndDecrypt;
            _worker.RunWorkerCompleted += LoadingAndDecryptionFinished;
            // -------  end gui method registration -----------------------------------------------------------

            _status.StartTimer();
            continueStartupTimer.Start();
            this.bgcolor = this.BackColor;

            // Remove any legacy stored login password from older versions
            Reggy.DeleteLegacyStoredPassword();

            bool privacy = pbcs ? false : Reggy.GetPrivacy();
            if (!privacy)
                privacyCheckbox.Checked = false;

            bool dbAvailable = SqliteBase.IsDatabaseFolderAvailable(out _);
            bool isFirstTimeSetup = (dbAvailable && _pm.IsEmpty()) || Reggy.GetWrappedVaultKey() == null;

            bool simple = (pbcs || isFirstTimeSetup) ? false : Reggy.GetSimple();
            if (isFirstTimeSetup && Reggy.GetSimple())
                Reggy.SetSimple(false);
            simpleCheckbox.Checked = simple;
            ApplySimpleMode();
            UpdateDatabaseFolderMenuTooltip();
            UpdateBackupButtonTooltip();

            int editmode = Reggy.GetEditMode();

            editCheckBox.CheckedChanged += editCheckBoxCheckedChanged; // register here even though the initial Checked assignment fires the event
            if (editmode == 1 || (dbAvailable && _pm.IsEmpty()))
                this.editCheckBox.Checked = true;
            else
            {
                this.editCheckBox.Checked = false;
                //   this.ShowHideColumn("Http", false);
                //    this.ShowHideColumn("Username", false);
                //    this.ShowHideColumn("Password", false);
                //    this.ShowHideColumn("Datum", false);
            }

            ResetSelectedColumns();
        }
        private void ColumnMenuItem_CheckedChanged(object sender, EventArgs e)
        {
            if (_syncingColumnMenu)
                return;

            if (sender is ToolStripMenuItem item && item.Tag is int index)
            {
                DataGridViewColumn col = dataGridView.Columns[index + 2];
                if (col != null)
                {
                    bool show = item.Checked;
                    bool editing = this.editCheckBox.Checked;
                    col.Visible = show;
                    Reggy.SaveColumnVisible(index, show ? 1 : 0, editing ? 1 : 0);
                    if (show && editing)
                        AutoFitColumn(col);
                }
            }
        }

        private void SearchTxtKeyUp(object notused, KeyEventArgs e)
        {
            if (e != null)
                e.Handled = true;

            var text = searchTextbox.Text.Trim();
            if (text.Length == 0)
            {
                ClearSearchBox(null, null); // show all
            }
            else if (text.Length == 1)
            {
            }
            else
            {
                dataGridView.SuspendLayout();
                Search(text.ToLower());
                dataGridView.ResumeLayout();
            }
            _status.ClearStatus();
        }

        protected void dataGridViewCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dataGridView.Columns[e.ColumnIndex].Index == PASSWORD)
            {
                if (e.Value == null)
                    return;
                DataGridViewRow row = dataGridView.Rows[e.RowIndex];

                DataGridViewCell cell = row.Cells[PASSWORD];
                if (cell.Tag == null)
                    cell.Tag = e.Value;
                if (privacyCheckbox.Checked)
                    e.Value = new string('*', 10);
                e.FormattingApplied = true;
            }
        }

        protected void DecodeBtnClick(object a, EventArgs b)
        {
            _autoLoginTimer.Stop();
            _autoLoginVersion++;

            if (_worker.IsBusy)
                return;

            string entered = masterPasswordTxt.Text;
            if (string.IsNullOrEmpty(entered))
            {
                _status.FlashText("Please enter a password");
                return;
            }

            if (!_newpassword && !_newnewpassword)
            {
                StartUnlock(entered);
            }
            else if (_newpassword)
            {
                string wrapped = Reggy.GetWrappedVaultKey();
                if (VaultKeyHelper.TryUnwrapVaultKey(wrapped, entered, out _))
                {
                    masterPasswordTxt.Text = string.Empty;
                    changeMasterPasswordMenuItem.Enabled = false;
                    _status.NoFlashText("Cool, type your new login password and hit Enter");
                    _newpassword = false;
                    _newnewpassword = true;
                }
                else
                {
                    _status.FlashText("Wrong current password");
                }
            }
            else if (_newnewpassword)
            {
                if (entered.Length < MinLoginPasswordLength)
                {
                    _status.FlashText($"Password must be at least {MinLoginPasswordLength} characters");
                    return;
                }

                _newnewpassword = false;
                Reggy.SaveWrappedVaultKey(VaultKeyHelper.WrapVaultKey(_vaultKey, entered));
                masterPasswordTxt.Text = string.Empty;
                masterPasswordTxt.Enabled = false;
                decodeBtn.Visible = false;
                changeMasterPasswordMenuItem.Enabled = true;
                _status.FlashText("Your login password has been updated");
                enableGui();
            }
        }

        private void StartUnlock(string entered, string preVerifiedVaultKey = null)
        {
            _autoLoginTimer.Stop();
            _autoLoginVersion++;
            _pendingLoginInput = entered;
            _preVerifiedVaultKey = preVerifiedVaultKey;
            _showRecoveryDialogOnUnlock = false;
            _unlockedViaRecoveryKey = false;
            masterPasswordTxt.Enabled = false;
            decodeBtn.Enabled = false;
            _status.NoFlashText("Loading and decrypting...");
            decryptTimer.Start();
        }

        private void MasterPassTextChanged(object sender, EventArgs e)
        {
            _autoLoginTimer.Stop();
            _autoLoginVersion++;

            if (_guiEnabled || _newpassword || _newnewpassword || _worker.IsBusy || !masterPasswordTxt.Enabled)
                return;

            if (masterPasswordTxt.Text.Length >= MinLoginPasswordLength)
                _autoLoginTimer.Start();
        }

        private void AutoLoginTimer_Tick(object sender, EventArgs e)
        {
            _autoLoginTimer.Stop();

            if (_guiEnabled || _newpassword || _newnewpassword || _worker.IsBusy || !masterPasswordTxt.Enabled)
                return;

            string candidate = masterPasswordTxt.Text;
            if (candidate.Length < MinLoginPasswordLength)
                return;

            int version = _autoLoginVersion;

            System.Threading.Tasks.Task.Run(() =>
            {
                bool matched = false;
                string unwrappedKey = null;

                try
                {
                    if (!SqliteBase.IsDatabaseFolderAvailable(out _))
                        return;

                    string wrappedKey = Reggy.GetWrappedVaultKey();
                    if (wrappedKey != null)
                    {
                        if (VaultKeyHelper.TryUnwrapVaultKey(wrappedKey, candidate, out unwrappedKey)
                            && (_pm.IsEmpty() || _pm.GoodMaster(unwrappedKey)))
                        {
                            matched = true;
                        }
                        else if (VaultKeyHelper.LooksLikeVaultKey(candidate) && !_pm.IsEmpty() && _pm.GoodMaster(candidate))
                        {
                            matched = true;
                        }
                    }
                    else if (!_pm.IsEmpty() && candidate.Length >= 5 && _pm.GoodMaster(candidate))
                    {
                        matched = true;
                    }
                }
                catch
                {
                    return;
                }

                if (!matched || IsDisposed || !IsHandleCreated)
                    return;

                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed || version != _autoLoginVersion || _guiEnabled || _newpassword || _newnewpassword || _worker.IsBusy || !masterPasswordTxt.Enabled)
                            return;
                        if (masterPasswordTxt.Text != candidate)
                            return;

                        StartUnlock(candidate, unwrappedKey);
                    }));
                }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
            });
        }
        private void enableGui()
        {
            _guiEnabled = true;
            panelLowerRight.Visible = true;
            simpleCheckbox.Visible = true;

            ApplySimpleMode();

            if (panelLowerLeft.Visible)
                searchTextbox.Select(); // aka focus
        }

        private void ApplySimpleMode()
        {
            bool showAdvanced = !simpleCheckbox.Checked;

            editCheckBox.Visible = showAdvanced;

            if (_guiEnabled)
            {
                bool showMasterLogin = _newpassword || _newnewpassword;
                masterPassword.Visible = showMasterLogin;
                masterPasswordTxt.Visible = showMasterLogin;
                decodeBtn.Visible = showMasterLogin;

                bool showSearch = showAdvanced || (beans != null && beans.Count >= MinRowsForEzSearch);
                if (!showSearch && NotEmpty(searchTextbox.Text))
                    ClearSearchBox(null, null);
                panelLowerLeft.Visible = showSearch;

                columnsBtn.Visible = showAdvanced;
                toolsBtn.Visible = showAdvanced;
            }
            else
            {
                toolsBtn.Visible = false;
            }

            UpdateToolsMenuItemStates();
            UpdateGenerateButtonState();
        }

        private void UpdateGenerateButtonState()
        {
            bool showGenerate = _guiEnabled && !simpleCheckbox.Checked && _editing && !_newpassword && !_newnewpassword;
            generateBtn.Visible = showGenerate;
            generateBtn.Enabled = showGenerate && GetSingleSelectedRow() != null;
        }

        private DataGridViewRow GetSingleSelectedRow()
        {
            if (dataGridView.DataSource == null)
                return null;

            if (dataGridView.SelectedCells.Count > 0)
            {
                int rowIndex = -1;
                foreach (DataGridViewCell cell in dataGridView.SelectedCells)
                {
                    if (cell.RowIndex < 0)
                        continue;
                    if (rowIndex == -1)
                        rowIndex = cell.RowIndex;
                    else if (rowIndex != cell.RowIndex)
                        return null;
                }
                if (rowIndex >= 0 && rowIndex < dataGridView.Rows.Count && dataGridView.Rows[rowIndex].Visible)
                    return dataGridView.Rows[rowIndex];
            }

            if (dataGridView.SelectedRows.Count == 1 && dataGridView.SelectedRows[0].Visible)
                return dataGridView.SelectedRows[0];

            if (dataGridView.CurrentRow != null && dataGridView.CurrentRow.Index >= 0 && dataGridView.CurrentRow.Visible)
                return dataGridView.CurrentRow;

            return null;
        }

        private void LoadAndDecrypt(object sender, DoWorkEventArgs e)
        {
            try
            {
                System.Threading.Thread.Sleep(0);

                string entered = _pendingLoginInput;
                _pendingLoginInput = null;
                string preVerifiedKey = _preVerifiedVaultKey;
                _preVerifiedVaultKey = null;

                if (!SqliteBase.IsDatabaseFolderAvailable(out string missingFolder))
                    throw new Exception($"Database folder unavailable: {missingFolder}");

                new SqliteBase().EnsureColumnExists("passwords", "group", "ALTER TABLE passwords ADD COLUMN `group` VARCHAR");

                if (!string.IsNullOrEmpty(preVerifiedKey))
                {
                    _vaultKey = preVerifiedKey;
                    beans = RemoveDuplicatesAndTrack(_pm.Load(_vaultKey));
                    return;
                }

                string wrappedKey = Reggy.GetWrappedVaultKey();
                bool isEmpty = _pm.IsEmpty();

                if (wrappedKey != null)
                {
                    // Normal returning user: unwrap the 32-char vault key with their login password
                    if (VaultKeyHelper.TryUnwrapVaultKey(wrappedKey, entered, out string unwrappedKey))
                    {
                        _vaultKey = unwrappedKey;
                        beans = RemoveDuplicatesAndTrack(_pm.Load(_vaultKey));
                        return;
                    }

                    // Fallback: did the user paste their 32-char Recovery Key directly (e.g. forgot login password)?
                    if (!isEmpty && entered.Length >= 5 && _pm.GoodMaster(entered))
                    {
                        _vaultKey = entered;
                        beans = RemoveDuplicatesAndTrack(_pm.Load(_vaultKey));
                        _unlockedViaRecoveryKey = true;
                        return;
                    }

                    throw new Exception("Wrong password");
                }

                if (isEmpty)
                {
                    // First-time setup: generate strong 32-char vault key and wrap with user's chosen password
                    if (entered.Length < MinLoginPasswordLength)
                        throw new Exception($"Password must be at least {MinLoginPasswordLength} characters");

                    string newVaultKey = VaultKeyHelper.GenerateVaultKey();
                    string newWrapped = VaultKeyHelper.WrapVaultKey(newVaultKey, entered);
                    Reggy.SaveWrappedVaultKey(newWrapped);

                    _vaultKey = newVaultKey;
                    beans = _pm.Load(_vaultKey);
                    _showRecoveryDialogOnUnlock = true;
                    return;
                }

                // Non-empty DB with no wrapped key in Registry:
                // either a new PC recovering with a 32-char Recovery Key, or an existing user upgrading from an older version.
                var loaded = _pm.Load(entered);

                if (VaultKeyHelper.LooksLikeVaultKey(entered))
                {
                    // User pasted their 32-char Recovery Key on a new PC
                    _vaultKey = entered;
                    beans = RemoveDuplicatesAndTrack(loaded);
                    _unlockedViaRecoveryKey = true;
                }
                else
                {
                    // Existing user upgrading: back up first, generate a strong 32-char Vault Key, re-encrypt once, and wrap with their password
                    _pm.BackUp();
                    string newVaultKey = VaultKeyHelper.GenerateVaultKey();
                    _pm.Encode(newVaultKey, _pm.Load(entered));
                    Reggy.SaveWrappedVaultKey(VaultKeyHelper.WrapVaultKey(newVaultKey, entered));
                    _backupNeeded = true;

                    _vaultKey = newVaultKey;
                    beans = RemoveDuplicatesAndTrack(_pm.Load(_vaultKey));
                    _showRecoveryDialogOnUnlock = true;
                }
            }
            catch (Exception ex)
            {
                beanException = ex;
            }
        }

        private void LoadingAndDecryptionFinished(object sender, RunWorkerCompletedEventArgs e)
        {
            if (beanException != null)
            {
                string errMsg = beanException.Message;
                beanException = null;
                masterPasswordTxt.Enabled = true;
                decodeBtn.Enabled = true;

                if (!SqliteBase.IsDatabaseFolderAvailable(out string missingFolder))
                {
                    PromptForMissingDatabaseFolder(missingFolder);
                }
                else
                {
                    _status.Text(errMsg);
                    masterPasswordTxt.SelectAll();
                    masterPasswordTxt.Focus();
                }
                return;
            }

            try
            {
                _pt.Close();
                _pt = new PasswordTable();
                _pt.Close();

                if (beans != null && beans.Count > 0)
                {
                    string decryptedMsg = !simpleCheckbox.Checked && string.IsNullOrWhiteSpace(Reggy.GetBackupFolder())
                        ? "Data successfully decrypted — use Tools > Backup to set auto-backup folder"
                        : "Data successfully decrypted";
                    _status.FlashText(decryptedMsg);
                }

                if (beans == null || beans.Count == 0)
                {
                    panelLowerRight.Visible = true;
                    _status.ClearStatus();
                }

                dataGridView.DataSource = beans;
                ApplyColumnSizing();

                masterPasswordTxt.Text = string.Empty;
                masterPasswordTxt.Enabled = false;
                decodeBtn.Enabled = true;
                decodeBtn.Visible = false;
            }
            catch (Exception ex)
            {
                _status.Text(ex.Message);
            }

            enableGui();
            RunStartupBackupCheck();

            if (_showRecoveryDialogOnUnlock)
            {
                _showRecoveryDialogOnUnlock = false;
                using (var dlg = new RecoveryKeyDialog(_vaultKey, isFirstTime: true))
                {
                    dlg.ShowDialog(this);
                }
            }
            else if (_unlockedViaRecoveryKey)
            {
                _unlockedViaRecoveryKey = false;
                string newPass = RecoveryKeyDialog.PromptForNewLocalPassword(
                    this,
                    "Vault unlocked with your Recovery Key!\r\nChoose a login password to protect Pazzword Manager on this PC:");
                if (newPass != null)
                {
                    Reggy.SaveWrappedVaultKey(VaultKeyHelper.WrapVaultKey(_vaultKey, newPass));
                    _status.FlashText("New login password saved");
                }
            }
        }

        protected void Encode(string oldpassword, string newpassword)
        {
            try
            {
                SortableBindingList<PasswordBean> beans = _pm.Load(oldpassword);
                _pm.Encode(newpassword, beans);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void ResetCellDoubleClickTracking()
        {
            _lastCellMouseDownTick = 0;
            _lastCellMouseDownRow = -1;
            _lastCellMouseDownCol = -1;
            _pendingDoubleClickRow = -1;
            _pendingDoubleClickCol = -1;
        }

        private Point GetCellClickGridPoint(int rowIndex, int columnIndex, Point cellRelativeLocation)
        {
            Rectangle cellRect = dataGridView.GetCellDisplayRectangle(columnIndex, rowIndex, cutOverflow: false);
            return new Point(cellRect.X + cellRelativeLocation.X, cellRect.Y + cellRelativeLocation.Y);
        }

        // DataGridView forwards mouse events from its EditingControl/EditingPanel into CellMouseDown/CellMouseUp,
        // so handling double-clicks through this single pipeline avoids firing twice and still works across edit entry.
        private void dataGridViewCellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (!_editing || e.Button != MouseButtons.Left || e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                ResetCellDoubleClickTracking();
                return;
            }

            _pendingDoubleClickRow = -1;
            _pendingDoubleClickCol = -1;

            long now = Environment.TickCount64;
            Point gridPos = GetCellClickGridPoint(e.RowIndex, e.ColumnIndex, e.Location);
            bool isDoubleClick = _lastCellMouseDownTick != 0
                && e.RowIndex == _lastCellMouseDownRow
                && e.ColumnIndex == _lastCellMouseDownCol
                && (now - _lastCellMouseDownTick) <= SystemInformation.DoubleClickTime
                && Math.Abs(gridPos.X - _lastCellMouseDownPos.X) <= SystemInformation.DoubleClickSize.Width
                && Math.Abs(gridPos.Y - _lastCellMouseDownPos.Y) <= SystemInformation.DoubleClickSize.Height;

            if (isDoubleClick)
            {
                _lastCellMouseDownTick = 0;
                _lastCellMouseDownRow = -1;
                _lastCellMouseDownCol = -1;

                if (IsActionableColumn(e.ColumnIndex))
                {
                    _pendingDoubleClickRow = e.RowIndex;
                    _pendingDoubleClickCol = e.ColumnIndex;
                }
                return;
            }

            _lastCellMouseDownTick = now;
            _lastCellMouseDownPos = gridPos;
            _lastCellMouseDownRow = e.RowIndex;
            _lastCellMouseDownCol = e.ColumnIndex;
        }

        private void dataGridViewCellMouseUp(object sender, DataGridViewCellMouseEventArgs e)
        {
            int row = _pendingDoubleClickRow;
            int col = _pendingDoubleClickCol;
            _pendingDoubleClickRow = -1;
            _pendingDoubleClickCol = -1;

            if (!_editing || e.Button != MouseButtons.Left || row < 0 || col < 0)
                return;

            if (e.RowIndex != row || e.ColumnIndex != col)
                return;

            if (!dataGridView.IsCurrentCellDirty && !CanPerformCellAction(row, col))
                return;

            BeginInvoke((Action)(() =>
            {
                if (IsDisposed || !_editing)
                    return;

                TriggerEditingDoubleClick(row, col);
            }));
        }

        private void TriggerEditingDoubleClick(int rowIndex, int columnIndex)
        {
            if (dataGridView.IsCurrentCellInEditMode)
            {
                if (dataGridView.IsCurrentCellDirty)
                    dataGridView.EndEdit();
                else
                    dataGridView.CancelEdit();
            }

            PerformCellAction(rowIndex, columnIndex);
        }

        protected void CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                Debug.WriteLine("cell value changed");
                var grid = (DataGridView)sender;
                var ri = e.RowIndex;
                var ci = e.ColumnIndex;
                if (ri >= 0 && ri < grid.Rows.Count)
                {
                    var row = grid.Rows[ri];
                    var bean = row.DataBoundItem as PasswordBean;
                    if (bean == null)
                        return;
                    if (ci == USERNAME || ci == PASSWORD)
                    {
                        bean.TouchDate();
                        grid.InvalidateCell(DATUM, ri);
                    }
                    SaveBean(bean);
                }
            }
            catch (Exception ex)
            {
                LogException(ex);
                MessageBox.Show("Error saving cell: " + ex.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveBean(PasswordBean bean)
        {
            bean.dirty = true;
            string uencrypted = null;
            string pencrypted = null;
            string nencrypted = null;

            // just put a blank for username if there isn't one
            if (string.IsNullOrEmpty(bean.username))
                bean.username = " ";

            if (bean.username != null)
                uencrypted = _pm.Encrypt(_vaultKey, bean.username.Trim());
            if (bean.password != null)
                pencrypted = _pm.Encrypt(_vaultKey, bean.password);
            if (bean.notes != null)
                nencrypted = _pm.Encrypt(_vaultKey, bean.notes);

            if (bean.rowid < 0)
            {
                bean.rowid = _pt.Insert(bean, uencrypted, pencrypted, nencrypted);
                _pt.Close();
                ApplySimpleMode();
            }
            else
            {
                _pt.Update(bean, uencrypted, pencrypted, nencrypted);
                _pt.Close();
            }
            ScheduleAutoBackup();
        }

        protected void UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            DataGridViewRow row = e.Row;
            var obj = row.DataBoundItem;
            if (obj == null)
                return;
            var bean = obj as PasswordBean;
            if (bean.rowid < 0)
                return;
            _pt.Delete(bean.rowid);
            _pt.Close();
            ScheduleAutoBackup();

            if (NotEmpty(searchTextbox.Text))
                SearchTxtKeyUp(null, null);
        }

        protected void UserDeletedRow(object sender, DataGridViewRowEventArgs e)
        {
            ApplySimpleMode();
        }

        private bool NotEmpty(string text)
        {
            return !(text == null || text.Trim() == "");
        }

        // Keep
        private DataGridViewCell getCell(object sender)
        {
            var grid = (DataGridView)sender;
            var cells = grid.SelectedCells;
            if (cells.Count != 1)
                return null;
            var cell = cells[0];
            if (cell.RowIndex < 0 || cell.ColumnIndex < 0)
                return null; // clicked the header column, do nothing
            return cell;
        }

        private void dataGridViewCurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (dataGridView.IsCurrentCellDirty)
                dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private static bool IsActionableColumn(int columnIndex)
        {
            return columnIndex == MONIKER
                || columnIndex == URL
                || columnIndex == USERNAME
                || columnIndex == PASSWORD;
        }

        private static string NormalizeLaunchUrl(string uri)
        {
            if (string.IsNullOrEmpty(uri))
                return null;

            var url = uri;
            var web = url.Contains("http://") || url.Contains("https://");
            var drive = url.Contains("\\"); // e.g. c:\Windows
            var minimumLength = "n.tv".Length;
            if (!web && !drive && url.Length > minimumLength)
                url = "https://" + url;

            return (url.Contains("//") || drive) ? url : null;
        }

        private bool CanPerformCellAction(int rowIndex, int columnIndex)
        {
            if (rowIndex < 0 || rowIndex >= dataGridView.Rows.Count || columnIndex < 0)
                return false;

            var row = dataGridView.Rows[rowIndex];
            if (row.IsNewRow)
                return false;

            var bean = row.DataBoundItem as PasswordBean;
            if (bean == null)
                return false;

            if (columnIndex == MONIKER || columnIndex == URL)
                return NormalizeLaunchUrl(bean.uri) != null;
            if (columnIndex == USERNAME)
                return NotEmpty(bean.username);
            if (columnIndex == PASSWORD)
                return NotEmpty(bean.password);

            return false;
        }

        protected void DataGridViewSelectionChanged(object sender, EventArgs e)
        {
            UpdateGenerateButtonState();

            if (_editing)
                return;

            var grid = (DataGridView)sender;
            var cells = grid.SelectedCells;
            if (cells.Count != 1)
                return;
            var cell = cells[0];
            if (cell.RowIndex < 0 || cell.ColumnIndex < 0)
                return; // clicked the header column, do nothing

            PerformCellAction(cell.RowIndex, cell.ColumnIndex);
        }

        private void PerformCellAction(int rowIndex, int columnIndex)
        {
            if (rowIndex < 0 || rowIndex >= dataGridView.Rows.Count || columnIndex < 0)
                return;

            var row = dataGridView.Rows[rowIndex];
            if (row.IsNewRow)
                return;

            var bean = row.DataBoundItem as PasswordBean;
            if (bean == null)
                return;

            System.Diagnostics.Debug.WriteLine("cell action " + rowIndex + " " + columnIndex);

            if (columnIndex == MONIKER || columnIndex == URL)
            {
                clippassword = null;
                var url = NormalizeLaunchUrl(bean.uri);
                if (url != null)
                {
                    // Copy url & username; password is excluded from clipboard history and copied on return
                    Clipboard.SetText(url);
                    if (NotEmpty(bean.username))
                        Clipboard.SetText(bean.username);
                    clippassword = bean.password;
                    _status.FlashText("Launching " + bean.uri, true);
                    LaunchSite(url);
                    if (NotEmpty(bean.username))
                        _status.FlashText("Username copied to the clipboard", true);
                }
            }
            else if (columnIndex == USERNAME)
            {
                clippassword = null;
                if (NotEmpty(bean.username))
                {
                    _status.FlashText("Username copied to the clipboard");
                    Clipboard.SetText(bean.username);
                }
            }
            else if (columnIndex == PASSWORD)
            {
                clippassword = null;
                if (NotEmpty(bean.password))
                {
                    if (CopyPasswordToClipboard(bean.password))
                        _status.FlashText("Password copied to the clipboard");
                }
            }
        }

        private void Message(string text, string header, bool error = true)
        {
            _status.FlashText(text, error);
            MessageBox.Show(text, header);
        }

        private void LetsDecrypt(Object myObject, EventArgs myEventArgs)
        {
            decryptTimer.Stop();
            _worker.RunWorkerAsync();
        }

        private void ContinueStartup(Object myObject, EventArgs myEventArgs)
        {
            continueStartupTimer.Stop();
            if (!SqliteBase.IsDatabaseFolderAvailable(out string missingFolder))
            {
                PromptForMissingDatabaseFolder(missingFolder);
                return;
            }
            bool hasWrapped = Reggy.GetWrappedVaultKey() != null;
            if (_pm.IsEmpty() && !hasWrapped)
                _status.FlashText("Choose your login password and press Enter");
            else if (!hasWrapped)
                _status.FlashText("Enter your password (or Recovery Key) and hit Enter");
            else
                _status.FlashText("Enter your login password and hit Enter");
        }

        private void PromptForMissingDatabaseFolder(string missingFolder)
        {
            string displayPath = SqliteBase.NormalizeFolderPath(missingFolder);
            _status.NoFlashText($"Database folder unavailable: {displayPath}");

            DialogResult dr = MessageBox.Show(
                this,
                $"The configured database folder is unavailable:\n\n{displayPath}\n\n" +
                "Would you like to choose another database folder now?\n" +
                "(Choose No if you just need to reconnect the drive first.)",
                "Database Folder Unavailable",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (dr == DialogResult.Yes)
                databaseFolderBtn_Click(null, EventArgs.Empty);
        }

        void LaunchSite(string site)
        {
            try
            {
                System.Diagnostics.Process.Start("explorer.exe", site);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, $"Snap! Failed to open {site}");
            }
        }

        private void MasterPassKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                DecodeBtnClick(null, null);
                e.Handled = true;
            }
        }

        protected void clearSearchButton_Click(object sender, EventArgs e)
        {
            ClearSearchBox(null, null);
            searchTextbox.Focus();
        }

        /*
        private void FilterTxtKeyUp(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            var text = filterTxt.Text;
            // if (text.Length == 1) return;
            if (text.Length == 0)
                ClearSearchBox(null, null); // show all
            else
            {
                dataGridView.SuspendLayout();
                ShowHide(text.ToLower());
                dataGridView.ResumeLayout();
            }
            _status.ClearStatus();
        }
        */

        private void ResetFilter()
        {
            dataGridView.SuspendLayout();

            CurrencyManager currencyManager = (CurrencyManager)BindingContext[dataGridView.DataSource];
            currencyManager.SuspendBinding();
            for (int i = 0; i < dataGridView.RowCount; i++)
            {
                DataGridViewRow row = dataGridView.Rows[i];
                row.Visible = true;
            }
            currencyManager.ResumeBinding();
            dataGridView.ResumeLayout();

            _status.ClearStatus();
        }

        // Clear link
        private void ClearSearchBox(object sender, EventArgs e)
        {
            searchTextbox.Text = string.Empty;
            ResetFilter();
        }

        bool _startup = true;
        private void editCheckBoxCheckedChanged(object sender, EventArgs e)
        {
            ResetCellDoubleClickTracking();
            bool check = (sender as CheckBox).Checked;
            if (check)
            {
                _editing = true;
                this.BackColor = Color.LightGreen;
                dataGridView.ReadOnly = false;

                if (!_startup)
                    _status.NoFlashText("Table is now editable. Use right-mouse button for copy/paste");
                _startup = false;

                //                this.ShowHideColumn("Http", true);
                //                this.ShowHideColumn("Username", true);
                //                this.ShowHideColumn("Password", true);
                //this.ShowHideColumn("Group", true); // mar 24
                this.ShowHideColumn("Datum", true);
            }
            else
            {
                _editing = false;
                this.BackColor = this.bgcolor;
                dataGridView.ReadOnly = true;
                _status.FlashText("Table is now read-only");
                //                this.ShowHideColumn("Http", false);
                //                this.ShowHideColumn("Username", false);
                //                this.ShowHideColumn("Password", false);
                //this.ShowHideColumn("Group", true);
                //                this.ShowHideColumn("Datum", false);
            }
            Reggy.SetEditMode(check ? 1 : 0);
            ResetSelectedColumns();
            ApplyColumnSizing();
            UpdateGenerateButtonState();
        }

        private void ApplyColumnSizing()
        {
            dataGridView.SuspendLayout();
            try
            {
                if (_editing)
                {
                    dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                    foreach (DataGridViewColumn col in dataGridView.Columns)
                    {
                        col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                        col.Resizable = DataGridViewTriState.True;
                    }

                    dataGridView.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
                    foreach (DataGridViewColumn col in dataGridView.Columns)
                    {
                        if (col.Visible && col.Width > MaxAutoFitColumnWidth)
                            col.Width = MaxAutoFitColumnWidth;
                    }
                }
                else
                {
                    foreach (DataGridViewColumn col in dataGridView.Columns)
                    {
                        col.AutoSizeMode = col.Index >= 2
                            ? DataGridViewAutoSizeColumnMode.Fill
                            : DataGridViewAutoSizeColumnMode.NotSet;
                    }
                    dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                    dataGridView.AutoResizeColumns();
                }
            }
            finally
            {
                dataGridView.ResumeLayout();
            }
        }

        private void AutoFitColumn(DataGridViewColumn col)
        {
            if (col == null || !col.Visible || !_editing)
                return;

            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            col.Resizable = DataGridViewTriState.True;
            dataGridView.AutoResizeColumn(col.Index, DataGridViewAutoSizeColumnMode.AllCells);
            if (col.Width > MaxAutoFitColumnWidth)
                col.Width = MaxAutoFitColumnWidth;
        }

        private void ResetSelectedColumns()
        {
            bool editmode = Reggy.GetEditMode() == 1;
            _syncingColumnMenu = true;
            try
            {
                // grid column starts at 2, menu items at 0
                for (int i = 0; i < columnMenuItems.Length; i++)
                {
                    DataGridViewColumn col = dataGridView.Columns[i + 2];
                    bool visible = Reggy.GetColumnVisible(i, editmode ? 1 : 0);
                    col.Visible = visible;
                    columnMenuItems[i].Checked = visible;
                }
            }
            finally
            {
                _syncingColumnMenu = false;
            }
        }

        // Filter visible rows by search tokens
        private void Search(string search)
        {
            CurrencyManager currencyManager = (CurrencyManager)BindingContext[dataGridView.DataSource];
            currencyManager.SuspendBinding();

            search = search.ToLower();
            var searchtokens = search.Split(' ');

            for (int i = 0; i < dataGridView.RowCount; i++)
            {
                DataGridViewRow row = dataGridView.Rows[i];
                DataGridViewCell cell1 = row.Cells[MONIKER];
                DataGridViewCell cell2 = row.Cells[URL];

                var name = cell1.Value != null ? cell1.Value.ToString().ToLower() : string.Empty;
                var url = cell2.Value != null ? cell2.Value.ToString().ToLower() : string.Empty;

                // oct 14
                var visible = row.IsNewRow || Found(searchtokens, name, url);
                if (row.Visible != visible)
                    row.Visible = visible; // super, super slow
            }
            currencyManager.ResumeBinding();
        }

        private bool Found(string[] tokens, string name, string url)
        {
            // ALL tokens must be found
            foreach (var token in tokens)
                if (name.IndexOf(token) == -1 && url.IndexOf(token) == -1)
                    return false;
            return true;
        }

        void ShowHideColumn(string column, bool visible)
        {
            DataGridViewColumn httpColumn = dataGridView.Columns[column];
            if (httpColumn != null)
                httpColumn.Visible = visible;
        }

        protected void generateBtn_Click(object sender, EventArgs e)
        {
            if (!_guiEnabled || !_editing || string.IsNullOrEmpty(_vaultKey) || beans == null)
                return;

            try
            {
                dataGridView.EndEdit();

                DataGridViewRow row = GetSingleSelectedRow();
                if (row == null)
                {
                    _status.FlashText("Select a single row first, then click Generate Password", true);
                    return;
                }

                string generated = _pm.GeneratePassword(16);

                if (row.IsNewRow || row.DataBoundItem == null)
                {
                    if (dataGridView.IsCurrentCellInEditMode)
                        dataGridView.CancelEdit();
                    dataGridView.EndEdit();
                    dataGridView.CurrentCell = null;
                    var cm = (CurrencyManager)BindingContext[dataGridView.DataSource];
                    cm.CancelCurrentEdit();

                    var newBean = new PasswordBean { password = generated };
                    bool allowAdd = dataGridView.AllowUserToAddRows;
                    dataGridView.AllowUserToAddRows = false;
                    try
                    {
                        beans.Add(newBean);
                    }
                    finally
                    {
                        dataGridView.AllowUserToAddRows = allowAdd;
                    }

                    SaveBean(newBean);

                    int newIndex = beans.IndexOf(newBean);
                    if (newIndex >= 0 && newIndex < dataGridView.Rows.Count)
                    {
                        dataGridView.ClearSelection();
                        dataGridView.CurrentCell = dataGridView.Rows[newIndex].Cells[MONIKER];
                        dataGridView.Rows[newIndex].Cells[PASSWORD].Tag = generated;
                        dataGridView.InvalidateRow(newIndex);
                    }

                    if (!privacyCheckbox.Checked)
                        AutoFitColumn(dataGridView.Columns[PASSWORD]);

                    bool copiedNew = CopyPasswordToClipboard(generated);
                    _status.FlashText(copiedNew
                        ? "Generated strong password for new row and copied to clipboard"
                        : "Generated strong password for new row");
                    return;
                }

                var bean = row.DataBoundItem as PasswordBean;
                if (bean == null)
                    return;

                bool hadPrevious = !string.IsNullOrWhiteSpace(bean.password);
                if (hadPrevious)
                {
                    string prevEntry = "Previous: " + bean.password;
                    bean.notes = string.IsNullOrWhiteSpace(bean.notes)
                        ? prevEntry
                        : bean.notes.TrimEnd() + "; " + prevEntry;
                }

                bean.password = generated;
                bean.TouchDate();
                row.Cells[PASSWORD].Tag = generated;
                SaveBean(bean);

                int beanIndex = beans.IndexOf(bean);
                if (beanIndex >= 0)
                    beans.ResetItem(beanIndex);
                if (dataGridView.IsCurrentCellInEditMode)
                    dataGridView.RefreshEdit();
                dataGridView.InvalidateRow(row.Index);

                if (!privacyCheckbox.Checked)
                    AutoFitColumn(dataGridView.Columns[PASSWORD]);
                if (hadPrevious)
                    AutoFitColumn(dataGridView.Columns[NOTES]);

                bool copied = CopyPasswordToClipboard(generated);
                string rowLabel = !string.IsNullOrWhiteSpace(bean.name) ? $" for {bean.name.Trim()}" : "";
                string prevNote = hadPrevious ? " (previous saved in Notes)" : "";
                string clipText = copied ? " and copied to clipboard" : "";
                _status.FlashText($"Generated strong password{rowLabel}{clipText}{prevNote}");
            }
            catch (Exception ex)
            {
                LogException(ex);
                MessageBox.Show("Error generating password: " + ex.Message, "Generate Password Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected void privacyCheckboxChanged(object sender, EventArgs e)
        {
            bool check = (sender as CheckBox).Checked;
            if (check)
                masterPasswordTxt.PasswordChar = '*';
            else
                masterPasswordTxt.PasswordChar = '\0';
            Reggy.SetPrivacy(check);

            dataGridView.Refresh();
            if (_editing)
                AutoFitColumn(dataGridView.Columns[PASSWORD]);
        }

        protected void simpleCheckboxChanged(object sender, EventArgs e)
        {
            bool check = (sender as CheckBox).Checked;
            Reggy.SetSimple(check);
            ApplySimpleMode();
        }

        protected void HelpBtnClick(object sender, EventArgs e)
        {
            _status.ClearStatus();
            LaunchSite("https://gerryha.medium.com/pazzword-manager-help-3b5ef8e9828b");
        }

        protected void recoveryKeyBtn_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_vaultKey))
                return;

            string wrapped = Reggy.GetWrappedVaultKey();
            if (string.IsNullOrEmpty(wrapped))
            {
                MessageBox.Show(
                    this,
                    "No login password is set on this PC yet.\n\nUse Tools > Change Master Password to set a login password first.",
                    "Login Password Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (!RecoveryKeyDialog.VerifyLoginPassword(this, wrapped, _vaultKey))
                return;

            using (var dlg = new RecoveryKeyDialog(_vaultKey, isFirstTime: false))
            {
                dlg.ShowDialog(this);
            }
        }

        protected void exportBtn_Click(object sender, EventArgs e)
        {
            dataGridView.EndEdit();
            SortableBindingList<PasswordBean> beans = (SortableBindingList<PasswordBean>)dataGridView.DataSource;
            string targetFolder = desktopPath;
            bool isCustomFolder = false;

            if ((Control.ModifierKeys & Keys.Control) == Keys.Control)
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Select the folder to export to";
                    fbd.SelectedPath = desktopPath;
                    if (fbd.ShowDialog() == DialogResult.OK)
                    {
                        targetFolder = fbd.SelectedPath;
                        isCustomFolder = true;
                    }
                    else
                    {
                        return;
                    }
                }
            }

            string filepath = Path.Combine(targetFolder, exportimport);

            var ie = new ImportExport();
            if (ie.Export(filepath, beans))
            {
                string header = "WARNING! Unencrypted passwords saved...";
                string locationText = isCustomFolder ? $"the folder \"{targetFolder}\"" : "your Desktop";
                string text = "Passwords saved to the file \"" + exportimport + "\" in " + locationText;
                _status.FlashText(text);
                string because = $"\n\nIf you intend to edit the file click the Help button for instructions.";
                MessageBox.Show(text + $". {because}", header);
                // System.Diagnostics.Process.Start("explorer.exe", targetFolder);
            }
            else
                MessageBox.Show(ie.Error, "Export failed");

        }

        protected void importBtn_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_vaultKey))
                return;

            dataGridView.EndEdit();

            string filepath = Path.Combine(desktopPath, exportimport);
            bool ctrlHeld = (Control.ModifierKeys & Keys.Control) == Keys.Control;

            if (ctrlHeld || !File.Exists(filepath))
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Title = "Select a CSV or SQLite file to import";
                    ofd.Filter = "Import files (*.csv;*.sqlite;*.sqlite.*)|*.csv;*.sqlite;*.sqlite.*|CSV files (*.csv)|*.csv|SQLite databases (*.sqlite;*.sqlite.*)|*.sqlite;*.sqlite.*|All files (*.*)|*.*";
                    ofd.InitialDirectory = desktopPath;
                    ofd.CheckFileExists = true;

                    if (ofd.ShowDialog(this) != DialogResult.OK)
                        return;

                    filepath = ofd.FileName;
                }
            }

            var ie = new ImportExport();
            IEnumerable<PasswordBean> externalData;
            string fileName = Path.GetFileName(filepath);

            if (ImportExport.IsSqliteFile(filepath))
            {
                List<PasswordBean> encryptedRows = ie.ReadEncryptedSqlite(filepath);
                if (encryptedRows == null)
                {
                    Message("Failed to read SQLite file \"" + fileName + "\". Error is: " + ie.Error, "Oops", true);
                    return;
                }

                if (encryptedRows.Count == 0)
                {
                    externalData = encryptedRows;
                }
                else
                {
                    List<PasswordBean> decryptedRows = RecoveryKeyDialog.PromptForRecoveryKeyAndDecrypt(
                        this,
                        fileName,
                        key => ie.TryDecryptRecords(encryptedRows, key, out var rows) ? rows : null);

                    if (decryptedRows == null)
                        return;

                    externalData = decryptedRows;
                }
            }
            else
            {
                externalData = ie.Import(filepath);
                if (externalData == null)
                {
                    Message("Failed to import file \"" + fileName + "\". Maybe you messed it up? Error is: " + ie.Error, "Oops", true);
                    return;
                }
            }

            SortableBindingList<PasswordBean> existing = (SortableBindingList<PasswordBean>)dataGridView.DataSource ?? beans ?? new SortableBindingList<PasswordBean>();
            var result = _pm.ImportAndResolve(this, existing, externalData, _vaultKey, showPasswordsInitially: !privacyCheckbox.Checked);

            if (result.Cancelled)
            {
                _status.FlashText("Import cancelled — no changes were made");
                return;
            }

            if (result.FailedCount > 0)
            {
                string reasons = string.Join("; ", result.Errors);
                Message(reasons, "There were some problems importing your data");
            }

            if (result.HasChanges)
            {
                RefreshGridAfterMerge(result.Beans);
                _status.FlashText("Import complete: " + FormatMergeSummary(result));
            }
            else if (result.ImportedTotal == 0)
            {
                string msg = "No new password data imported";
                _status.FlashText(msg);
                Message("Nothing was imported. File appears to be empty.", msg, false);
            }
            else if (result.DialogShown)
            {
                _status.FlashText("Import complete — kept existing records");
            }
            else
            {
                string msg = "No new password data imported";
                _status.FlashText(msg);
                Message("No changes, all the password data is already in the current database.", msg, false);
            }
        }

        private void RefreshGridAfterMerge(SortableBindingList<PasswordBean> updatedBeans)
        {
            beans = updatedBeans;
            dataGridView.DataSource = null;
            dataGridView.DataSource = beans;
            if (NotEmpty(searchTextbox.Text))
                SearchTxtKeyUp(null, null);
            ApplyColumnSizing();
            ApplySimpleMode();
            ScheduleAutoBackup();
        }

        private static string FormatMergeSummary(PasswordManager.MergeResult result)
        {
            var parts = new List<string>();
            if (result.AddedCount > 0)
                parts.Add($"{result.AddedCount} added");
            if (result.UpdatedCount > 0)
                parts.Add($"{result.UpdatedCount} merged");
            if (result.RemovedExistingCount > 0)
                parts.Add($"{result.RemovedExistingCount} duplicate{(result.RemovedExistingCount == 1 ? "" : "s")} removed");
            if (result.ExactDuplicatesRemoved > 0)
                parts.Add($"{result.ExactDuplicatesRemoved} exact duplicate{(result.ExactDuplicatesRemoved == 1 ? "" : "s")} cleaned up");

            return parts.Count > 0 ? string.Join(", ", parts) : "no changes";
        }

        protected void databaseFolderBtn_Click(object sender, EventArgs e)
        {
            if (_worker.IsBusy)
                return;

            if (_guiEnabled)
                dataGridView.EndEdit();

            string currentFolder = SqliteBase.FindWorkingFolder();
            string currentDbPath = SqliteBase.GetDatabaseFilePath(currentFolder);
            string defaultLocalFolder = SqliteBase.GetDefaultLocalFolder();
            string displayCurrent = SqliteBase.NormalizeFolderPath(currentFolder);

            string selectedFolder;
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description =
                    "Select a folder for your primary database (PazzwordSafe.sqlite).\n" +
                    "If the folder has no database, your current database will be moved there.\n" +
                    "If one already exists, your rows will be merged into it.\n" +
                    $"Current: {displayCurrent}";
                fbd.ShowNewFolderButton = true;
                fbd.SelectedPath = Directory.Exists(currentFolder)
                    ? displayCurrent
                    : SqliteBase.NormalizeFolderPath(defaultLocalFolder);

                if (fbd.ShowDialog(this) != DialogResult.OK)
                    return;

                selectedFolder = fbd.SelectedPath;
            }

            if (SqliteBase.PathsEqual(selectedFolder, currentFolder))
            {
                _status.FlashText("Database is already in that folder");
                return;
            }

            if (!Utility.CanWriteToFolder(selectedFolder))
            {
                MessageBox.Show(
                    this,
                    $"Cannot write to \"{selectedFolder}\".\n\nPlease choose a folder with write permissions.",
                    "Database Folder Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string targetDbPath = SqliteBase.GetDatabaseFilePath(selectedFolder);
            bool targetHasDb = File.Exists(targetDbPath);
            bool currentFolderAvailable = Directory.Exists(currentFolder);
            bool currentDbExists = currentFolderAvailable && File.Exists(currentDbPath);
            bool storeAsDefault = SqliteBase.PathsEqual(selectedFolder, defaultLocalFolder);
            string folderValueToStore = storeAsDefault ? null : selectedFolder;

            if (!targetHasDb)
            {
                MoveOrSwitchToEmptyDatabaseFolder(
                    currentFolder,
                    currentDbPath,
                    currentDbExists,
                    selectedFolder,
                    targetDbPath,
                    folderValueToStore);
            }
            else
            {
                MergeAndSwitchToExistingDatabaseFolder(
                    currentDbExists,
                    selectedFolder,
                    targetDbPath,
                    folderValueToStore);
            }
        }

        private void MoveOrSwitchToEmptyDatabaseFolder(
            string currentFolder,
            string currentDbPath,
            bool currentDbExists,
            string selectedFolder,
            string targetDbPath,
            string folderValueToStore)
        {
            if (!currentDbExists)
            {
                DialogResult dr = MessageBox.Show(
                    this,
                    $"No database was found in \"{selectedFolder}\".\n\nSwitch to this folder and create a new database there?",
                    "Switch Database Folder",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (dr != DialogResult.Yes)
                    return;

                _backupTimer.Stop();
                _pt.Close();
                SqliteBase.ReleaseAllConnections();

                Reggy.SetDatabaseFolder(folderValueToStore);
                new SqliteBase().EnsureColumnExists("passwords", "group", "ALTER TABLE passwords ADD COLUMN `group` VARCHAR");
                _pt = new PasswordTable();
                _pt.Close();

                UpdateDatabaseFolderMenuTooltip();
                UpdateBackupButtonTooltip();
                ApplySimpleMode();
                if (!_guiEnabled)
                {
                    masterPasswordTxt.Text = string.Empty;
                    masterPasswordTxt.Focus();
                }
                _status.FlashText($"Database folder set to {selectedFolder}");
                return;
            }

            DialogResult confirmMove = MessageBox.Show(
                this,
                $"Move your database ({SqliteBase.DefaultDatabaseFileName}) to:\n\n{selectedFolder}\n\n" +
                $"The file in \"{SqliteBase.NormalizeFolderPath(currentFolder)}\" will be removed after moving.",
                "Move Database",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirmMove != DialogResult.Yes)
                return;

            bool hadPendingBackup = _backupNeeded;
            _backupTimer.Stop();
            _pt.Close();
            SqliteBase.ReleaseAllConnections();

            string tempPath = targetDbPath + ".moving.tmp";
            try
            {
                File.Copy(currentDbPath, tempPath, overwrite: true);
                long srcLength = new FileInfo(currentDbPath).Length;
                long dstLength = new FileInfo(tempPath).Length;
                if (srcLength != dstLength)
                    throw new IOException("Copied database size did not match source file.");

                File.Move(tempPath, targetDbPath, overwrite: false);
            }
            catch (Exception ex)
            {
                try
                {
                    if (File.Exists(tempPath))
                        File.Delete(tempPath);
                }
                catch { }

                _pt = new PasswordTable();
                _pt.Close();
                MessageBox.Show(
                    this,
                    $"Could not move the database to \"{selectedFolder}\":\n\n{ex.Message}",
                    "Database Move Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            Reggy.SetDatabaseFolder(folderValueToStore);
            new SqliteBase().EnsureColumnExists("passwords", "group", "ALTER TABLE passwords ADD COLUMN `group` VARCHAR");
            _pt = new PasswordTable();
            _pt.Close();

            string deleteError = null;
            try
            {
                if (File.Exists(currentDbPath))
                    File.Delete(currentDbPath);
            }
            catch (Exception ex)
            {
                deleteError = ex.Message;
            }

            UpdateDatabaseFolderMenuTooltip();
            UpdateBackupButtonTooltip();
            ApplySimpleMode();

            if (hadPendingBackup && _guiEnabled)
                ScheduleAutoBackup();

            if (deleteError != null)
            {
                MessageBox.Show(
                    this,
                    $"The database was copied to \"{selectedFolder}\" and is now active, " +
                    $"but the old file at \"{currentDbPath}\" could not be deleted:\n\n{deleteError}",
                    "Old Database Not Deleted",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            _status.FlashText($"Database moved to {selectedFolder}");
        }

        private void MergeAndSwitchToExistingDatabaseFolder(
            bool currentDbExists,
            string selectedFolder,
            string targetDbPath,
            string folderValueToStore)
        {
            var ie = new ImportExport();
            List<PasswordBean> targetEncryptedRows = ie.ReadEncryptedSqlite(targetDbPath);
            if (targetEncryptedRows == null)
            {
                MessageBox.Show(
                    this,
                    $"\"{targetDbPath}\" could not be read as a Pazzword Manager database:\n\n{ie.Error}",
                    "Database Folder Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!_guiEnabled)
            {
                bool currentHasRows = currentDbExists && !_pm.IsEmpty();
                if (currentHasRows)
                {
                    MessageBox.Show(
                        this,
                        $"\"{selectedFolder}\" already contains a Pazzword Manager database.\n\n" +
                        "Please unlock your current database first so its rows can be merged into that database.",
                        "Unlock Required",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                _backupTimer.Stop();
                _pt.Close();
                SqliteBase.ReleaseAllConnections();

                Reggy.SetDatabaseFolder(folderValueToStore);
                new SqliteBase().EnsureColumnExists("passwords", "group", "ALTER TABLE passwords ADD COLUMN `group` VARCHAR");
                _pt = new PasswordTable();
                _pt.Close();

                UpdateDatabaseFolderMenuTooltip();
                UpdateBackupButtonTooltip();
                ApplySimpleMode();
                masterPasswordTxt.Text = string.Empty;
                masterPasswordTxt.Focus();
                _status.FlashText($"Database folder set to {selectedFolder} — enter your password or Recovery Key to unlock");
                return;
            }

            var currentSource = (SortableBindingList<PasswordBean>)dataGridView.DataSource ?? beans ?? new SortableBindingList<PasswordBean>();
            var rowsToCopy = new List<PasswordBean>();
            foreach (var b in currentSource)
            {
                if (b != null && !b.IsBlank())
                    rowsToCopy.Add(b.Clone());
            }

            List<PasswordBean> targetDecryptedRows;
            string targetVaultKey;
            bool keyChanged = false;

            if (targetEncryptedRows.Count == 0)
            {
                targetDecryptedRows = new List<PasswordBean>();
                targetVaultKey = _vaultKey;
            }
            else if (ie.TryDecryptRecords(targetEncryptedRows, _vaultKey, out targetDecryptedRows, out string sameKey))
            {
                targetVaultKey = sameKey;
            }
            else
            {
                string matchedKey = null;
                targetDecryptedRows = RecoveryKeyDialog.PromptForRecoveryKeyAndDecrypt(
                    this,
                    selectedFolder,
                    key =>
                    {
                        if (ie.TryDecryptRecords(targetEncryptedRows, key, out var rows, out string actualKey))
                        {
                            matchedKey = actualKey;
                            return rows;
                        }
                        return null;
                    },
                    promptText: $"The database in \"{selectedFolder}\" uses a different Recovery Key.\nEnter its Recovery Key to open and merge into it:",
                    okButtonText: "Continue");

                if (targetDecryptedRows == null || string.IsNullOrEmpty(matchedKey))
                {
                    _status.FlashText("Database folder change cancelled");
                    return;
                }

                targetVaultKey = matchedKey;
                keyChanged = true;
            }

            string confirmMsg = rowsToCopy.Count > 0
                ? $"\"{selectedFolder}\" already contains a database ({targetDecryptedRows.Count} record{(targetDecryptedRows.Count == 1 ? "" : "s")}).\n\n" +
                  $"Merge your {rowsToCopy.Count} current record{(rowsToCopy.Count == 1 ? "" : "s")} into it and make it your primary database?"
                : $"Switch to the existing database in:\n\n{selectedFolder}\n\n({targetDecryptedRows.Count} record{(targetDecryptedRows.Count == 1 ? "" : "s")})?";

            if (MessageBox.Show(this, confirmMsg, "Switch Database Folder", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            new SqliteBase(selectedFolder).EnsureColumnExists("passwords", "group", "ALTER TABLE passwords ADD COLUMN `group` VARCHAR");

            PasswordManager.MergeResult mergeResult = null;
            SortableBindingList<PasswordBean> finalBeans;

            if (rowsToCopy.Count > 0)
            {
                mergeResult = _pm.ImportAndResolve(
                    this,
                    new SortableBindingList<PasswordBean>(targetDecryptedRows),
                    rowsToCopy,
                    targetVaultKey,
                    showPasswordsInitially: !privacyCheckbox.Checked,
                    targetDatabaseFolder: selectedFolder);

                if (mergeResult.Cancelled)
                {
                    _status.FlashText("Database folder change cancelled — no changes were made");
                    return;
                }

                if (mergeResult.FailedCount > 0)
                {
                    string reasons = string.Join("; ", mergeResult.Errors);
                    Message(reasons, "There were some problems merging your data");
                }

                finalBeans = mergeResult.Beans;
            }
            else
            {
                finalBeans = new SortableBindingList<PasswordBean>(targetDecryptedRows);
            }

            _backupTimer.Stop();
            _pt.Close();
            SqliteBase.ReleaseAllConnections();

            Reggy.SetDatabaseFolder(folderValueToStore);
            _pt = new PasswordTable();
            _pt.Close();
            _vaultKey = targetVaultKey;

            if (keyChanged)
            {
                string newPass = RecoveryKeyDialog.PromptForNewLocalPassword(
                    this,
                    $"Switched to the database in:\r\n{selectedFolder}\r\n\r\nChoose a login password to protect Pazzword Manager on this PC:");
                if (newPass != null)
                    Reggy.SaveWrappedVaultKey(VaultKeyHelper.WrapVaultKey(_vaultKey, newPass));
                else
                    Reggy.DeleteWrappedVaultKey();
            }

            RefreshGridAfterMerge(finalBeans);
            UpdateDatabaseFolderMenuTooltip();
            UpdateBackupButtonTooltip();

            if (mergeResult != null && mergeResult.HasChanges)
                _status.FlashText($"Switched to {selectedFolder} ({FormatMergeSummary(mergeResult)})");
            else
                _status.FlashText($"Switched to database in {selectedFolder}");
        }

        private void UpdateDatabaseFolderMenuTooltip()
        {
            if (databaseFolderMenuItem == null)
                return;

            string configured = Reggy.GetDatabaseFolder();
            string effective = SqliteBase.NormalizeFolderPath(SqliteBase.FindWorkingFolder());
            if (string.IsNullOrWhiteSpace(configured))
            {
                databaseFolderMenuItem.ToolTipText =
                    $"Choose where {SqliteBase.DefaultDatabaseFileName} is stored\nCurrent (local): {effective}\nClick to move or switch folder";
            }
            else
            {
                databaseFolderMenuItem.ToolTipText =
                    $"Choose where {SqliteBase.DefaultDatabaseFileName} is stored\nCurrent: {effective}\nClick to change location";
            }
        }

        protected void backupBtn_Click(object sender, EventArgs e)
        {
            string currentFolder = Reggy.GetBackupFolder();
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = string.IsNullOrWhiteSpace(currentFolder)
                    ? "Select a folder for automatic daily backups (Mon–Sun)"
                    : $"Select a folder for automatic daily backups (Mon–Sun)\nCurrent: {currentFolder}";
                fbd.ShowNewFolderButton = true;
                fbd.SelectedPath = !string.IsNullOrWhiteSpace(currentFolder) && Directory.Exists(currentFolder)
                    ? currentFolder
                    : desktopPath;

                if (fbd.ShowDialog(this) != DialogResult.OK)
                    return;

                string selectedFolder = fbd.SelectedPath;
                if (_pm.TryBackUp(out string result, selectedFolder))
                {
                    Reggy.SetBackupFolder(selectedFolder);
                    _backupNeeded = false;
                    _backupTimer.Stop();
                    UpdateBackupButtonTooltip();
                    _status.FlashText($"Auto-backup folder set — saved {Path.GetFileName(result)}");
                }
                else
                {
                    MessageBox.Show(
                        this,
                        $"Could not save a backup to \"{selectedFolder}\":\n\n{result}",
                        "Backup Location Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
        }

        private SortableBindingList<PasswordBean> RemoveDuplicatesAndTrack(SortableBindingList<PasswordBean> loaded)
        {
            var resolved = _pm.RemoveExactDuplicates(loaded);
            if (resolved != loaded)
                _backupNeeded = true;
            return resolved;
        }

        private void UpdateBackupButtonTooltip()
        {
            string folder = Reggy.GetBackupFolder();
            if (string.IsNullOrWhiteSpace(folder))
            {
                backupMenuItem.ToolTipText = "Choose a folder for automatic daily backups (Mon–Sun)";
            }
            else
            {
                backupMenuItem.ToolTipText = $"Automatic daily backups (Mon–Sun) saved to:\n{folder}\nClick to change location";
            }
        }

        private void ScheduleAutoBackup()
        {
            _backupNeeded = true;
            _backupTimer.Stop();
            _backupTimer.Start();
        }

        private void BackupTimer_Tick(object sender, EventArgs e)
        {
            _backupTimer.Stop();
            FlushAutoBackup(showErrorInStatus: true);
        }

        private void RunStartupBackupCheck()
        {
            if (_backupNeeded || _pm.IsTodayBackupNeeded())
            {
                _backupNeeded = true;
                FlushAutoBackup(showErrorInStatus: true);
            }
        }

        private void FlushAutoBackup(bool showErrorInStatus)
        {
            if (!_backupNeeded)
                return;

            if (_pm.IsEmpty())
            {
                _backupNeeded = false;
                return;
            }

            if (_pm.TryBackUp(out _))
            {
                _backupNeeded = false;
            }
            else if (showErrorInStatus && !string.IsNullOrWhiteSpace(Reggy.GetBackupFolder()))
            {
                _status.FlashText("Auto-backup failed — check backup folder (Tools > Backup)", true);
            }
        }

        protected void MainForm_Activated(object sender, EventArgs e)
        {
            if (clippassword != null && clippassword.Length > 0)
            {
                string pw = clippassword;
                clippassword = null;
                if (CopyPasswordToClipboard(pw))
                    _status.FlashText("Password copied to the clipboard", true);
            }
        }

        private bool CopyPasswordToClipboard(string password)
        {
            if (string.IsNullOrEmpty(password))
                return false;

            try
            {
                var dataObject = new DataObject();
                dataObject.SetText(password);

                // Exclude password from Windows Clipboard History (Win+V), Cloud Sync, and clipboard monitors
                using (var historyStream = new MemoryStream(BitConverter.GetBytes(0)))
                using (var cloudStream = new MemoryStream(BitConverter.GetBytes(0)))
                using (var monitorStream = new MemoryStream(BitConverter.GetBytes(0)))
                {
                    dataObject.SetData("CanIncludeInClipboardHistory", false, historyStream);
                    dataObject.SetData("CanUploadToCloudClipboard", false, cloudStream);
                    dataObject.SetData("ExcludeClipboardContentFromMonitorProcessing", false, monitorStream);
                    Clipboard.SetDataObject(dataObject, true, 5, 100);
                }

                _lastClipboardPassword = password;
                _clipboardClearTimer.Stop();
                _clipboardClearTimer.Start();
                return true;
            }
            catch (Exception ex)
            {
                LogException(ex);
                _status.FlashText("Could not copy password to the clipboard", true);
                return false;
            }
        }

        private void ClipboardClearTimer_Tick(object sender, EventArgs e)
        {
            if (ClearPasswordFromClipboard())
                _status.FlashText("Password cleared from the clipboard");
        }

        private bool ClearPasswordFromClipboard()
        {
            _clipboardClearTimer.Stop();

            if (string.IsNullOrEmpty(_lastClipboardPassword))
                return false;

            string passwordToClear = _lastClipboardPassword;
            _lastClipboardPassword = null;

            try
            {
                if (Clipboard.ContainsText() && Clipboard.GetText() == passwordToClear)
                {
                    Clipboard.Clear();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Failed to clear password from clipboard: " + ex.Message);
            }

            return false;
        }

        int w = 0;
        int h = 0;
        protected void MainForm_SizeChanged(object sender, EventArgs e)
        {
            Pazzword_Manager.MainForm mf = sender as MainForm;
            if (mf == null)
                return;
            if (mf.Size.Width == 0 || mf.Size.Height == 0)
                return;
            this.w = mf.Size.Width;
            this.h = mf.Size.Height;
        }

        int x = 0;
        int y = 0;
        protected void MainForm_LocationChanged(object sender, EventArgs e)
        {
            Pazzword_Manager.MainForm mf = sender as MainForm;
            if (mf == null || mf.Location.X == 0 || mf.Location.Y == 0)
                return;
            this.x = mf.Location.X;
            this.y = mf.Location.Y;
        }

        protected void MainForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            _autoLoginTimer.Stop();
            _autoLoginTimer.Dispose();
            _backupTimer.Stop();
            _backupTimer.Dispose();
            ClearPasswordFromClipboard();
            _clipboardClearTimer.Dispose();
            Reggy.SaveSizeLocation(w, h, x, y);
            _pt.Close();

            if (_vaultKey != null && (_backupNeeded || _pm.IsTodayBackupNeeded()))
            {
                _backupNeeded = true;
                FlushAutoBackup(showErrorInStatus: false);
            }
        }

        // keep this, shows how to do a manual sort
        private void SortCompare(object sender, DataGridViewSortCompareEventArgs e)
        {
            // Disable sorting if search box is not empty
            if (NotEmpty(searchTextbox.Text))
            {
                e.Handled = true;
                e.SortResult = 0; // Don't sort
                return;
            }

            e.Handled = true;
            e.SortResult = System.String.Compare(e.CellValue1.ToString().ToLower(), e.CellValue2.ToString().ToLower()); // Sort based on the cells in the current column.
        }

        protected void DataGridViewSorted(object sender, EventArgs e)
        {
            ResetCellDoubleClickTracking();
            if (NotEmpty(searchTextbox.Text))
                SearchTxtKeyUp(null, null);
        }

        protected void masterPzChgButtonClick(object sender, EventArgs e)
        {
            bool hasWrapped = Reggy.GetWrappedVaultKey() != null;
            string question = hasWrapped
                ? "Change your Pazzword Manager login password?\n\nFirst you will be asked to enter your current password and then your new password.\n\nSelect No and/or exit the program to not change the password."
                : "Set a Pazzword Manager login password for this PC?";
            DialogResult result = MessageBox.Show(question, "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
            {
                return;
            }

            // 1. turn on privacy
            privacyCheckbox.Checked = true;

            // 2. make them enter current password (or new password directly if none was wrapped yet)
            changeMasterPasswordMenuItem.Enabled = false;
            masterPassword.Visible = true;
            masterPasswordTxt.Visible = true;
            decodeBtn.Visible = true;
            masterPasswordTxt.Text = "";
            masterPasswordTxt.Enabled = true;
            masterPasswordTxt.Focus();

            if (hasWrapped)
            {
                _newpassword = true;
                _status.FlashText("Type your current login password and hit Enter");
            }
            else
            {
                _newnewpassword = true;
                _status.FlashText("Type your new login password and hit Enter");
            }
            UpdateGenerateButtonState();
        }

        /*
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.C))
            {
                // Copy logic here
                Debug.WriteLine("Ctrl+C Pressed"); // Replace with actual copy
                return true;
            }
            if (keyData == (Keys.Control | Keys.V))
            {
                // Paste logic here
                Debug.WriteLine("Ctrl+V Pressed"); //Replace with actual paste
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        */

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // for unknown reasons Ctrl+A already works
            if (keyData == (Keys.Control | Keys.C))
            {
                CopyData();
                return true;
            }
            if (keyData == (Keys.Control | Keys.V))
            {
                PasteData();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void CopyData()
        {
            if (this.ActiveControl is DataGridView)
            {
                DataGridView dgv = (DataGridView)this.ActiveControl;

                // Check if there are any selected cells
                if (dgv.SelectedCells.Count > 0)
                {
                    try
                    {
                        // Use DataGridView's built-in copy method.  This handles multiple formats.
                        Clipboard.SetDataObject(dgv.GetClipboardContent());
                    }
                    catch (System.Runtime.InteropServices.ExternalException)
                    {
                        // Handle clipboard errors (e.g., clipboard is in use by another process)
                        MessageBox.Show("The Clipboard could not be accessed. Please try again.");
                    }
                }
            }
            else if (this.ActiveControl is TextBox)
            {
                TextBox tb = (TextBox)this.ActiveControl;
                if (!string.IsNullOrEmpty(tb.SelectedText))
                {
                    Clipboard.SetText(tb.SelectedText);
                }
            }
            else if (this.ActiveControl is RichTextBox)
            {
                RichTextBox rtb = (RichTextBox)this.ActiveControl;
                if (!string.IsNullOrEmpty(rtb.SelectedText))
                {
                    Clipboard.SetText(rtb.SelectedText);
                }
            }
            // Add more 'else if' blocks for other controls you want to support
        }

        private void PasteData()
        {
            if (this.ActiveControl is DataGridView)
            {
                DataGridView dgv = (DataGridView)this.ActiveControl;

                // Check if the clipboard contains data that can be pasted into a DataGridView
                if (Clipboard.ContainsData(DataFormats.Text) || Clipboard.ContainsData(DataFormats.CommaSeparatedValue))
                {
                    try
                    {
                        // Get the text from the clipboard
                        string clipboardText = Clipboard.GetText();

                        // Paste the text into the selected cells
                        PasteTextToDataGridView(dgv, clipboardText);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Paste error: " + ex.Message);
                    }
                }
            }
            else if (this.ActiveControl is TextBox)
            {
                TextBox tb = (TextBox)this.ActiveControl;
                if (Clipboard.ContainsText())
                {
                    tb.Paste(); // Use the TextBox's built-in Paste method
                }
            }
            else if (this.ActiveControl is RichTextBox)
            {
                RichTextBox rtb = (RichTextBox)this.ActiveControl;
                if (Clipboard.ContainsText())
                {
                    rtb.Paste(); // Use the RichTextBox's built-in Paste method
                }
            }
            // Add more 'else if' blocks for other controls.
        }

        private void PasteTextToDataGridView(DataGridView dgv, string clipboardText)
        {
            try
            {
                // Get the starting cell (top-left of the selection)
                DataGridViewCell startCell = dgv.SelectedCells[0];
                int startRow = startCell.RowIndex;
                int startCol = startCell.ColumnIndex;

                // Split the clipboard text into rows and columns
                string[] rows = clipboardText.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);

                for (int i = 0; i < rows.Length; i++)
                {
                    if (string.IsNullOrEmpty(rows[i]))
                        continue; // skip empty trailing line

                    string[] cols = rows[i].Split('\t'); // Assuming tab-separated values

                    for (int j = 0; j < cols.Length; j++)
                    {
                        // Calculate the target cell's row and column indices
                        int targetRow = startRow + i;
                        int targetCol = startCol + j;

                        // Check if the target cell is within the bounds of the DataGridView
                        if (targetRow < dgv.Rows.Count && targetCol < dgv.Columns.Count)
                        {
                            // Check if the cell is read-only
                            if (!dgv[targetCol, targetRow].ReadOnly)
                            {
                                // Set the cell value
                                dgv[targetCol, targetRow].Value = cols[j];
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogException(ex);
                MessageBox.Show("Paste error: " + ex.Message, "Paste error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        protected void resolveBtn_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_vaultKey))
                return;

            dataGridView.EndEdit();

            if (beans == null || beans.Count == 0)
            {
                _status.FlashText("No data loaded to resolve duplicates");
                return;
            }

            var result = _pm.ResolveDuplicates(this, beans, _vaultKey, showPasswordsInitially: !privacyCheckbox.Checked);
            if (result.Cancelled)
            {
                _status.FlashText("Duplicate resolution cancelled");
                return;
            }

            if (result.FailedCount > 0)
            {
                string reasons = string.Join("; ", result.Errors);
                Message(reasons, "There were some problems resolving duplicates");
            }

            if (result.HasChanges)
            {
                RefreshGridAfterMerge(result.Beans);
                _status.FlashText("Duplicates resolved: " + FormatMergeSummary(result));
            }
            else if (result.DialogShown)
            {
                _status.FlashText("No duplicates removed");
            }
            else
            {
                _status.FlashText("No duplicates found");
            }
        }

        // --- new helper methods for logging global exceptions ----------------
        private void SetupExceptionHandlers()
        {
            try
            {
                Application.ThreadException += (s, e) =>
                {
                    LogException(e.Exception);
                    MessageBox.Show("An unexpected error occurred. See pazzword_error.log on your Desktop.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                };

                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    var ex = e.ExceptionObject as Exception;
                    LogException(ex);
                    // Can't do too much here; notify user
                    try
                    {
                        MessageBox.Show("A fatal error occurred. See pazzword_error.log on your Desktop.", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch { }
                };
            }
            catch { /* best-effort; don't crash during handler installation */ }
        }

        private void LogException(Exception ex)
        {
            try
            {
                if (ex == null) return;
                string log = Path.Combine(desktopPath, "pazzword_error.log");
                var text = DateTime.Now.ToString("o") + " - " + ex.ToString() + Environment.NewLine + "-----------------------" + Environment.NewLine;
                File.AppendAllText(log, text);
                Debug.WriteLine(text);
            }
            catch { }
        }

    } // class
}
