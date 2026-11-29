using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Login_UI
{
    public sealed class SectionMaintenanceForm : Form
    {
        private readonly ComboBox cmbYear = new ComboBox();
        private readonly ComboBox cmbGrade = new ComboBox();
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox txtName = new TextBox();
        private readonly NumericUpDown nudCapacity = new NumericUpDown();
        private readonly CheckBox chkActive = new CheckBox();
        private readonly CheckBox chkOpen = new CheckBox();
        private readonly Label lblHelp = new Label();
        private int selectedSectionId;
        private bool loading;

        public SectionMaintenanceForm(string year, string grade)
        {
            Text = "EduVance – Section Maintenance";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(790, 600);
            Size = new Size(1060, 700);
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.White;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(16);
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(layout);

            FlowLayoutPanel filters = new FlowLayoutPanel();
            filters.Dock = DockStyle.Fill;
            filters.WrapContents = false;
            filters.AutoScroll = true;
            filters.Controls.Add(MakeLabel("School Year:"));
            cmbYear.Width = 155;
            cmbYear.DropDownStyle = ComboBoxStyle.DropDown; // Other school years can be entered.
            cmbYear.Items.AddRange(new object[] { "2026-2027", "2027-2028", "2028-2029" });
            filters.Controls.Add(cmbYear);
            filters.Controls.Add(MakeLabel("Grade Level:"));
            cmbGrade.Width = 150;
            cmbGrade.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbGrade.Items.AddRange(new object[] {
                "Grade 7", "Grade 8", "Grade 9", "Grade 10", "Grade 11", "Grade 12" });
            filters.Controls.Add(cmbGrade);
            Button refresh = MakeButton("Refresh", 110);
            refresh.Click += (s, e) => LoadRows();
            filters.Controls.Add(refresh);
            layout.Controls.Add(filters, 0, 0);

            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.BackgroundColor = Color.White;
            grid.CellClick += (s, e) => { if (e.RowIndex >= 0) ChooseRow(e.RowIndex); };
            layout.Controls.Add(grid, 0, 1);

            TableLayoutPanel editor = new TableLayoutPanel();
            editor.Dock = DockStyle.Fill;
            editor.ColumnCount = 1;
            editor.RowCount = 3;
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(editor, 0, 2);

            FlowLayoutPanel line1 = new FlowLayoutPanel();
            line1.Dock = DockStyle.Fill;
            line1.WrapContents = false;
            line1.AutoScroll = true;
            line1.Controls.Add(MakeLabel("Section Name:"));
            txtName.Width = 230;
            line1.Controls.Add(txtName);
            line1.Controls.Add(MakeLabel("Maximum Students:"));
            nudCapacity.Minimum = 1;
            nudCapacity.Maximum = 999;
            nudCapacity.Value = 1;
            nudCapacity.Width = 75;
            line1.Controls.Add(nudCapacity);
            editor.Controls.Add(line1, 0, 0);

            FlowLayoutPanel line2 = new FlowLayoutPanel();
            line2.Dock = DockStyle.Fill;
            chkActive.Text = "Section active (all school years)";
            chkActive.AutoSize = true;
            chkActive.Checked = true;
            chkActive.Margin = new Padding(8, 7, 28, 0);
            line2.Controls.Add(chkActive);
            chkOpen.Text = "Open for enrollment (selected year/grade)";
            chkOpen.AutoSize = true;
            chkOpen.Checked = true;
            chkOpen.Margin = new Padding(8, 7, 12, 0);
            line2.Controls.Add(chkOpen);
            editor.Controls.Add(line2, 0, 1);

            lblHelp.Dock = DockStyle.Fill;
            lblHelp.ForeColor = Color.DimGray;
            lblHelp.Text = "Choose a section to edit it, or click New Section. Existing enrollments are never deleted.";
            editor.Controls.Add(lblHelp, 0, 2);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            Button add = MakeButton("New Section", 150);
            add.Click += (s, e) => BeginNewSection();
            actions.Controls.Add(add);
            Button save = MakeButton("Save Section / Capacity", 220);
            save.Click += (s, e) => SaveConfiguration();
            actions.Controls.Add(save);
            layout.Controls.Add(actions, 0, 3);

            cmbYear.Text = string.IsNullOrWhiteSpace(year) ? "2026-2027" : year;
            cmbGrade.SelectedItem = grade;
            if (cmbGrade.SelectedIndex < 0) cmbGrade.SelectedIndex = 0;
            cmbYear.SelectedIndexChanged += (s, e) => LoadRows();
            cmbYear.Leave += (s, e) => LoadRows();
            cmbGrade.SelectedIndexChanged += (s, e) => LoadRows();
            Shown += (s, e) => LoadRows();
        }

        private static Label MakeLabel(string text)
        {
            return new Label { Text = text, AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(8, 8, 6, 0) };
        }

        private static Button MakeButton(string text, int width)
        {
            return new Button { Text = text, Width = width, Height = 33,
                Margin = new Padding(6, 2, 8, 0) };
        }

        private void LoadRows()
        {
            if (loading || string.IsNullOrWhiteSpace(cmbYear.Text) ||
                string.IsNullOrWhiteSpace(cmbGrade.Text)) return;
            loading = true;
            try
            {
                DataTable data = SectionCapacityService.GetSectionRows(
                    cmbYear.Text.Trim(), cmbGrade.Text.Trim());
                grid.DataSource = data;
                if (grid.Columns.Contains("SectionID")) grid.Columns["SectionID"].Visible = false;
                grid.ClearSelection();
                BeginNewSection();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load sections:\n" + ex.Message,
                    "Section Maintenance", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { loading = false; }
        }

        private void ChooseRow(int rowIndex)
        {
            DataGridViewRow row = grid.Rows[rowIndex];
            if (row.IsNewRow) return;
            selectedSectionId = Convert.ToInt32(row.Cells["SectionID"].Value);
            txtName.Text = Convert.ToString(row.Cells["SectionName"].Value);
            chkActive.Checked = Convert.ToBoolean(row.Cells["IsActive"].Value);
            object cap = row.Cells["MaxCapacity"].Value;
            nudCapacity.Value = cap == DBNull.Value ? 1 : Convert.ToDecimal(cap);
            object isOpen = row.Cells["IsOpen"].Value;
            chkOpen.Checked = isOpen == DBNull.Value || Convert.ToBoolean(isOpen);
            lblHelp.Text = cap == DBNull.Value
                ? "Section has no capacity configured for this school year and grade. Set a maximum before saving."
                : "Editing section ID " + selectedSectionId + ". Section Active applies across all years; Open applies only to this year/grade.";
        }

        private void BeginNewSection()
        {
            selectedSectionId = 0;
            txtName.Clear();
            nudCapacity.Value = 1;
            chkActive.Checked = true;
            chkOpen.Checked = true;
            lblHelp.Text = "New section: enter a name and maximum, then Save. No existing enrollment is modified.";
        }

        private void SaveConfiguration()
        {
            if (!string.Equals(EduVanceSession.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Only Admin accounts can maintain sections.");
                return;
            }
            try
            {
                SectionCapacityService.SaveSectionConfiguration(
                    selectedSectionId, txtName.Text,
                    cmbYear.Text, cmbGrade.Text, Convert.ToInt32(nudCapacity.Value),
                    chkActive.Checked, chkOpen.Checked);
                MessageBox.Show("Section and capacity saved successfully.",
                    "Section Maintenance", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadRows();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save section:\n" + ex.Message,
                    "Section Maintenance", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
