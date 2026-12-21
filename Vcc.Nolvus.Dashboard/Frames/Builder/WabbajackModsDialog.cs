using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Vcc.Nolvus.Dashboard.Frames.Builder
{
    /// <summary>
    /// Per-mod Include / Skip choice for the Wabbajack build.
    /// Include: inline the mod files into the .wabbajack (works with no download source).
    /// Skip: leave the mod out of the .wabbajack.
    /// No tick: default rule (keep the mod when its archive has a usable download source).
    /// </summary>
    public class WabbajackModsDialog : Form
    {
        public sealed class ModRow
        {
            public string Name { get; set; }
            public bool Include { get; set; }
            public bool Skip { get; set; }
        }

        private readonly List<ModRow> _Rows = new List<ModRow>();
        private readonly DataGridView _Grid;
        private readonly TextBox _TxtFilter;
        private readonly Label _LblCount;
        private bool _Updating;

        public WabbajackModsDialog(IEnumerable<string> mods, IEnumerable<string> includeNames, IEnumerable<string> skipNames)
        {
            var includeSet = new HashSet<string>(includeNames ?? new string[0], StringComparer.OrdinalIgnoreCase);
            var skipSet = new HashSet<string>(skipNames ?? new string[0], StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string mod in mods ?? new string[0])
            {
                string name = (mod ?? string.Empty).Trim();
                if (name.Length == 0 || !seen.Add(name))
                {
                    continue;
                }

                bool isInclude = includeSet.Contains(name);
                _Rows.Add(new ModRow
                {
                    Name = name,
                    Include = isInclude,
                    Skip = !isInclude && skipSet.Contains(name)
                });
            }

            Text = "Wabbajack - Include / Skip mods";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(780, 580);
            MinimumSize = new Size(580, 420);
            BackColor = Color.FromArgb(50, 60, 53);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            var label = new Label
            {
                Location = new Point(8, 6),
                Size = new Size(764, 50),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.FromArgb(220, 220, 220),
                Text = "For the .wabbajack build only.\r\n" +
                       "Include = inline this mod's files in the .wabbajack (works when it has no download source).  " +
                       "Skip = leave this mod out.  No tick = default rule (keep the mod when its archive has a download source)."
            };

            var filterLabel = new Label
            {
                AutoSize = true,
                Location = new Point(8, 63),
                Text = "Find mod"
            };

            _TxtFilter = new TextBox
            {
                Location = new Point(80, 60),
                Size = new Size(330, 22),
                BackColor = Color.FromArgb(37, 37, 37),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            _TxtFilter.TextChanged += delegate { FillGrid(); };

            _Grid = new DataGridView
            {
                Location = new Point(8, 92),
                Size = new Size(764, 428),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.FromArgb(25, 25, 25),
                GridColor = Color.FromArgb(70, 70, 70),
                BorderStyle = BorderStyle.FixedSingle,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 26
            };
            _Grid.RowTemplate.Height = 22;
            _Grid.DefaultCellStyle.BackColor = Color.FromArgb(37, 37, 37);
            _Grid.DefaultCellStyle.ForeColor = Color.White;
            _Grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(80, 80, 80);
            _Grid.DefaultCellStyle.SelectionForeColor = Color.White;
            _Grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(50, 60, 53);
            _Grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;

            var colInclude = new DataGridViewCheckBoxColumn
            {
                Name = "Include",
                HeaderText = "Include",
                FillWeight = 18F,
                MinimumWidth = 64,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colSkip = new DataGridViewCheckBoxColumn
            {
                Name = "Skip",
                HeaderText = "Skip",
                FillWeight = 16F,
                MinimumWidth = 60,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colName = new DataGridViewTextBoxColumn
            {
                Name = "Mod",
                HeaderText = "Mod",
                ReadOnly = true,
                FillWeight = 66F,
                MinimumWidth = 200,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            _Grid.Columns.Add(colInclude);
            _Grid.Columns.Add(colSkip);
            _Grid.Columns.Add(colName);
            _Grid.CurrentCellDirtyStateChanged += Grid_CurrentCellDirtyStateChanged;
            _Grid.CellValueChanged += Grid_CellValueChanged;

            _LblCount = new Label
            {
                AutoSize = true,
                Location = new Point(112, 543),
                ForeColor = Color.Silver
            };

            var btnClear = MakeButton("Clear all", 8, 536, 96);
            btnClear.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnClear.Click += delegate
            {
                foreach (ModRow row in _Rows)
                {
                    row.Include = false;
                    row.Skip = false;
                }
                FillGrid();
            };

            var btnCancel = MakeButton("Cancel", ClientSize.Width - 198, 536, 88);
            btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCancel.DialogResult = DialogResult.Cancel;
            CancelButton = btnCancel;

            var btnOk = MakeButton("OK", ClientSize.Width - 102, 536, 94);
            btnOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnOk.DialogResult = DialogResult.OK;
            AcceptButton = btnOk;

            Controls.Add(label);
            Controls.Add(filterLabel);
            Controls.Add(_TxtFilter);
            Controls.Add(_Grid);
            Controls.Add(_LblCount);
            Controls.Add(btnClear);
            Controls.Add(btnCancel);
            Controls.Add(btnOk);

            FillGrid();
        }

        public List<string> IncludeMods
        {
            get { return _Rows.Where(r => r.Include).Select(r => r.Name).ToList(); }
        }

        public List<string> SkipMods
        {
            get { return _Rows.Where(r => r.Skip).Select(r => r.Name).ToList(); }
        }

        private static Button MakeButton(string text, int x, int y, int width)
        {
            var button = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(50, 60, 53),
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Font = new Font("Segoe UI Semibold", 9F)
            };
            button.FlatAppearance.BorderColor = Color.Gray;
            return button;
        }

        private void FillGrid()
        {
            if (_Grid == null || _TxtFilter == null)
            {
                return;
            }

            string filter = _TxtFilter.Text.Trim();
            _Updating = true;
            _Grid.Rows.Clear();

            foreach (ModRow row in _Rows)
            {
                if (filter.Length > 0 && row.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                int index = _Grid.Rows.Add(row.Include, row.Skip, row.Name);
                _Grid.Rows[index].Tag = row;
            }

            _Updating = false;
            UpdateCount();
        }

        private void UpdateCount()
        {
            int include = _Rows.Count(r => r.Include);
            int skip = _Rows.Count(r => r.Skip);
            _LblCount.Text = string.Format("Include: {0}   Skip: {1}   Normal: {2}", include, skip, _Rows.Count - include - skip);
        }

        private void Grid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (_Updating || !_Grid.IsCurrentCellDirty || _Grid.CurrentCell == null)
            {
                return;
            }

            if (_Grid.CurrentCell.ColumnIndex == 0 || _Grid.CurrentCell.ColumnIndex == 1)
            {
                _Grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_Updating || e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex > 1)
            {
                return;
            }

            DataGridViewRow gridRow = _Grid.Rows[e.RowIndex];
            var row = gridRow.Tag as ModRow;
            if (row == null)
            {
                return;
            }

            bool include = Convert.ToBoolean(gridRow.Cells[0].Value ?? false);
            bool skip = Convert.ToBoolean(gridRow.Cells[1].Value ?? false);

            if (include && skip)
            {
                _Updating = true;
                if (e.ColumnIndex == 0)
                {
                    gridRow.Cells[1].Value = false;
                    skip = false;
                }
                else
                {
                    gridRow.Cells[0].Value = false;
                    include = false;
                }
                _Updating = false;
            }

            row.Include = include;
            row.Skip = skip;
            UpdateCount();
        }
    }
}
