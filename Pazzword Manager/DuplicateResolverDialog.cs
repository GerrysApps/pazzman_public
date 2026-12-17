using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Pazzword_Manager
{
    public partial class DuplicateResolverDialog : Form
    {
        internal sealed class DuplicatePair
        {
            public PasswordBean RecordA { get; }
            public PasswordBean RecordB { get; }
            public string Reason { get; }
            public bool InvolvesImported { get; }
            public bool SameUsername { get; }

            public DuplicatePair(PasswordBean a, PasswordBean b, string reason, bool involvesImported, bool sameUsername)
            {
                RecordA = a;
                RecordB = b;
                Reason = reason;
                InvolvesImported = involvesImported;
                SameUsername = sameUsername;
            }
        }

        private sealed class FieldMergeRow
        {
            public TextBox BoxA { get; }
            public TextBox BoxB { get; }
            public Button BtnCopyToA { get; }
            public Button BtnCopyToB { get; }
            public bool ExactComparison { get; }
            public bool IsCredentialField { get; }

            public FieldMergeRow(TextBox boxA, TextBox boxB, Button btnToA, Button btnToB, bool exactComparison, bool isCredentialField)
            {
                BoxA = boxA;
                BoxB = boxB;
                BtnCopyToA = btnToA;
                BtnCopyToB = btnToB;
                ExactComparison = exactComparison;
                IsCredentialField = isCredentialField;
            }
        }

        private readonly List<PasswordBean> _beans;
        private readonly List<DuplicatePair> _duplicates;
        private readonly HashSet<PasswordBean> _importedBeans;
        private readonly bool _isImportMode;
        private readonly bool _showPasswordsInitially;

        private readonly HashSet<PasswordBean> _beansToRemove = new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<PasswordBean, PasswordBean> _workingCopies = new Dictionary<PasswordBean, PasswordBean>(ReferenceEqualityComparer.Instance);
        private readonly HashSet<PasswordBean> _modifiedBeans = new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);

        private int _currentIndex = 0;
        private int _shownNumber = 0;
        private int _decisionsMade = 0;
        private bool _loadingPair = false;
        private bool _allowClose = false;
        private bool _manualCredEditA = false;
        private bool _manualCredEditB = false;
        private DateTime? _copiedDateA = null;
        private DateTime? _copiedDateB = null;

        // UI controls
        private Label labelStatus;
        private CheckBox chkShowPasswords;
        private Label labelHint;
        private Button btnKeepA, btnKeepB, btnSkip, btnFinish, btnCancel;
        private GroupBox groupA, groupB;
        private TextBox txtAName, txtAUri, txtAUsername, txtAPassword, txtAGroup, txtADats, txtANotes;
        private TextBox txtBName, txtBUri, txtBUsername, txtBPassword, txtBGroup, txtBDats, txtBNotes;
        private List<FieldMergeRow> _mergeRows;
        private ToolTip _toolTip;

        public int DuplicateCount => _duplicates.Count;

        public DuplicateResolverDialog(
            List<PasswordBean> beans,
            HashSet<PasswordBean> importedBeans = null,
            bool isImportMode = false,
            bool showPasswordsInitially = false)
        {
            _beans = beans ?? new List<PasswordBean>();
            _importedBeans = importedBeans ?? new HashSet<PasswordBean>(ReferenceEqualityComparer.Instance);
            _isImportMode = isImportMode;
            _showPasswordsInitially = showPasswordsInitially;
            _duplicates = FindDuplicatePairs(_beans, _importedBeans);

            InitializeComponent();

            if (_duplicates.Count > 0)
            {
                ShowNextActiveDuplicate(startFromCurrent: true);
            }
            else
            {
                this.Load += (s, e) =>
                {
                    _allowClose = true;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                };
            }
        }

        internal static List<DuplicatePair> FindDuplicatePairs(List<PasswordBean> beans, HashSet<PasswordBean> importedBeans = null)
        {
            var pairs = new List<DuplicatePair>();
            if (beans == null || beans.Count < 2)
                return pairs;

            for (int i = 0; i < beans.Count - 1; i++)
            {
                var a = beans[i];
                if (a == null)
                    continue;

                for (int j = i + 1; j < beans.Count; j++)
                {
                    var b = beans[j];
                    if (b == null)
                        continue;

                    string reason = a.GetDuplicateMatchReason(b);
                    if (reason == null)
                        continue;

                    bool aImported = importedBeans != null && importedBeans.Contains(a);
                    bool bImported = importedBeans != null && importedBeans.Contains(b);

                    // Always place Existing on the left (Record A) and Imported on the right (Record B)
                    PasswordBean first = a;
                    PasswordBean second = b;
                    if (aImported && !bImported)
                    {
                        first = b;
                        second = a;
                    }

                    pairs.Add(new DuplicatePair(
                        first,
                        second,
                        reason,
                        involvesImported: aImported || bImported,
                        sameUsername: first.SameUsername(second)));
                }
            }

            // Prioritize pairs involving newly imported records, then same-username matches
            var indexed = new List<(DuplicatePair Pair, int Order)>(pairs.Count);
            for (int i = 0; i < pairs.Count; i++)
                indexed.Add((pairs[i], i));

            indexed.Sort((x, y) =>
            {
                int impCmp = y.Pair.InvolvesImported.CompareTo(x.Pair.InvolvesImported);
                if (impCmp != 0)
                    return impCmp;

                int userCmp = y.Pair.SameUsername.CompareTo(x.Pair.SameUsername);
                if (userCmp != 0)
                    return userCmp;

                return x.Order.CompareTo(y.Order);
            });

            var sorted = new List<DuplicatePair>(indexed.Count);
            foreach (var item in indexed)
                sorted.Add(item.Pair);

            return sorted;
        }

        private void InitializeComponent()
        {
            this.Text = _isImportMode ? "Merge & Resolve Duplicates" : "Resolve Duplicates";
            this.Font = new Font("Segoe UI", 9.5F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(920, 594);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ShowInTaskbar = false;
            this.FormClosing += DuplicateResolverDialog_FormClosing;

            _toolTip = new ToolTip();

            labelStatus = new Label
            {
                Left = 16,
                Top = 14,
                Width = 710,
                Height = 24,
                Font = new Font(this.Font, FontStyle.Bold)
            };

            chkShowPasswords = new CheckBox
            {
                Text = "Show passwords",
                Left = 744,
                Top = 13,
                Width = 160,
                Height = 24,
                Checked = _showPasswordsInitially
            };
            chkShowPasswords.CheckedChanged += (s, e) => ApplyPasswordMasking();

            const int groupTop = 46;
            const int groupWidth = 408;
            const int groupHeight = 446;

            groupA = new GroupBox
            {
                Text = "Record A",
                Left = 16,
                Top = groupTop,
                Width = groupWidth,
                Height = groupHeight
            };

            groupB = new GroupBox
            {
                Text = "Record B",
                Left = 496,
                Top = groupTop,
                Width = groupWidth,
                Height = groupHeight
            };

            AddFieldsToGroup(groupA, out txtAName, out txtAUri, out txtAUsername, out txtAPassword, out txtAGroup, out txtADats, out txtANotes);
            AddFieldsToGroup(groupB, out txtBName, out txtBUri, out txtBUsername, out txtBPassword, out txtBGroup, out txtBDats, out txtBNotes);

            _mergeRows = new List<FieldMergeRow>
            {
                CreateMergeRow("Name",        groupTop + 26,  txtAName,     txtBName,     exactComparison: false, isCredentialField: false),
                CreateMergeRow("Web Address", groupTop + 60,  txtAUri,      txtBUri,      exactComparison: false, isCredentialField: false),
                CreateMergeRow("Username",    groupTop + 94,  txtAUsername, txtBUsername, exactComparison: false, isCredentialField: true),
                CreateMergeRow("Password",    groupTop + 128, txtAPassword, txtBPassword, exactComparison: true,  isCredentialField: true),
                CreateMergeRow("Group",       groupTop + 162, txtAGroup,    txtBGroup,    exactComparison: false, isCredentialField: false),
                CreateMergeRow("Notes",       groupTop + 230, txtANotes,    txtBNotes,    exactComparison: false, isCredentialField: false)
            };

            foreach (var row in _mergeRows)
            {
                row.BoxA.TextChanged += (s, e) =>
                {
                    if (_loadingPair)
                        return;
                    if (row.IsCredentialField)
                        _manualCredEditA = true;
                    UpdateFieldHighlights();
                };
                row.BoxB.TextChanged += (s, e) =>
                {
                    if (_loadingPair)
                        return;
                    if (row.IsCredentialField)
                        _manualCredEditB = true;
                    UpdateFieldHighlights();
                };
            }

            labelHint = new Label
            {
                Left = 16,
                Top = 502,
                Width = 888,
                Height = 24,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5F),
                Text = "Differences are highlighted in pink. Use \u2190 / \u2192 to copy individual fields between records, or edit directly before choosing."
            };

            btnKeepA = new Button
            {
                Text = "Keep A (Remove B)",
                Left = 16,
                Top = 538,
                Width = 172,
                Height = 40,
                BackColor = Color.LightGreen,
                Font = new Font(this.Font, FontStyle.Bold)
            };

            btnKeepB = new Button
            {
                Text = "Keep B (Remove A)",
                Left = 198,
                Top = 538,
                Width = 172,
                Height = 40,
                BackColor = Color.LightGreen,
                Font = new Font(this.Font, FontStyle.Bold)
            };

            btnSkip = new Button
            {
                Text = "Keep Both",
                Left = 380,
                Top = 538,
                Width = 135,
                Height = 40
            };

            btnFinish = new Button
            {
                Text = "Finish (Keep Rest)",
                Left = 626,
                Top = 538,
                Width = 156,
                Height = 40
            };

            btnCancel = new Button
            {
                Text = "Cancel",
                Left = 792,
                Top = 538,
                Width = 112,
                Height = 40
            };

            btnKeepA.Click += btnKeepA_Click;
            btnKeepB.Click += btnKeepB_Click;
            btnSkip.Click += btnSkip_Click;
            btnFinish.Click += btnFinish_Click;
            btnCancel.Click += btnCancel_Click;

            this.Controls.AddRange(new Control[]
            {
                labelStatus, chkShowPasswords, groupA, groupB, labelHint,
                btnKeepA, btnKeepB, btnSkip, btnFinish, btnCancel
            });

            foreach (var row in _mergeRows)
            {
                this.Controls.Add(row.BtnCopyToA);
                this.Controls.Add(row.BtnCopyToB);
            }

            ApplyPasswordMasking();
        }

        private FieldMergeRow CreateMergeRow(string fieldLabel, int top, TextBox boxA, TextBox boxB, bool exactComparison, bool isCredentialField)
        {
            var btnToA = new Button
            {
                Text = "\u2190",
                Left = 432,
                Top = top,
                Width = 26,
                Height = 24,
                Padding = Padding.Empty,
                TabStop = false,
                Visible = false
            };

            var btnToB = new Button
            {
                Text = "\u2192",
                Left = 462,
                Top = top,
                Width = 26,
                Height = 24,
                Padding = Padding.Empty,
                TabStop = false,
                Visible = false
            };

            _toolTip.SetToolTip(btnToA, $"Copy {fieldLabel} from Record B to Record A");
            _toolTip.SetToolTip(btnToB, $"Copy {fieldLabel} from Record A to Record B");

            var mergeRow = new FieldMergeRow(boxA, boxB, btnToA, btnToB, exactComparison, isCredentialField);

            btnToA.Click += (s, e) => CopyFieldValue(mergeRow, toA: true);
            btnToB.Click += (s, e) => CopyFieldValue(mergeRow, toA: false);

            return mergeRow;
        }

        private void CopyFieldValue(FieldMergeRow row, bool toA)
        {
            if (_currentIndex < 0 || _currentIndex >= _duplicates.Count)
                return;

            var pair = _duplicates[_currentIndex];
            var workingA = GetWorkingCopy(pair.RecordA);
            var workingB = GetWorkingCopy(pair.RecordB);

            bool prevLoading = _loadingPair;
            _loadingPair = true;
            try
            {
                if (toA)
                {
                    row.BoxA.Text = row.BoxB.Text;
                    if (row.IsCredentialField && workingB.datum > GetEffectiveDateA(workingA))
                    {
                        _copiedDateA = workingB.datum;
                        UpdateDateDisplays(workingA, workingB);
                    }
                }
                else
                {
                    row.BoxB.Text = row.BoxA.Text;
                    if (row.IsCredentialField && workingA.datum > GetEffectiveDateB(workingB))
                    {
                        _copiedDateB = workingA.datum;
                        UpdateDateDisplays(workingA, workingB);
                    }
                }
            }
            finally
            {
                _loadingPair = prevLoading;
            }

            UpdateFieldHighlights();
        }

        private DateTime GetEffectiveDateA(PasswordBean workingA) => _copiedDateA ?? workingA.datum;
        private DateTime GetEffectiveDateB(PasswordBean workingB) => _copiedDateB ?? workingB.datum;

        private void AddFieldsToGroup(
            GroupBox group,
            out TextBox name,
            out TextBox uri,
            out TextBox user,
            out TextBox password,
            out TextBox groupField,
            out TextBox dats,
            out TextBox notes)
        {
            const int labelLeft = 10;
            const int labelWidth = 92;
            const int inputLeft = 106;
            const int inputWidth = 288;
            int top = 26;
            const int spacing = 34;

            group.Controls.Add(new Label { Text = "Name:", Left = labelLeft, Top = top + 3, Width = labelWidth });
            name = new TextBox { Left = inputLeft, Top = top, Width = inputWidth };
            group.Controls.Add(name);

            top += spacing;
            group.Controls.Add(new Label { Text = "Web Address:", Left = labelLeft, Top = top + 3, Width = labelWidth });
            uri = new TextBox { Left = inputLeft, Top = top, Width = inputWidth };
            group.Controls.Add(uri);

            top += spacing;
            group.Controls.Add(new Label { Text = "Username:", Left = labelLeft, Top = top + 3, Width = labelWidth });
            user = new TextBox { Left = inputLeft, Top = top, Width = inputWidth };
            group.Controls.Add(user);

            top += spacing;
            group.Controls.Add(new Label { Text = "Password:", Left = labelLeft, Top = top + 3, Width = labelWidth });
            password = new TextBox { Left = inputLeft, Top = top, Width = inputWidth };
            group.Controls.Add(password);

            top += spacing;
            group.Controls.Add(new Label { Text = "Group:", Left = labelLeft, Top = top + 3, Width = labelWidth });
            groupField = new TextBox { Left = inputLeft, Top = top, Width = inputWidth };
            group.Controls.Add(groupField);

            top += spacing;
            group.Controls.Add(new Label { Text = "Date:", Left = labelLeft, Top = top + 3, Width = labelWidth });
            dats = new TextBox { Left = inputLeft, Top = top, Width = inputWidth, ReadOnly = true, TabStop = false };
            group.Controls.Add(dats);

            top += spacing;
            group.Controls.Add(new Label { Text = "Notes:", Left = labelLeft, Top = top + 3, Width = labelWidth });
            notes = new TextBox
            {
                Left = inputLeft,
                Top = top,
                Width = inputWidth,
                Height = 200,
                Multiline = true,
                AcceptsReturn = true,
                ScrollBars = ScrollBars.Vertical
            };
            group.Controls.Add(notes);
        }

        private void ApplyPasswordMasking()
        {
            char mask = chkShowPasswords.Checked ? '\0' : '*';
            if (txtAPassword != null)
                txtAPassword.PasswordChar = mask;
            if (txtBPassword != null)
                txtBPassword.PasswordChar = mask;
        }

        private PasswordBean GetWorkingCopy(PasswordBean original)
        {
            if (!_workingCopies.TryGetValue(original, out PasswordBean copy))
            {
                copy = original.Clone();
                _workingCopies[original] = copy;
            }
            return copy;
        }

        private int CountRemainingActivePairs(int fromIndex)
        {
            int count = 0;
            for (int i = fromIndex; i < _duplicates.Count; i++)
            {
                var p = _duplicates[i];
                if (!_beansToRemove.Contains(p.RecordA) && !_beansToRemove.Contains(p.RecordB))
                    count++;
            }
            return count;
        }

        private void ShowNextActiveDuplicate(bool startFromCurrent)
        {
            if (!startFromCurrent)
                _currentIndex++;

            while (_currentIndex < _duplicates.Count)
            {
                var pair = _duplicates[_currentIndex];
                if (!_beansToRemove.Contains(pair.RecordA) && !_beansToRemove.Contains(pair.RecordB))
                {
                    DisplayPair(pair);
                    return;
                }
                _currentIndex++;
            }

            _allowClose = true;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void DisplayPair(DuplicatePair pair)
        {
            _shownNumber++;
            int remaining = CountRemainingActivePairs(_currentIndex);
            string remainingText = remaining == 1 ? "last one" : $"{remaining} remaining";
            labelStatus.Text = $"Duplicate {_shownNumber} ({remainingText}) \u2014 {pair.Reason}";

            var workingA = GetWorkingCopy(pair.RecordA);
            var workingB = GetWorkingCopy(pair.RecordB);

            _manualCredEditA = false;
            _manualCredEditB = false;
            _copiedDateA = null;
            _copiedDateB = null;

            bool aImported = _importedBeans.Contains(pair.RecordA);
            bool bImported = _importedBeans.Contains(pair.RecordB);

            UpdateGroupAndButtonLabels(workingA, workingB, aImported, bImported);

            _loadingPair = true;
            try
            {
                SetFields(workingA, txtAName, txtAUri, txtAUsername, txtAPassword, txtAGroup, txtANotes);
                SetFields(workingB, txtBName, txtBUri, txtBUsername, txtBPassword, txtBGroup, txtBNotes);
                UpdateDateDisplays(workingA, workingB);
            }
            finally
            {
                _loadingPair = false;
            }

            UpdateFieldHighlights();
        }

        private void UpdateGroupAndButtonLabels(PasswordBean workingA, PasswordBean workingB, bool aImported, bool bImported)
        {
            string roleA = _isImportMode ? (aImported ? " \u2014 Imported" : " \u2014 Existing") : string.Empty;
            string roleB = _isImportMode ? (bImported ? " \u2014 Imported" : " \u2014 Existing") : string.Empty;

            DateTime dateA = GetEffectiveDateA(workingA);
            DateTime dateB = GetEffectiveDateB(workingB);
            string newerA = dateA > dateB ? " (Newer)" : string.Empty;
            string newerB = dateB > dateA ? " (Newer)" : string.Empty;

            groupA.Text = $"Record A{roleA}{newerA}";
            groupB.Text = $"Record B{roleB}{newerB}";

            if (_isImportMode && !aImported && bImported)
            {
                btnKeepA.Text = "Keep A (Existing)";
                btnKeepB.Text = "Keep B (Imported)";
            }
            else
            {
                btnKeepA.Text = "Keep A (Remove B)";
                btnKeepB.Text = "Keep B (Remove A)";
            }
        }

        private void UpdateDateDisplays(PasswordBean workingA, PasswordBean workingB)
        {
            DateTime dateA = GetEffectiveDateA(workingA);
            DateTime dateB = GetEffectiveDateB(workingB);

            string textA = dateA.ToString("yyyy-MM-dd HH:mm tt");
            string textB = dateB.ToString("yyyy-MM-dd HH:mm tt");

            if (dateA > dateB)
            {
                txtADats.Text = textA + "  (Newer)";
                txtBDats.Text = textB;
                txtADats.BackColor = Color.Honeydew;
                txtBDats.BackColor = SystemColors.Control;
            }
            else if (dateB > dateA)
            {
                txtADats.Text = textA;
                txtBDats.Text = textB + "  (Newer)";
                txtADats.BackColor = SystemColors.Control;
                txtBDats.BackColor = Color.Honeydew;
            }
            else
            {
                txtADats.Text = textA;
                txtBDats.Text = textB;
                txtADats.BackColor = SystemColors.Control;
                txtBDats.BackColor = SystemColors.Control;
            }

            if (_currentIndex >= 0 && _currentIndex < _duplicates.Count)
            {
                var pair = _duplicates[_currentIndex];
                UpdateGroupAndButtonLabels(workingA, workingB, _importedBeans.Contains(pair.RecordA), _importedBeans.Contains(pair.RecordB));
            }
        }

        private static void SetFields(PasswordBean bean, TextBox name, TextBox uri, TextBox user, TextBox password, TextBox group, TextBox notes)
        {
            name.Text = bean.name ?? string.Empty;
            uri.Text = bean.uri ?? string.Empty;
            user.Text = bean.username ?? string.Empty;
            password.Text = bean.password ?? string.Empty;
            group.Text = bean.group ?? string.Empty;
            notes.Text = NormalizeForDisplay(bean.notes);
        }

        private static string NormalizeForDisplay(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            // WinForms multiline TextBox requires CRLF line endings to display newlines properly
            return text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", Environment.NewLine);
        }

        private static bool ValuesEqual(string a, string b, bool exact)
        {
            if (exact)
                return string.Equals(a ?? string.Empty, b ?? string.Empty, StringComparison.Ordinal);

            string na = (a ?? string.Empty).Replace("\r\n", "\n").Trim();
            string nb = (b ?? string.Empty).Replace("\r\n", "\n").Trim();
            return string.Equals(na, nb, StringComparison.Ordinal);
        }

        private void UpdateFieldHighlights()
        {
            foreach (var row in _mergeRows)
            {
                bool differs = !ValuesEqual(row.BoxA.Text, row.BoxB.Text, row.ExactComparison);
                Color back = differs ? Color.MistyRose : SystemColors.Window;
                row.BoxA.BackColor = back;
                row.BoxB.BackColor = back;
                row.BtnCopyToA.Visible = differs;
                row.BtnCopyToB.Visible = differs;
            }
        }

        private void SaveEditsForRecord(
            PasswordBean original,
            TextBox name,
            TextBox uri,
            TextBox user,
            TextBox password,
            TextBox group,
            TextBox notes,
            bool manualCredEdit,
            DateTime? copiedDate)
        {
            var working = GetWorkingCopy(original);
            bool changed = false;

            if (!ValuesEqual(working.name, name.Text, exact: false))
            {
                working.name = name.Text;
                changed = true;
            }
            if (!ValuesEqual(working.uri, uri.Text, exact: false))
            {
                working.uri = uri.Text;
                changed = true;
            }
            if (!ValuesEqual(working.username, user.Text, exact: false))
            {
                working.username = user.Text;
                changed = true;
            }
            if (!ValuesEqual(working.password, password.Text, exact: true))
            {
                working.password = password.Text;
                changed = true;
            }
            if (!ValuesEqual(working.group, group.Text, exact: false))
            {
                working.group = group.Text;
                changed = true;
            }
            if (!ValuesEqual(working.notes, notes.Text, exact: false))
            {
                working.notes = notes.Text;
                changed = true;
            }

            if (changed)
            {
                if (manualCredEdit)
                {
                    working.TouchDate();
                }
                else if (copiedDate.HasValue && copiedDate.Value > working.datum)
                {
                    working.datum = copiedDate.Value;
                    working.dats = working.datum.ToString("yyyy-MM-dd HH:mm tt");
                }
                _modifiedBeans.Add(original);
            }
        }

        private void SaveCurrentPairEdits(bool saveA, bool saveB)
        {
            if (_currentIndex < 0 || _currentIndex >= _duplicates.Count)
                return;

            var pair = _duplicates[_currentIndex];
            if (saveA)
                SaveEditsForRecord(pair.RecordA, txtAName, txtAUri, txtAUsername, txtAPassword, txtAGroup, txtANotes, _manualCredEditA, _copiedDateA);
            if (saveB)
                SaveEditsForRecord(pair.RecordB, txtBName, txtBUri, txtBUsername, txtBPassword, txtBGroup, txtBNotes, _manualCredEditB, _copiedDateB);
        }

        private void btnKeepA_Click(object sender, EventArgs e)
        {
            if (_currentIndex < 0 || _currentIndex >= _duplicates.Count)
                return;

            SaveCurrentPairEdits(saveA: true, saveB: false);
            var pair = _duplicates[_currentIndex];
            _beansToRemove.Add(pair.RecordB);
            _decisionsMade++;
            ShowNextActiveDuplicate(startFromCurrent: false);
        }

        private void btnKeepB_Click(object sender, EventArgs e)
        {
            if (_currentIndex < 0 || _currentIndex >= _duplicates.Count)
                return;

            SaveCurrentPairEdits(saveA: false, saveB: true);
            var pair = _duplicates[_currentIndex];
            _beansToRemove.Add(pair.RecordA);
            _decisionsMade++;
            ShowNextActiveDuplicate(startFromCurrent: false);
        }

        private void btnSkip_Click(object sender, EventArgs e)
        {
            if (_currentIndex < 0 || _currentIndex >= _duplicates.Count)
                return;

            SaveCurrentPairEdits(saveA: true, saveB: true);
            _decisionsMade++;
            ShowNextActiveDuplicate(startFromCurrent: false);
        }

        private void btnFinish_Click(object sender, EventArgs e)
        {
            SaveCurrentPairEdits(saveA: true, saveB: true);
            _allowClose = true;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void DuplicateResolverDialog_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_allowClose)
                return;

            if (_isImportMode)
            {
                var confirm = MessageBox.Show(
                    this,
                    "Cancel the import? No records will be imported or changed.",
                    "Cancel Import",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (confirm != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
            else if (_decisionsMade > 0)
            {
                var confirm = MessageBox.Show(
                    this,
                    "Discard your duplicate resolution changes?",
                    "Cancel Duplicate Resolution",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (confirm != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }

            this.DialogResult = DialogResult.Cancel;
        }

        public List<PasswordBean> GetResolvedList()
        {
            var result = new List<PasswordBean>();
            foreach (var bean in _beans)
            {
                if (!_beansToRemove.Contains(bean))
                    result.Add(bean);
            }
            return result;
        }

        public HashSet<PasswordBean> GetRemovedBeans()
        {
            return _beansToRemove;
        }

        public Dictionary<PasswordBean, PasswordBean> GetModifiedBeans()
        {
            var result = new Dictionary<PasswordBean, PasswordBean>(ReferenceEqualityComparer.Instance);
            foreach (var orig in _modifiedBeans)
            {
                if (!_beansToRemove.Contains(orig) && _workingCopies.TryGetValue(orig, out PasswordBean updated))
                {
                    result[orig] = updated;
                }
            }
            return result;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
