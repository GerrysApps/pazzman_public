using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Pazzword_Manager
{
    public class RecoveryKeyDialog : Form
    {
        private readonly string _vaultKey;
        private TextBox txtKey;
        private Label lblFeedback;

        public RecoveryKeyDialog(string vaultKey, bool isFirstTime)
        {
            _vaultKey = vaultKey ?? string.Empty;
            InitializeComponent(isFirstTime);
        }

        private void InitializeComponent(bool isFirstTime)
        {
            Text = isFirstTime ? "Save Your Recovery Key" : "Your Recovery Key";
            Size = new Size(560, 390);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9.5F);

            var lblIntro = new Label
            {
                Left = 20,
                Top = 16,
                Width = 505,
                Height = 96,
                Text = isFirstTime
                    ? "Pazzword Manager generated a strong Recovery Key to encrypt your password database.\r\n\r\n" +
                      "Please export or write down this Recovery Key and keep it somewhere safe. " +
                      "We strongly encourage periodically saving a copy of your .sqlite database file onto a USB thumb drive " +
                      "(kept separately from this key) so you can always recover your passwords on a new PC."
                    : "This 32-character Recovery Key encrypts your password database.\r\n\r\n" +
                      "Keep a copy of this key in a safe place, and periodically back up your .sqlite database file to a USB thumb drive " +
                      "(stored separately from this key). On a new PC or if you forget your login password, paste this Recovery Key to unlock your database."
            };

            var lblKeyTitle = new Label
            {
                Left = 20,
                Top = 120,
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Text = "Recovery Key:"
            };

            txtKey = new TextBox
            {
                Left = 20,
                Top = 144,
                Width = 505,
                ReadOnly = true,
                Font = new Font("Consolas", 12F, FontStyle.Bold),
                Text = _vaultKey,
                BackColor = Color.WhiteSmoke
            };

            lblFeedback = new Label
            {
                Left = 20,
                Top = 180,
                Width = 505,
                Height = 24,
                ForeColor = Color.DarkGreen,
                Text = string.Empty
            };

            var btnCopy = new Button
            {
                Left = 20,
                Top = 216,
                Width = 120,
                Height = 34,
                Text = "Copy Key"
            };
            btnCopy.Click += BtnCopy_Click;

            var btnExport = new Button
            {
                Left = 152,
                Top = 216,
                Width = 160,
                Height = 34,
                Text = "Export to File...",
                BackColor = Color.LightGreen
            };
            btnExport.Click += BtnExport_Click;

            var btnClose = new Button
            {
                Left = 415,
                Top = 216,
                Width = 110,
                Height = 34,
                Text = "Close",
                DialogResult = DialogResult.OK
            };
            btnClose.Click += (s, e) => Close();

            var lblNote = new Label
            {
                Left = 20,
                Top = 262,
                Width = 505,
                Height = 32,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5F),
                Text = "Tip: You can view or export this Recovery Key anytime later using the \"Recovery Key\" button (with EZ Mode unchecked)."
            };

            AcceptButton = btnClose;
            CancelButton = btnClose;

            Controls.AddRange(new Control[]
            {
                lblIntro,
                lblKeyTitle,
                txtKey,
                lblFeedback,
                btnCopy,
                btnExport,
                btnClose,
                lblNote
            });
        }

        private void BtnCopy_Click(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(_vaultKey);
                lblFeedback.ForeColor = Color.DarkGreen;
                lblFeedback.Text = "Recovery Key copied to clipboard.";
            }
            catch (Exception ex)
            {
                lblFeedback.ForeColor = Color.Firebrick;
                lblFeedback.Text = "Could not copy to clipboard: " + ex.Message;
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Export Pazzword Manager Recovery Key";
                sfd.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
                sfd.FileName = "pazzword_recovery_key.txt";
                sfd.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

                if (sfd.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    string content =
                        "Pazzword Manager Recovery Key\r\n" +
                        "=============================\r\n\r\n" +
                        "Recovery Key: " + _vaultKey + "\r\n\r\n" +
                        "IMPORTANT:\r\n" +
                        "1. Keep this Recovery Key in a safe place (or print it and delete this file).\r\n" +
                        "2. Periodically save a backup copy of your .sqlite database file on a USB thumb drive\r\n" +
                        "   (ideally stored separately from this Recovery Key).\r\n" +
                        "3. If you move to a new PC or forget your login password, paste this Recovery Key into\r\n" +
                        "   the password box to unlock your database and choose a new login password.\r\n";

                    File.WriteAllText(sfd.FileName, content);
                    lblFeedback.ForeColor = Color.DarkGreen;
                    lblFeedback.Text = "Saved Recovery Key to " + Path.GetFileName(sfd.FileName);
                }
                catch (Exception ex)
                {
                    lblFeedback.ForeColor = Color.Firebrick;
                    lblFeedback.Text = "Export failed: " + ex.Message;
                }
            }
        }

        public static string PromptForNewLocalPassword(IWin32Window owner, string promptText)
        {
            using (var form = new Form())
            {
                form.Text = "Set Login Password";
                form.Size = new Size(440, 210);
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ShowInTaskbar = false;
                form.Font = new Font("Segoe UI", 9.5F);

                var lbl = new Label
                {
                    Left = 18,
                    Top = 16,
                    Width = 390,
                    Height = 46,
                    Text = promptText
                };

                var txtPass = new TextBox
                {
                    Left = 18,
                    Top = 70,
                    Width = 390,
                    PasswordChar = '*'
                };

                var lblErr = new Label
                {
                    Left = 18,
                    Top = 100,
                    Width = 390,
                    Height = 20,
                    ForeColor = Color.Firebrick
                };

                var btnOk = new Button
                {
                    Left = 228,
                    Top = 128,
                    Width = 85,
                    Height = 30,
                    Text = "Save"
                };

                var btnCancel = new Button
                {
                    Left = 323,
                    Top = 128,
                    Width = 85,
                    Height = 30,
                    Text = "Cancel",
                    DialogResult = DialogResult.Cancel
                };

                string chosen = null;
                btnOk.Click += (s, e) =>
                {
                    if (string.IsNullOrEmpty(txtPass.Text) || txtPass.Text.Length < 4)
                    {
                        lblErr.Text = "Please enter at least 4 characters.";
                        return;
                    }
                    chosen = txtPass.Text;
                    form.DialogResult = DialogResult.OK;
                    form.Close();
                };

                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;
                form.Controls.AddRange(new Control[] { lbl, txtPass, lblErr, btnOk, btnCancel });

                return form.ShowDialog(owner) == DialogResult.OK ? chosen : null;
            }
        }

        public static bool VerifyLoginPassword(IWin32Window owner, string wrappedVaultKey, string expectedVaultKey)
        {
            if (string.IsNullOrEmpty(wrappedVaultKey) || string.IsNullOrEmpty(expectedVaultKey))
                return false;

            using (var form = new Form())
            {
                form.Text = "Confirm Login Password";
                form.Size = new Size(440, 210);
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ShowInTaskbar = false;
                form.Font = new Font("Segoe UI", 9.5F);

                var lbl = new Label
                {
                    Left = 18,
                    Top = 16,
                    Width = 390,
                    Height = 46,
                    Text = "Enter your Pazzword Manager login password to view your Recovery Key:"
                };

                var txtPass = new TextBox
                {
                    Left = 18,
                    Top = 70,
                    Width = 390,
                    PasswordChar = '*'
                };

                var lblErr = new Label
                {
                    Left = 18,
                    Top = 100,
                    Width = 390,
                    Height = 20,
                    ForeColor = Color.Firebrick
                };

                var btnOk = new Button
                {
                    Left = 228,
                    Top = 128,
                    Width = 85,
                    Height = 30,
                    Text = "OK"
                };

                var btnCancel = new Button
                {
                    Left = 323,
                    Top = 128,
                    Width = 85,
                    Height = 30,
                    Text = "Cancel",
                    DialogResult = DialogResult.Cancel
                };

                btnOk.Click += (s, e) =>
                {
                    string entered = txtPass.Text;
                    if (string.IsNullOrEmpty(entered))
                    {
                        lblErr.Text = "Please enter your login password.";
                        txtPass.Focus();
                        return;
                    }

                    lblErr.Text = string.Empty;
                    form.UseWaitCursor = true;
                    txtPass.Enabled = false;
                    btnOk.Enabled = false;
                    btnCancel.Enabled = false;
                    form.Refresh();

                    bool verified = false;
                    try
                    {
                        if (VaultKeyHelper.TryUnwrapVaultKey(wrappedVaultKey, entered, out string unwrapped))
                        {
                            verified = string.Equals(unwrapped, expectedVaultKey, StringComparison.Ordinal);
                        }
                    }
                    finally
                    {
                        form.UseWaitCursor = false;
                    }

                    if (verified)
                    {
                        txtPass.Text = string.Empty;
                        form.DialogResult = DialogResult.OK;
                        form.Close();
                        return;
                    }

                    txtPass.Enabled = true;
                    btnOk.Enabled = true;
                    btnCancel.Enabled = true;
                    lblErr.Text = "Incorrect login password. Please try again.";
                    txtPass.SelectAll();
                    txtPass.Focus();
                };

                form.Shown += (s, e) => txtPass.Focus();
                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;
                form.Controls.AddRange(new Control[] { lbl, txtPass, lblErr, btnOk, btnCancel });

                return form.ShowDialog(owner) == DialogResult.OK;
            }
        }

        public static List<PasswordBean> PromptForRecoveryKeyAndDecrypt(
            IWin32Window owner,
            string fileName,
            Func<string, List<PasswordBean>> decryptFunc,
            string promptText = null,
            string okButtonText = "Import")
        {
            if (decryptFunc == null)
                return null;

            using (var form = new Form())
            {
                form.Text = "Enter Recovery Key";
                form.Size = new Size(460, 235);
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ShowInTaskbar = false;
                form.Font = new Font("Segoe UI", 9.5F);

                var lbl = new Label
                {
                    Left = 18,
                    Top = 16,
                    Width = 410,
                    Height = 44,
                    Text = string.IsNullOrWhiteSpace(promptText)
                        ? $"Enter the Recovery Key to decrypt \"{fileName}\":"
                        : promptText
                };

                var txtKey = new TextBox
                {
                    Left = 18,
                    Top = 66,
                    Width = 410,
                    Font = new Font("Consolas", 10F),
                    PasswordChar = '*'
                };

                var chkShow = new CheckBox
                {
                    Left = 18,
                    Top = 96,
                    AutoSize = true,
                    Text = "Show Recovery Key"
                };
                chkShow.CheckedChanged += (s, e) =>
                {
                    txtKey.PasswordChar = chkShow.Checked ? '\0' : '*';
                };

                var lblErr = new Label
                {
                    Left = 18,
                    Top = 122,
                    Width = 410,
                    Height = 22,
                    ForeColor = Color.Firebrick
                };

                var btnOk = new Button
                {
                    Left = 248,
                    Top = 152,
                    Width = 85,
                    Height = 30,
                    Text = string.IsNullOrWhiteSpace(okButtonText) ? "Import" : okButtonText
                };

                var btnCancel = new Button
                {
                    Left = 343,
                    Top = 152,
                    Width = 85,
                    Height = 30,
                    Text = "Cancel",
                    DialogResult = DialogResult.Cancel
                };

                List<PasswordBean> decryptedResult = null;
                btnOk.Click += (s, e) =>
                {
                    string entered = txtKey.Text;
                    if (string.IsNullOrWhiteSpace(entered))
                    {
                        lblErr.Text = "Please enter the Recovery Key.";
                        txtKey.Focus();
                        return;
                    }

                    lblErr.Text = string.Empty;
                    form.UseWaitCursor = true;
                    txtKey.Enabled = false;
                    chkShow.Enabled = false;
                    btnOk.Enabled = false;
                    btnCancel.Enabled = false;
                    form.Refresh();

                    try
                    {
                        decryptedResult = decryptFunc(entered);
                    }
                    finally
                    {
                        form.UseWaitCursor = false;
                    }

                    if (decryptedResult != null)
                    {
                        txtKey.Text = string.Empty;
                        form.DialogResult = DialogResult.OK;
                        form.Close();
                        return;
                    }

                    txtKey.Enabled = true;
                    chkShow.Enabled = true;
                    btnOk.Enabled = true;
                    btnCancel.Enabled = true;
                    lblErr.Text = "Decryption failed. Check the Recovery Key and try again.";
                    txtKey.SelectAll();
                    txtKey.Focus();
                };

                form.Shown += (s, e) => txtKey.Focus();
                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;
                form.Controls.AddRange(new Control[] { lbl, txtKey, chkShow, lblErr, btnOk, btnCancel });

                return form.ShowDialog(owner) == DialogResult.OK ? decryptedResult : null;
            }
        }
    }
}
