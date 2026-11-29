using System;
using System.Data;
using System.Drawing;
using System.Collections.Generic;
using EduVance.BusinessLogic.Controller;
using EduVance.Models;
using System.Windows.Forms;

namespace Login_UI
{
    public partial class StudentModuleUI : Form
    {
        private readonly StudentController studentController =
            new StudentController(DatabaseConnection.ConnectionString);

        private int selectedStudentId = 0;
        private int pendingDeleteStudentId = 0;

        private bool loadingStudents = false;
        private bool changingSearch = false;

        private TextBox txtFirstName;
        private TextBox txtLastName;
        private TextBox txtStreetAddress;
        private TextBox txtBarangay;
        private TextBox txtCityMunicipality;
        private TextBox txtProvince;
        private TextBox txtPostalCode;
        private TextBox txtGuardianName;
        private TextBox txtGuardianRelationship;
        private TextBox txtGuardianContactNumber;
        private Label lblLegacyHint;
        private bool fillingStudentEditor = false;

        public StudentModuleUI()
        {
            InitializeComponent();
            BuildStudentDetailsEditor();

            // CONNECT BUTTONS
            btnSave.Click -= btnSave_Click;
            btnSave.Click += btnSave_Click;

            btnCancel.Click -= btnCancel_Click;
            btnCancel.Click += btnCancel_Click;

            btnAddNewStudent.Click -= btnAddNewStudent_Click;
            btnAddNewStudent.Click += btnAddNewStudent_Click;

            btnClearFilter.Click -= btnClearFilter_Click;
            btnClearFilter.Click += btnClearFilter_Click;

            btnYesDelete.Click -= btnYesDelete_Click;
            btnYesDelete.Click += btnYesDelete_Click;

            btnNoDelete.Click -= btnNoDelete_Click;
            btnNoDelete.Click += btnNoDelete_Click;

            // CONNECT SEARCH BOXES
            txtSearchName.TextChanged -= txtSearchName_TextChanged;
            txtSearchName.TextChanged += txtSearchName_TextChanged;

            txtSearchId.TextChanged -= txtSearchId_TextChanged;
            txtSearchId.TextChanged += txtSearchId_TextChanged;

            // CONNECT STUDENT TABLE
            dgvStudents.SelectionChanged -= dgvStudents_SelectionChanged;
            dgvStudents.SelectionChanged += dgvStudents_SelectionChanged;

            dgvStudents.CellClick += dgvStudents_CellClick;

            // GENDER OPTIONS
            cmbGender.Items.Clear();
            cmbGender.Items.AddRange(
                new object[] { "Male", "Female", "Other" });

            // TABLE SETTINGS
            dgvStudents.AutoGenerateColumns = true;
            dgvStudents.Columns.Clear();

            dgvStudents.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            dgvStudents.MultiSelect = false;
            dgvStudents.ReadOnly = true;
            dgvStudents.AllowUserToAddRows = false;

            dgvStudents.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            // DISPLAY SAVED STUDENTS
            LoadStudents();
        }

        // The UI delegates data access to StudentController -> StudentRepository.
        private void LoadStudents(string nameFilter = "", string idFilter = "")
        {
            try
            {
                loadingStudents = true;
                DataTable table = studentController.SearchStudents(nameFilter, idFilter);
                dgvStudents.DataSource = table;
                HideDetailColumnsInGrid();
                dgvStudents.ClearSelection();
                dgvStudents.CurrentCell = null;
                ClearStudentFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students:\n" + ex.Message);
            }
            finally
            {
                loadingStudents = false;
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            bool addingNew = selectedStudentId == 0;
            StudentRecord student = new StudentRecord
            {
                StudentID = selectedStudentId,
                FirstName = txtFirstName.Text,
                LastName = txtLastName.Text,
                Gender = cmbGender.Text,
                DateOfBirth = dtpDateOfBirth.Value.Date,
                StreetAddress = txtStreetAddress.Text,
                Barangay = txtBarangay.Text,
                CityMunicipality = txtCityMunicipality.Text,
                Province = txtProvince.Text,
                PostalCode = txtPostalCode.Text,
                ContactNumber = txtContactNumber.Text,
                EmailAddress = txtEmailAddress.Text,
                GuardianName = txtGuardianName.Text,
                GuardianRelationship = txtGuardianRelationship.Text,
                GuardianContactNumber = txtGuardianContactNumber.Text
            };

            try
            {
                int affected = studentController.SaveStudent(student);
                if (affected == 0)
                {
                    MessageBox.Show("No student record was changed.");
                    return;
                }

                MessageBox.Show(addingNew
                    ? "Student saved successfully!"
                    : "Student updated successfully!");

                ClearStudentFields();
                ResetFiltersAndReload();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving student:\n" + ex.Message);
            }
        }

        // SELECT STUDENT FOR EDITING
        private void dgvStudents_SelectionChanged(
            object sender, EventArgs e)
        {
            if (loadingStudents ||
                dgvStudents.SelectedRows.Count == 0)
                return;

            DataGridViewRow row = dgvStudents.SelectedRows[0];

            if (row.IsNewRow)
                return;

            selectedStudentId =
                Convert.ToInt32(row.Cells["StudentID"].Value);

            pendingDeleteStudentId = selectedStudentId;

            fillingStudentEditor = true;
            try
            {
                txtFirstName.Text = ReadCell(row, "FirstName");
                txtLastName.Text = ReadCell(row, "LastName");
                txtFullName.Text = ReadCell(row, "FullName");
                cmbGender.Text = ReadCell(row, "Gender");
                DateTime dob;
                if (DateTime.TryParse(ReadCell(row, "DateOfBirth"), out dob) &&
                    dob >= dtpDateOfBirth.MinDate && dob <= dtpDateOfBirth.MaxDate)
                    dtpDateOfBirth.Value = dob;
                else
                    dtpDateOfBirth.Value = DateTime.Today;
                txtStreetAddress.Text = ReadCell(row, "StreetAddress");
                txtBarangay.Text = ReadCell(row, "Barangay");
                txtCityMunicipality.Text = ReadCell(row, "CityMunicipality");
                txtProvince.Text = ReadCell(row, "Province");
                txtPostalCode.Text = ReadCell(row, "PostalCode");
                txtaddress.Text = ReadCell(row, "Address");
                txtContactNumber.Text = ReadCell(row, "ContactNumber");
                txtEmailAddress.Text = ReadCell(row, "EmailAddress");
                txtGuardianName.Text = ReadCell(row, "GuardianName");
                txtGuardianRelationship.Text = ReadCell(row, "GuardianRelationship");
                txtGuardianContactNumber.Text = ReadCell(row, "GuardianContactNumber");
                lblLegacyHint.Text =
                    txtFirstName.Text.Length == 0 || txtLastName.Text.Length == 0 ||
                    txtStreetAddress.Text.Length == 0
                    ? "Existing record: enter the separate name, address and guardian fields before saving. Original values remain visible above."
                    : "Select an existing student to edit, or click Add New Student.";
            }
            finally
            {
                fillingStudentEditor = false;
            }
        }

        private void dgvStudents_CellClick(
            object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                dgvStudents_SelectionChanged(sender, EventArgs.Empty);
        }

        // ADD NEW STUDENT
        private void btnAddNewStudent_Click(
            object sender, EventArgs e)
        {
            ClearStudentFields();
            txtFirstName.Focus();
        }

        // CANCEL EDITING
        private void btnCancel_Click(object sender, EventArgs e)
        {
            ClearStudentFields();
        }

        // SEARCH BY NAME
        private void txtSearchName_TextChanged(
            object sender, EventArgs e)
        {
            if (!changingSearch)
            {
                LoadStudents(
                    txtSearchName.Text.Trim(),
                    txtSearchId.Text.Trim());
            }
        }

        // SEARCH BY ID
        private void txtSearchId_TextChanged(
            object sender, EventArgs e)
        {
            if (!changingSearch)
            {
                LoadStudents(
                    txtSearchName.Text.Trim(),
                    txtSearchId.Text.Trim());
            }
        }

        // CLEAR SEARCH FILTERS
        private void btnClearFilter_Click(
            object sender, EventArgs e)
        {
            ResetFiltersAndReload();
        }

        // OPTIONAL DELETE HANDLER
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (selectedStudentId == 0)
            {
                MessageBox.Show("Select a student first.");
                return;
            }

            pendingDeleteStudentId = selectedStudentId;

            MessageBox.Show(
                "Click Yes, Delete to confirm deletion.");
        }

        // DELETE SELECTED STUDENT
        private void btnYesDelete_Click(object sender, EventArgs e)
        {
            int studentId = pendingDeleteStudentId != 0
                ? pendingDeleteStudentId
                : selectedStudentId;

            if (studentId == 0)
            {
                MessageBox.Show("Select a student first.");
                return;
            }

            DialogResult result = MessageBox.Show(
                "Are you sure you want to delete this student?",
                "Delete Student",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
                return;

            try
            {
                int affected = studentController.DeleteStudent(studentId);
                if (affected == 0)
                {
                    MessageBox.Show("Student was not found.");
                    return;
                }

                MessageBox.Show("Student deleted successfully!");

                ClearStudentFields();
                ResetFiltersAndReload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Cannot delete student:\n" + ex.Message);
            }
        }

        // CANCEL DELETION
        private void btnNoDelete_Click(object sender, EventArgs e)
        {
            pendingDeleteStudentId = 0;
        }

        // CLEAR INPUT FIELDS
        private void ClearStudentFields()
        {
            selectedStudentId = 0;
            pendingDeleteStudentId = 0;

            fillingStudentEditor = true;
            try
            {
                txtFirstName.Clear();
                txtLastName.Clear();
                txtFullName.Clear();
                cmbGender.SelectedIndex = -1;
                cmbGender.Text = "";
                dtpDateOfBirth.Value = DateTime.Today;
                txtStreetAddress.Clear();
                txtBarangay.Clear();
                txtCityMunicipality.Clear();
                txtProvince.Clear();
                txtPostalCode.Clear();
                txtaddress.Clear();
                txtContactNumber.Clear();
                txtEmailAddress.Clear();
                txtGuardianName.Clear();
                txtGuardianRelationship.Clear();
                txtGuardianContactNumber.Clear();
                lblLegacyHint.Text = "Enter all required student and guardian information.";
            }
            finally
            {
                fillingStudentEditor = false;
            }

            dgvStudents.ClearSelection();
            dgvStudents.CurrentCell = null;
        }

        // RELOAD ALL RECORDS
        private void ResetFiltersAndReload()
        {
            changingSearch = true;

            txtSearchName.Clear();
            txtSearchId.Clear();

            changingSearch = false;

            LoadStudents();
        }

        private static TextBox NewField(int maxLength)
        {
            return new TextBox
            {
                MaxLength = maxLength,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10F),
                Margin = new Padding(4, 8, 4, 6)
            };
        }

        private void AddEditorRow(TableLayoutPanel layout, string caption,
            Control field, int height)
        {
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            Label label = new Label
            {
                Text = caption,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9F),
                Dock = DockStyle.Fill,
                Margin = new Padding(2)
            };
            field.Dock = DockStyle.Fill;
            field.Margin = new Padding(4, 8, 4, 6);
            layout.Controls.Add(label, 0, row);
            layout.Controls.Add(field, 1, row);
        }

        private void AddEditorHeading(TableLayoutPanel layout, string text)
        {
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            Label heading = new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(42, 88, 157),
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(heading, 0, row);
            layout.SetColumnSpan(heading, 2);
        }

        private void BuildStudentDetailsEditor()
        {
            txtFirstName = NewField(75);
            txtLastName = NewField(75);
            txtStreetAddress = NewField(150);
            txtBarangay = NewField(100);
            txtCityMunicipality = NewField(100);
            txtProvince = NewField(100);
            txtPostalCode = NewField(15);
            txtGuardianName = NewField(150);
            txtGuardianRelationship = NewField(50);
            txtGuardianContactNumber = NewField(30);

            txtFullName.ReadOnly = true;
            txtFullName.BackColor = Color.FromArgb(245, 247, 250);
            txtFullName.TabStop = false;
            txtFullName.MaxLength = 150;
            txtaddress.ReadOnly = true;
            txtaddress.BackColor = Color.FromArgb(245, 247, 250);
            txtaddress.TabStop = false;
            txtaddress.Multiline = true;
            txtaddress.ScrollBars = ScrollBars.Vertical;
            txtContactNumber.MaxLength = 30;
            txtEmailAddress.MaxLength = 150;
            dtpDateOfBirth.Format = DateTimePickerFormat.Custom;
            dtpDateOfBirth.CustomFormat = "MMM dd, yyyy";
            dtpDateOfBirth.MaxDate = DateTime.Today;

            // Reuse existing designer controls and buttons without changing Designer.cs.
            groupBox2.Controls.Remove(tblEditor);
            Panel scroll = new Panel
            {
                Name = "pnlStudentEditorScroll",
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(8),
                BackColor = Color.White
            };
            groupBox2.Controls.Add(scroll);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Name = "tblStudentDetailsPhase1",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 0,
                Margin = new Padding(0),
                Padding = new Padding(3),
                BackColor = Color.White
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            scroll.Controls.Add(layout);

            AddEditorHeading(layout, "Student Information");
            AddEditorRow(layout, "First Name *", txtFirstName, 48);
            AddEditorRow(layout, "Last Name *", txtLastName, 48);
            AddEditorRow(layout, "Full Name (auto)", txtFullName, 48);
            AddEditorRow(layout, "Gender *", cmbGender, 48);
            AddEditorRow(layout, "Date of Birth *", dtpDateOfBirth, 48);

            AddEditorHeading(layout, "Complete Address");
            AddEditorRow(layout, "House No. / Street *", txtStreetAddress, 48);
            AddEditorRow(layout, "Barangay *", txtBarangay, 48);
            AddEditorRow(layout, "City / Municipality *", txtCityMunicipality, 48);
            AddEditorRow(layout, "Province *", txtProvince, 48);
            AddEditorRow(layout, "Postal Code", txtPostalCode, 48);
            AddEditorRow(layout, "Full Address (auto)", txtaddress, 68);

            AddEditorHeading(layout, "Contact Information");
            AddEditorRow(layout, "Student Contact *", txtContactNumber, 48);
            AddEditorRow(layout, "Email Address *", txtEmailAddress, 48);

            AddEditorHeading(layout, "Guardian Information");
            AddEditorRow(layout, "Guardian Name *", txtGuardianName, 48);
            AddEditorRow(layout, "Relationship *", txtGuardianRelationship, 48);
            AddEditorRow(layout, "Guardian Contact *", txtGuardianContactNumber, 48);

            int noteRow = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66F));
            lblLegacyHint = new Label
            {
                Text = "Enter all required student and guardian information.",
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(95, 95, 95),
                Font = new Font("Segoe UI", 9F)
            };
            layout.Controls.Add(lblLegacyHint, 0, noteRow);
            layout.SetColumnSpan(lblLegacyHint, 2);

            int actionsRow = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(3),
                Margin = new Padding(0)
            };
            // Move existing buttons from their old designer parent.
            btnSave.Dock = DockStyle.None;
            btnSave.Size = new Size(126, 42);
            btnCancel.Dock = DockStyle.None;
            btnCancel.Size = new Size(126, 42);
            actions.Controls.Add(btnSave);
            actions.Controls.Add(btnCancel);
            layout.Controls.Add(actions, 0, actionsRow);
            layout.SetColumnSpan(actions, 2);

            txtFirstName.TextChanged += (sender, args) => UpdateCalculatedFields();
            txtLastName.TextChanged += (sender, args) => UpdateCalculatedFields();
            txtStreetAddress.TextChanged += (sender, args) => UpdateCalculatedFields();
            txtBarangay.TextChanged += (sender, args) => UpdateCalculatedFields();
            txtCityMunicipality.TextChanged += (sender, args) => UpdateCalculatedFields();
            txtProvince.TextChanged += (sender, args) => UpdateCalculatedFields();
            txtPostalCode.TextChanged += (sender, args) => UpdateCalculatedFields();
        }

        private void UpdateCalculatedFields()
        {
            if (fillingStudentEditor) return;
            if (!String.IsNullOrWhiteSpace(txtFirstName.Text) &&
                !String.IsNullOrWhiteSpace(txtLastName.Text))
                txtFullName.Text = (txtFirstName.Text.Trim() + " " + txtLastName.Text.Trim());

            List<string> address = new List<string>();
            AddIfEntered(address, txtStreetAddress.Text);
            AddIfEntered(address, txtBarangay.Text);
            AddIfEntered(address, txtCityMunicipality.Text);
            AddIfEntered(address, txtProvince.Text);
            AddIfEntered(address, txtPostalCode.Text);
            if (address.Count > 0)
                txtaddress.Text = String.Join(", ", address.ToArray());
        }

        private static void AddIfEntered(List<string> parts, string value)
        {
            if (!String.IsNullOrWhiteSpace(value)) parts.Add(value.Trim());
        }

        private static string ReadCell(DataGridViewRow row, string columnName)
        {
            if (row.DataGridView == null ||
                !row.DataGridView.Columns.Contains(columnName)) return "";
            object value = row.Cells[columnName].Value;
            return value == null || value == DBNull.Value ? "" : Convert.ToString(value);
        }

        private void HideDetailColumnsInGrid()
        {
            string[] names = {
                "FirstName", "LastName", "StreetAddress", "Barangay",
                "CityMunicipality", "Province", "PostalCode",
                "GuardianName", "GuardianRelationship", "GuardianContactNumber"
            };
            foreach (string name in names)
                if (dgvStudents.Columns.Contains(name))
                    dgvStudents.Columns[name].Visible = false;
        }
    }
}
