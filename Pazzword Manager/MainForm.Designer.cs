
namespace Pazzword_Manager
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            decodeBtn = new System.Windows.Forms.Button();
            dataGridView = new System.Windows.Forms.DataGridView();
            WebIcon = new System.Windows.Forms.DataGridViewImageColumn();
            name = new System.Windows.Forms.DataGridViewTextBoxColumn();
            Http = new System.Windows.Forms.DataGridViewTextBoxColumn();
            Username = new System.Windows.Forms.DataGridViewTextBoxColumn();
            Password = new System.Windows.Forms.DataGridViewTextBoxColumn();
            Group = new System.Windows.Forms.DataGridViewTextBoxColumn();
            Notes = new System.Windows.Forms.DataGridViewTextBoxColumn();
            Datum = new System.Windows.Forms.DataGridViewTextBoxColumn();
            masterPasswordTxt = new System.Windows.Forms.TextBox();
            statusLabel = new System.Windows.Forms.Label();
            masterPassword = new System.Windows.Forms.Label();
            helpBtn = new System.Windows.Forms.Button();
            flowLayoutPanel1 = new System.Windows.Forms.FlowLayoutPanel();
            menuStrip = new System.Windows.Forms.MenuStrip();
            fileToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            newToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            openToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            toolStripSeparator = new System.Windows.Forms.ToolStripSeparator();
            saveToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            saveAsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            printToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            printPreviewToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            toolStripSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            exitToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            undoToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            redoToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            toolStripSeparator3 = new System.Windows.Forms.ToolStripSeparator();
            cutToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copyToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            pasteToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            toolStripSeparator4 = new System.Windows.Forms.ToolStripSeparator();
            selectAllToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            toolsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            customizeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            optionsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            helpToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            contentsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            indexToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            searchToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            toolStripSeparator5 = new System.Windows.Forms.ToolStripSeparator();
            aboutToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editCheckBox = new System.Windows.Forms.CheckBox();
            generateBtn = new System.Windows.Forms.Button();
            privacyCheckbox = new System.Windows.Forms.CheckBox();
            panelLowerRight = new System.Windows.Forms.Panel();
            simpleCheckbox = new System.Windows.Forms.CheckBox();
            columnsBtn = new System.Windows.Forms.Button();
            toolsBtn = new System.Windows.Forms.Button();
            panelLowerLeft = new System.Windows.Forms.Panel();
            clearSearchButton = new System.Windows.Forms.Button();
            searchTextbox = new System.Windows.Forms.TextBox();
            filterLabel = new System.Windows.Forms.Label();
            toolTip1 = new System.Windows.Forms.ToolTip(components);
            panel3 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)dataGridView).BeginInit();
            flowLayoutPanel1.SuspendLayout();
            menuStrip.SuspendLayout();
            panelLowerRight.SuspendLayout();
            panelLowerLeft.SuspendLayout();
            panel3.SuspendLayout();
            SuspendLayout();
            // 
            // decodeBtn
            // 
            decodeBtn.Anchor = System.Windows.Forms.AnchorStyles.Left;
            decodeBtn.BackColor = System.Drawing.SystemColors.GradientActiveCaption;
            decodeBtn.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            decodeBtn.Location = new System.Drawing.Point(252, 3);
            decodeBtn.Name = "decodeBtn";
            decodeBtn.Size = new System.Drawing.Size(87, 28);
            decodeBtn.TabIndex = 2;
            decodeBtn.Text = "Enter";
            toolTip1.SetToolTip(decodeBtn, "Specify your master password used to encrypt and decrypt your data");
            decodeBtn.UseVisualStyleBackColor = false;
            decodeBtn.Click += DecodeBtnClick;
            // 
            // dataGridView
            // 
            dataGridView.AllowUserToResizeRows = false;
            dataGridView.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            dataGridView.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.AllCells;
            dataGridView.AutoSizeRowsMode = System.Windows.Forms.DataGridViewAutoSizeRowsMode.AllCells;
            dataGridView.BackgroundColor = System.Drawing.Color.PapayaWhip;
            dataGridView.CausesValidation = false;
            dataGridView.ClipboardCopyMode = System.Windows.Forms.DataGridViewClipboardCopyMode.EnableWithoutHeaderText;
            dataGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { WebIcon, name, Http, Username, Password, Group, Notes, Datum });
            dataGridView.EditMode = System.Windows.Forms.DataGridViewEditMode.EditOnEnter;
            dataGridView.GridColor = System.Drawing.Color.WhiteSmoke;
            dataGridView.Location = new System.Drawing.Point(10, 44);
            dataGridView.Name = "dataGridView";
            dataGridView.RowHeadersWidth = 45;
            dataGridView.ShowCellToolTips = false;
            dataGridView.ShowEditingIcon = false;
            dataGridView.ShowRowErrors = false;
            dataGridView.Size = new System.Drawing.Size(962, 138);
            dataGridView.TabIndex = 5;
            dataGridView.Sorted += DataGridViewSorted;
            // 
            // WebIcon
            // 
            WebIcon.HeaderText = "";
            WebIcon.MinimumWidth = 6;
            WebIcon.Name = "WebIcon";
            WebIcon.ReadOnly = true;
            WebIcon.Width = 21;
            // 
            // name
            // 
            name.DataPropertyName = "name";
            name.HeaderText = "Name";
            name.MinimumWidth = 99;
            name.Name = "name";
            name.Width = 99;
            // 
            // Http
            // 
            Http.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            Http.DataPropertyName = "uri";
            Http.HeaderText = "Web Address";
            Http.MaxInputLength = 1024;
            Http.MinimumWidth = 99;
            Http.Name = "Http";
            // 
            // Username
            // 
            Username.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            Username.DataPropertyName = "username";
            Username.HeaderText = "Username";
            Username.MaxInputLength = 1024;
            Username.MinimumWidth = 99;
            Username.Name = "Username";
            // 
            // Password
            // 
            Password.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            Password.DataPropertyName = "password";
            Password.HeaderText = "Password";
            Password.MaxInputLength = 1024;
            Password.MinimumWidth = 99;
            Password.Name = "Password";
            // 
            // Group
            // 
            Group.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            Group.DataPropertyName = "group";
            Group.HeaderText = "Group";
            Group.MinimumWidth = 99;
            Group.Name = "Group";
            // 
            // Notes
            // 
            Notes.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            Notes.DataPropertyName = "notes";
            Notes.HeaderText = "Notes";
            Notes.MinimumWidth = 129;
            Notes.Name = "Notes";
            // 
            // Datum
            // 
            Datum.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            Datum.DataPropertyName = "dats";
            Datum.HeaderText = "Date";
            Datum.MinimumWidth = 119;
            Datum.Name = "Datum";
            Datum.ReadOnly = true;
            // 
            // masterPasswordTxt
            // 
            masterPasswordTxt.Anchor = System.Windows.Forms.AnchorStyles.Left;
            masterPasswordTxt.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            masterPasswordTxt.Font = new System.Drawing.Font("Segoe UI", 11F);
            masterPasswordTxt.Location = new System.Drawing.Point(103, 3);
            masterPasswordTxt.Name = "masterPasswordTxt";
            masterPasswordTxt.PasswordChar = '*';
            masterPasswordTxt.Size = new System.Drawing.Size(143, 27);
            masterPasswordTxt.TabIndex = 1;
            toolTip1.SetToolTip(masterPasswordTxt, "The only password you need to remember");
            // 
            // statusLabel
            // 
            statusLabel.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            statusLabel.AutoSize = true;
            statusLabel.BackColor = System.Drawing.Color.Transparent;
            statusLabel.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            statusLabel.ForeColor = System.Drawing.SystemColors.InfoText;
            statusLabel.Location = new System.Drawing.Point(421, 6);
            statusLabel.Margin = new System.Windows.Forms.Padding(2, 0, 0, 0);
            statusLabel.Name = "statusLabel";
            statusLabel.Padding = new System.Windows.Forms.Padding(2);
            statusLabel.Size = new System.Drawing.Size(288, 21);
            statusLabel.TabIndex = 14;
            statusLabel.Text = "...                                                                  ";
            statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // masterPassword
            // 
            masterPassword.Anchor = System.Windows.Forms.AnchorStyles.Left;
            masterPassword.AutoSize = true;
            masterPassword.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            masterPassword.Location = new System.Drawing.Point(3, 8);
            masterPassword.Name = "masterPassword";
            masterPassword.Size = new System.Drawing.Size(94, 17);
            masterPassword.TabIndex = 0;
            masterPassword.Text = "PM password:";
            masterPassword.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // helpBtn
            // 
            helpBtn.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            helpBtn.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            helpBtn.Location = new System.Drawing.Point(4, 1);
            helpBtn.Name = "helpBtn";
            helpBtn.Size = new System.Drawing.Size(57, 30);
            helpBtn.TabIndex = 16;
            helpBtn.Text = "Help";
            toolTip1.SetToolTip(helpBtn, "Visit the Pazzword Manager website for friendly advice on how to use the program");
            helpBtn.Click += HelpBtnClick;
            // 
            // flowLayoutPanel1
            // 
            flowLayoutPanel1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            flowLayoutPanel1.BackColor = System.Drawing.Color.Transparent;
            flowLayoutPanel1.Controls.Add(menuStrip);
            flowLayoutPanel1.Controls.Add(masterPassword);
            flowLayoutPanel1.Controls.Add(masterPasswordTxt);
            flowLayoutPanel1.Controls.Add(decodeBtn);
            flowLayoutPanel1.Controls.Add(editCheckBox);
            flowLayoutPanel1.Controls.Add(generateBtn);
            flowLayoutPanel1.Controls.Add(statusLabel);
            flowLayoutPanel1.Location = new System.Drawing.Point(10, 7);
            flowLayoutPanel1.Name = "flowLayoutPanel1";
            flowLayoutPanel1.Size = new System.Drawing.Size(890, 32);
            flowLayoutPanel1.TabIndex = 20;
            flowLayoutPanel1.WrapContents = false;
            // 
            // menuStrip
            // 
            menuStrip.Anchor = System.Windows.Forms.AnchorStyles.Left;
            menuStrip.Dock = System.Windows.Forms.DockStyle.None;
            menuStrip.ImageScalingSize = new System.Drawing.Size(18, 18);
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileToolStripMenuItem, editToolStripMenuItem, toolsToolStripMenuItem, helpToolStripMenuItem });
            menuStrip.Location = new System.Drawing.Point(0, 4);
            menuStrip.Name = "menuStrip";
            menuStrip.Padding = new System.Windows.Forms.Padding(5, 2, 0, 2);
            menuStrip.Size = new System.Drawing.Size(296, 25);
            menuStrip.TabIndex = 21;
            menuStrip.Text = "menuStrip1";
            menuStrip.Visible = false;
            // 
            // fileToolStripMenuItem
            // 
            fileToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { newToolStripMenuItem, openToolStripMenuItem, toolStripSeparator, saveToolStripMenuItem, saveAsToolStripMenuItem, toolStripSeparator1, printToolStripMenuItem, printPreviewToolStripMenuItem, toolStripSeparator2, exitToolStripMenuItem });
            fileToolStripMenuItem.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            fileToolStripMenuItem.Size = new System.Drawing.Size(39, 21);
            fileToolStripMenuItem.Text = "&File";
            // 
            // newToolStripMenuItem
            // 
            newToolStripMenuItem.Image = (System.Drawing.Image)resources.GetObject("newToolStripMenuItem.Image");
            newToolStripMenuItem.ImageTransparentColor = System.Drawing.Color.Magenta;
            newToolStripMenuItem.Name = "newToolStripMenuItem";
            newToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.N;
            newToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            newToolStripMenuItem.Text = "&New";
            // 
            // openToolStripMenuItem
            // 
            openToolStripMenuItem.Image = (System.Drawing.Image)resources.GetObject("openToolStripMenuItem.Image");
            openToolStripMenuItem.ImageTransparentColor = System.Drawing.Color.Magenta;
            openToolStripMenuItem.Name = "openToolStripMenuItem";
            openToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.O;
            openToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            openToolStripMenuItem.Text = "&Open";
            // 
            // toolStripSeparator
            // 
            toolStripSeparator.Name = "toolStripSeparator";
            toolStripSeparator.Size = new System.Drawing.Size(152, 6);
            // 
            // saveToolStripMenuItem
            // 
            saveToolStripMenuItem.Image = (System.Drawing.Image)resources.GetObject("saveToolStripMenuItem.Image");
            saveToolStripMenuItem.ImageTransparentColor = System.Drawing.Color.Magenta;
            saveToolStripMenuItem.Name = "saveToolStripMenuItem";
            saveToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S;
            saveToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            saveToolStripMenuItem.Text = "&Save";
            // 
            // saveAsToolStripMenuItem
            // 
            saveAsToolStripMenuItem.Name = "saveAsToolStripMenuItem";
            saveAsToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            saveAsToolStripMenuItem.Text = "Save &As";
            // 
            // toolStripSeparator1
            // 
            toolStripSeparator1.Name = "toolStripSeparator1";
            toolStripSeparator1.Size = new System.Drawing.Size(152, 6);
            // 
            // printToolStripMenuItem
            // 
            printToolStripMenuItem.Image = (System.Drawing.Image)resources.GetObject("printToolStripMenuItem.Image");
            printToolStripMenuItem.ImageTransparentColor = System.Drawing.Color.Magenta;
            printToolStripMenuItem.Name = "printToolStripMenuItem";
            printToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.P;
            printToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            printToolStripMenuItem.Text = "&Print";
            // 
            // printPreviewToolStripMenuItem
            // 
            printPreviewToolStripMenuItem.Image = (System.Drawing.Image)resources.GetObject("printPreviewToolStripMenuItem.Image");
            printPreviewToolStripMenuItem.ImageTransparentColor = System.Drawing.Color.Magenta;
            printPreviewToolStripMenuItem.Name = "printPreviewToolStripMenuItem";
            printPreviewToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            printPreviewToolStripMenuItem.Text = "Print Pre&view";
            // 
            // toolStripSeparator2
            // 
            toolStripSeparator2.Name = "toolStripSeparator2";
            toolStripSeparator2.Size = new System.Drawing.Size(152, 6);
            // 
            // exitToolStripMenuItem
            // 
            exitToolStripMenuItem.Name = "exitToolStripMenuItem";
            exitToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            exitToolStripMenuItem.Text = "E&xit";
            // 
            // editToolStripMenuItem
            // 
            editToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { undoToolStripMenuItem, redoToolStripMenuItem, toolStripSeparator3, cutToolStripMenuItem, copyToolStripMenuItem, pasteToolStripMenuItem, toolStripSeparator4, selectAllToolStripMenuItem });
            editToolStripMenuItem.Name = "editToolStripMenuItem";
            editToolStripMenuItem.Size = new System.Drawing.Size(39, 21);
            editToolStripMenuItem.Text = "&Edit";
            // 
            // undoToolStripMenuItem
            // 
            undoToolStripMenuItem.Name = "undoToolStripMenuItem";
            undoToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z;
            undoToolStripMenuItem.Size = new System.Drawing.Size(146, 24);
            undoToolStripMenuItem.Text = "&Undo";
            // 
            // redoToolStripMenuItem
            // 
            redoToolStripMenuItem.Name = "redoToolStripMenuItem";
            redoToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Y;
            redoToolStripMenuItem.Size = new System.Drawing.Size(146, 24);
            redoToolStripMenuItem.Text = "&Redo";
            // 
            // toolStripSeparator3
            // 
            toolStripSeparator3.Name = "toolStripSeparator3";
            toolStripSeparator3.Size = new System.Drawing.Size(143, 6);
            // 
            // cutToolStripMenuItem
            // 
            cutToolStripMenuItem.Image = (System.Drawing.Image)resources.GetObject("cutToolStripMenuItem.Image");
            cutToolStripMenuItem.ImageTransparentColor = System.Drawing.Color.Magenta;
            cutToolStripMenuItem.Name = "cutToolStripMenuItem";
            cutToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.X;
            cutToolStripMenuItem.Size = new System.Drawing.Size(146, 24);
            cutToolStripMenuItem.Text = "Cu&t";
            // 
            // copyToolStripMenuItem
            // 
            copyToolStripMenuItem.Image = (System.Drawing.Image)resources.GetObject("copyToolStripMenuItem.Image");
            copyToolStripMenuItem.ImageTransparentColor = System.Drawing.Color.Magenta;
            copyToolStripMenuItem.Name = "copyToolStripMenuItem";
            copyToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.C;
            copyToolStripMenuItem.Size = new System.Drawing.Size(146, 24);
            copyToolStripMenuItem.Text = "&Copy";
            // 
            // pasteToolStripMenuItem
            // 
            pasteToolStripMenuItem.Image = (System.Drawing.Image)resources.GetObject("pasteToolStripMenuItem.Image");
            pasteToolStripMenuItem.ImageTransparentColor = System.Drawing.Color.Magenta;
            pasteToolStripMenuItem.Name = "pasteToolStripMenuItem";
            pasteToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.V;
            pasteToolStripMenuItem.Size = new System.Drawing.Size(146, 24);
            pasteToolStripMenuItem.Text = "&Paste";
            // 
            // toolStripSeparator4
            // 
            toolStripSeparator4.Name = "toolStripSeparator4";
            toolStripSeparator4.Size = new System.Drawing.Size(143, 6);
            // 
            // selectAllToolStripMenuItem
            // 
            selectAllToolStripMenuItem.Name = "selectAllToolStripMenuItem";
            selectAllToolStripMenuItem.Size = new System.Drawing.Size(146, 24);
            selectAllToolStripMenuItem.Text = "Select &All";
            // 
            // toolsToolStripMenuItem
            // 
            toolsToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { customizeToolStripMenuItem, optionsToolStripMenuItem });
            toolsToolStripMenuItem.Name = "toolsToolStripMenuItem";
            toolsToolStripMenuItem.Size = new System.Drawing.Size(47, 21);
            toolsToolStripMenuItem.Text = "&Tools";
            // 
            // customizeToolStripMenuItem
            // 
            customizeToolStripMenuItem.Name = "customizeToolStripMenuItem";
            customizeToolStripMenuItem.Size = new System.Drawing.Size(130, 22);
            customizeToolStripMenuItem.Text = "&Customize";
            // 
            // optionsToolStripMenuItem
            // 
            optionsToolStripMenuItem.Name = "optionsToolStripMenuItem";
            optionsToolStripMenuItem.Size = new System.Drawing.Size(130, 22);
            optionsToolStripMenuItem.Text = "&Options";
            // 
            // helpToolStripMenuItem
            // 
            helpToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { contentsToolStripMenuItem, indexToolStripMenuItem, searchToolStripMenuItem, toolStripSeparator5, aboutToolStripMenuItem });
            helpToolStripMenuItem.Name = "helpToolStripMenuItem";
            helpToolStripMenuItem.Size = new System.Drawing.Size(44, 21);
            helpToolStripMenuItem.Text = "&Help";
            // 
            // contentsToolStripMenuItem
            // 
            contentsToolStripMenuItem.Name = "contentsToolStripMenuItem";
            contentsToolStripMenuItem.Size = new System.Drawing.Size(122, 22);
            contentsToolStripMenuItem.Text = "&Contents";
            // 
            // indexToolStripMenuItem
            // 
            indexToolStripMenuItem.Name = "indexToolStripMenuItem";
            indexToolStripMenuItem.Size = new System.Drawing.Size(122, 22);
            indexToolStripMenuItem.Text = "&Index";
            // 
            // searchToolStripMenuItem
            // 
            searchToolStripMenuItem.Name = "searchToolStripMenuItem";
            searchToolStripMenuItem.Size = new System.Drawing.Size(122, 22);
            searchToolStripMenuItem.Text = "&Search";
            // 
            // toolStripSeparator5
            // 
            toolStripSeparator5.Name = "toolStripSeparator5";
            toolStripSeparator5.Size = new System.Drawing.Size(119, 6);
            // 
            // aboutToolStripMenuItem
            // 
            aboutToolStripMenuItem.Name = "aboutToolStripMenuItem";
            aboutToolStripMenuItem.Size = new System.Drawing.Size(122, 22);
            aboutToolStripMenuItem.Text = "&About...";
            // 
            // editCheckBox
            // 
            editCheckBox.AutoSize = true;
            editCheckBox.Dock = System.Windows.Forms.DockStyle.Left;
            editCheckBox.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            editCheckBox.ForeColor = System.Drawing.SystemColors.Highlight;
            editCheckBox.Location = new System.Drawing.Point(345, 3);
            editCheckBox.Name = "editCheckBox";
            editCheckBox.Size = new System.Drawing.Size(71, 28);
            editCheckBox.TabIndex = 24;
            editCheckBox.Text = "Editing";
            toolTip1.SetToolTip(editCheckBox, "Double-click works while editing the same way as single-click works while in read-only mode");
            editCheckBox.UseVisualStyleBackColor = true;
            // 
            // generateBtn
            // 
            generateBtn.Anchor = System.Windows.Forms.AnchorStyles.Left;
            generateBtn.BackColor = System.Drawing.Color.LightSkyBlue;
            generateBtn.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            generateBtn.Location = new System.Drawing.Point(424, 2);
            generateBtn.Margin = new System.Windows.Forms.Padding(6, 2, 8, 2);
            generateBtn.Name = "generateBtn";
            generateBtn.Size = new System.Drawing.Size(136, 28);
            generateBtn.TabIndex = 25;
            generateBtn.Text = "Generate Password";
            toolTip1.SetToolTip(generateBtn, "Select a row, then click to generate a strong 16-character password and copy it to the clipboard");
            generateBtn.UseVisualStyleBackColor = false;
            generateBtn.Visible = false;
            generateBtn.Click += generateBtn_Click;
            // 
            // privacyCheckbox
            // 
            privacyCheckbox.AutoSize = true;
            privacyCheckbox.Checked = true;
            privacyCheckbox.CheckState = System.Windows.Forms.CheckState.Checked;
            privacyCheckbox.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            privacyCheckbox.ForeColor = System.Drawing.SystemColors.Highlight;
            privacyCheckbox.Location = new System.Drawing.Point(316, 9);
            privacyCheckbox.Margin = new System.Windows.Forms.Padding(3, 0, 3, 0);
            privacyCheckbox.Name = "privacyCheckbox";
            privacyCheckbox.Size = new System.Drawing.Size(71, 21);
            privacyCheckbox.TabIndex = 20;
            privacyCheckbox.Text = "Privacy";
            privacyCheckbox.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            toolTip1.SetToolTip(privacyCheckbox, "Keep your passwords hidden from prying eyes");
            privacyCheckbox.CheckedChanged += privacyCheckboxChanged;
            // 
            // panelLowerRight
            // 
            panelLowerRight.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            panelLowerRight.Controls.Add(columnsBtn);
            panelLowerRight.Controls.Add(toolsBtn);
            panelLowerRight.Controls.Add(simpleCheckbox);
            panelLowerRight.Controls.Add(privacyCheckbox);
            panelLowerRight.Location = new System.Drawing.Point(572, 188);
            panelLowerRight.Name = "panelLowerRight";
            panelLowerRight.Size = new System.Drawing.Size(400, 38);
            panelLowerRight.TabIndex = 21;
            panelLowerRight.Visible = true;
            // 
            // columnsBtn
            // 
            columnsBtn.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            columnsBtn.Location = new System.Drawing.Point(12, 4);
            columnsBtn.Name = "columnsBtn";
            columnsBtn.Size = new System.Drawing.Size(96, 30);
            columnsBtn.TabIndex = 24;
            columnsBtn.Text = "Columns ▾";
            toolTip1.SetToolTip(columnsBtn, "Choose which columns are shown in the table");
            columnsBtn.UseVisualStyleBackColor = true;
            columnsBtn.Visible = false;
            columnsBtn.Click += columnsBtn_Click;
            // 
            // toolsBtn
            // 
            toolsBtn.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            toolsBtn.Location = new System.Drawing.Point(116, 4);
            toolsBtn.Name = "toolsBtn";
            toolsBtn.Size = new System.Drawing.Size(82, 30);
            toolsBtn.TabIndex = 25;
            toolsBtn.Text = "Tools ▾";
            toolTip1.SetToolTip(toolsBtn, "Database Folder, Backup, Import, Export, Resolve Duplicates, Recovery Key, and Change Master Password");
            toolsBtn.UseVisualStyleBackColor = true;
            toolsBtn.Visible = false;
            toolsBtn.Click += toolsBtn_Click;
            // 
            // simpleCheckbox
            // 
            simpleCheckbox.AutoSize = true;
            simpleCheckbox.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            simpleCheckbox.ForeColor = System.Drawing.SystemColors.Highlight;
            simpleCheckbox.Location = new System.Drawing.Point(214, 9);
            simpleCheckbox.Margin = new System.Windows.Forms.Padding(3, 0, 3, 0);
            simpleCheckbox.Name = "simpleCheckbox";
            simpleCheckbox.Size = new System.Drawing.Size(88, 21);
            simpleCheckbox.TabIndex = 26;
            simpleCheckbox.Text = "EZ Mode";
            simpleCheckbox.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            toolTip1.SetToolTip(simpleCheckbox, "Simplify the interface");
            simpleCheckbox.Visible = false;
            simpleCheckbox.CheckedChanged += simpleCheckboxChanged;
            // 
            // panelLowerLeft
            // 
            panelLowerLeft.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            panelLowerLeft.Controls.Add(clearSearchButton);
            panelLowerLeft.Controls.Add(searchTextbox);
            panelLowerLeft.Controls.Add(filterLabel);
            panelLowerLeft.Location = new System.Drawing.Point(10, 188);
            panelLowerLeft.Name = "panelLowerLeft";
            panelLowerLeft.Size = new System.Drawing.Size(220, 38);
            panelLowerLeft.TabIndex = 22;
            panelLowerLeft.Visible = false;
            // 
            // clearSearchButton
            // 
            clearSearchButton.Anchor = System.Windows.Forms.AnchorStyles.None;
            clearSearchButton.BackColor = System.Drawing.Color.Gray;
            clearSearchButton.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            clearSearchButton.Location = new System.Drawing.Point(189, 4);
            clearSearchButton.Name = "clearSearchButton";
            clearSearchButton.Size = new System.Drawing.Size(28, 30);
            clearSearchButton.TabIndex = 20;
            clearSearchButton.Text = "X";
            toolTip1.SetToolTip(clearSearchButton, "Clear the Search field");
            clearSearchButton.UseVisualStyleBackColor = false;
            clearSearchButton.Click += clearSearchButton_Click;
            // 
            // searchTextbox
            // 
            searchTextbox.Anchor = System.Windows.Forms.AnchorStyles.Left;
            searchTextbox.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            searchTextbox.Location = new System.Drawing.Point(63, 7);
            searchTextbox.Name = "searchTextbox";
            searchTextbox.Size = new System.Drawing.Size(122, 25);
            searchTextbox.TabIndex = 16;
            toolTip1.SetToolTip(searchTextbox, "Filter by Name or Web Address, requires at least 2 characters");
            // 
            // filterLabel
            // 
            filterLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            filterLabel.AutoSize = true;
            filterLabel.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            filterLabel.Location = new System.Drawing.Point(3, 10);
            filterLabel.Name = "filterLabel";
            filterLabel.Size = new System.Drawing.Size(52, 17);
            filterLabel.TabIndex = 15;
            filterLabel.Text = "Search:";
            filterLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // panel3
            // 
            panel3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            panel3.Controls.Add(helpBtn);
            panel3.Location = new System.Drawing.Point(908, 7);
            panel3.Name = "panel3";
            panel3.Size = new System.Drawing.Size(65, 32);
            panel3.TabIndex = 23;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(6F, 14F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            BackColor = System.Drawing.Color.MistyRose;
            ClientSize = new System.Drawing.Size(983, 230);
            Controls.Add(panel3);
            Controls.Add(panelLowerLeft);
            Controls.Add(panelLowerRight);
            Controls.Add(flowLayoutPanel1);
            Controls.Add(dataGridView);
            Font = new System.Drawing.Font("Calibri", 9F);
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            KeyPreview = true;
            Location = new System.Drawing.Point(200, 200);
            MainMenuStrip = menuStrip;
            MinimumSize = new System.Drawing.Size(700, 269);
            Name = "MainForm";
            SizeGripStyle = System.Windows.Forms.SizeGripStyle.Show;
            StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            Text = "Pazzword Manager (PM) 20261224";
            Activated += MainForm_Activated;
            FormClosed += MainForm_FormClosed;
            LocationChanged += MainForm_LocationChanged;
            SizeChanged += MainForm_SizeChanged;
            ((System.ComponentModel.ISupportInitialize)dataGridView).EndInit();
            flowLayoutPanel1.ResumeLayout(false);
            flowLayoutPanel1.PerformLayout();
            menuStrip.ResumeLayout(false);
            menuStrip.PerformLayout();
            panelLowerRight.ResumeLayout(false);
            panelLowerRight.PerformLayout();
            panelLowerLeft.ResumeLayout(false);
            panelLowerLeft.PerformLayout();
            panel3.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
        private System.Windows.Forms.Button decodeBtn;
        private System.Windows.Forms.DataGridView dataGridView;
        private System.Windows.Forms.TextBox masterPasswordTxt;
        private System.Windows.Forms.Label statusLabel;
        private System.Windows.Forms.Label masterPassword;
        private System.Windows.Forms.Button helpBtn;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanel1;
        private System.Windows.Forms.Panel panelLowerRight;
        private System.Windows.Forms.Panel panelLowerLeft;
        private System.Windows.Forms.TextBox searchTextbox;
        private System.Windows.Forms.Label filterLabel;
        private System.Windows.Forms.ToolTip toolTip1;
        private System.Windows.Forms.CheckBox privacyCheckbox;
        private System.Windows.Forms.DataGridViewImageColumn WebIcon;
        private System.Windows.Forms.DataGridViewTextBoxColumn name;
        private System.Windows.Forms.DataGridViewTextBoxColumn Http;
        private System.Windows.Forms.DataGridViewTextBoxColumn Username;
        private System.Windows.Forms.DataGridViewTextBoxColumn Password;
        private System.Windows.Forms.DataGridViewTextBoxColumn Notes;
        private System.Windows.Forms.DataGridViewTextBoxColumn Group;
        private System.Windows.Forms.DataGridViewTextBoxColumn Datum;
        private System.Windows.Forms.Panel panel3;
        private System.Windows.Forms.MenuStrip menuStrip;
        private System.Windows.Forms.ToolStripMenuItem fileToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem newToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem openToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator;
        private System.Windows.Forms.ToolStripMenuItem saveToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveAsToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
        private System.Windows.Forms.ToolStripMenuItem printToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem printPreviewToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator2;
        private System.Windows.Forms.ToolStripMenuItem exitToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem editToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem undoToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem redoToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator3;
        private System.Windows.Forms.ToolStripMenuItem cutToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem pasteToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator4;
        private System.Windows.Forms.ToolStripMenuItem selectAllToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem toolsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem customizeToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem optionsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem helpToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem contentsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem indexToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem searchToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator5;
        private System.Windows.Forms.ToolStripMenuItem aboutToolStripMenuItem;
        private System.Windows.Forms.CheckBox editCheckBox;
        private System.Windows.Forms.Button generateBtn;
        private System.Windows.Forms.Button columnsBtn;
        private System.Windows.Forms.Button toolsBtn;
        private System.Windows.Forms.Button clearSearchButton;
        private System.Windows.Forms.CheckBox simpleCheckbox;
    }
}

