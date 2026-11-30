using System;
using System.Data;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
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
        private TextBox txtMiddleName;
        private TextBox txtLastName;
        private TextBox txtStreetAddress;
        private TextBox txtBarangay;
        private TextBox txtCityMunicipality;
        private TextBox txtProvince;
        private TextBox txtPostalCode;
        private TextBox txtGuardianName;
        private ComboBox txtGuardianRelationship;
        private TextBox txtOtherRelationship;
        private TableLayoutPanel guardianLayout;
        private int otherRelationshipRow;
        private TextBox txtGuardianContactNumber;
        private Label lblLegacyHint;
        private bool fillingStudentEditor = false;
        private CheckBox chkShowInactiveStudents;
        private Button btnDeactivateStudent;
        private Button btnReactivateStudent;
        private Label lblStudentStatus;

        public StudentModuleUI()
        {
            InitializeComponent();
            BuildStudentDetailsEditor();
            BuildStudentStatusActions();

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
                new object[] { "Male", "Female" });
            cmbGender.DropDownStyle = ComboBoxStyle.DropDownList;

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
                DataTable table = studentController.SearchStudents(nameFilter, idFilter,
                    chkShowInactiveStudents != null && chkShowInactiveStudents.Checked);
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
                MiddleName = txtMiddleName.Text,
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
                GuardianRelationship = txtGuardianRelationship.SelectedItem != null &&
                    txtGuardianRelationship.SelectedItem.ToString() == "Other"
                    ? txtOtherRelationship.Text
                    : txtGuardianRelationship.Text,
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
                txtMiddleName.Text = ReadCell(row, "MiddleName");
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
                string relationship = ReadCell(row, "GuardianRelationship");
                if (String.IsNullOrWhiteSpace(relationship))
                {
                    txtGuardianRelationship.SelectedIndex = -1;
                    txtOtherRelationship.Clear();
                }
                else if (txtGuardianRelationship.Items.Contains(relationship))
                {
                    txtGuardianRelationship.SelectedItem = relationship;
                    txtOtherRelationship.Clear();
                }
                else
                {
                    txtGuardianRelationship.SelectedItem = "Other";
                    txtOtherRelationship.Text = relationship;
                }
                UpdateOtherRelationshipVisibility();
                txtGuardianContactNumber.Text = ReadCell(row, "GuardianContactNumber");
                UpdateStudentStatusActions(row);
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

            try
            {
                if (studentController.HasLinkedRecords(studentId))
                {
                    DialogResult archiveInstead = MessageBox.Show(
                        "This student has enrollment or status-history records and cannot be permanently deleted.\n\n" +
                        "Would you like to deactivate the student instead?",
                        "Student Records Protected",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                    if (archiveInstead == DialogResult.Yes)
                        DeactivateSelectedStudent();
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not check related records:\n" + ex.Message,
                    "Student Records", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    "Unable to permanently delete this student. If the student has related enrollment, assessment or payment records, use Deactivate Student instead.\n\n" + ex.Message);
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
                txtMiddleName.Clear();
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
                txtGuardianRelationship.SelectedIndex = -1;
                txtOtherRelationship.Clear();
                UpdateOtherRelationshipVisibility();
                txtGuardianContactNumber.Clear();
                lblLegacyHint.Text = "Enter all required student and guardian information.";
                if (lblStudentStatus != null) lblStudentStatus.Text = "No student selected";
                if (btnDeactivateStudent != null) btnDeactivateStudent.Enabled = false;
                if (btnReactivateStudent != null) btnReactivateStudent.Enabled = false;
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


        private void BuildStudentStatusActions()
        {
            groupBox3.Text = "Student Record Actions";
            groupBox3.Controls.Remove(tblDelete);

            TableLayoutPanel container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(8),
                Margin = new Padding(0)
            };
            container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 101F));
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            groupBox3.Controls.Add(container);
            tblDelete.Dock = DockStyle.Fill;
            container.Controls.Add(tblDelete, 0, 0);
            lblDeleteMessage.Text = "Permanent deletion is allowed only when no linked records exist.";

            chkShowInactiveStudents = new CheckBox
            {
                Text = "Show inactive students",
                AutoSize = true,
                Checked = false,
                Font = new Font("Segoe UI", 9F),
                Margin = new Padding(10, 5, 3, 0)
            };
            container.Controls.Add(chkShowInactiveStudents, 0, 1);
            chkShowInactiveStudents.CheckedChanged += (sender, args) =>
                LoadStudents(txtSearchName.Text.Trim(), txtSearchId.Text.Trim());

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = false,
                Padding = new Padding(6, 4, 2, 0)
            };
            container.Controls.Add(buttons, 0, 2);
            btnDeactivateStudent = new Button
            {
                Text = "Deactivate Student",
                Width = 151,
                Height = 36,
                Enabled = false,
                Font = new Font("Segoe UI", 9F)
            };
            btnReactivateStudent = new Button
            {
                Text = "Reactivate Student",
                Width = 146,
                Height = 36,
                Enabled = false,
                Font = new Font("Segoe UI", 9F)
            };
            lblStudentStatus = new Label
            {
                AutoSize = true,
                Text = "No student selected",
                Margin = new Padding(10, 11, 0, 0),
                Font = new Font("Segoe UI", 9F)
            };
            buttons.Controls.Add(btnDeactivateStudent);
            buttons.Controls.Add(btnReactivateStudent);
            buttons.Controls.Add(lblStudentStatus);
            btnDeactivateStudent.Click += (sender, args) => DeactivateSelectedStudent();
            btnReactivateStudent.Click += (sender, args) => ReactivateSelectedStudent();
        }

        private void UpdateStudentStatusActions(DataGridViewRow row)
        {
            bool active = ReadCell(row, "IsActive") != "False" &&
                          ReadCell(row, "IsActive") != "0";
            string status = ReadCell(row, "StudentStatus");
            string note = ReadCell(row, "DeactivationReason");
            if (lblStudentStatus != null)
            {
                lblStudentStatus.Text = active ? "Status: Active" :
                    "Status: " + (status.Length > 0 ? status : "Inactive") +
                    (note.Length > 0 ? " (" + note + ")" : "");
            }
            if (btnDeactivateStudent != null) btnDeactivateStudent.Enabled = active;
            if (btnReactivateStudent != null) btnReactivateStudent.Enabled = !active;
        }

        private void DeactivateSelectedStudent()
        {
            if (selectedStudentId <= 0)
            {
                MessageBox.Show("Select a student to deactivate first.");
                return;
            }
            int studentId = selectedStudentId;
            using (Form dialog = new Form
            {
                Text = "Deactivate Student " + studentId,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(465, 265)
            })
            {
                Label instruction = new Label
                {
                    Text = "Choose why the student is leaving. Records and payments will be preserved.",
                    Location = new Point(20, 18), Size = new Size(425, 40),
                    Font = new Font("Segoe UI", 9F)
                };
                Label reasonLabel = new Label
                {
                    Text = "Reason *", Location = new Point(20, 68), AutoSize = true
                };
                ComboBox reasons = new ComboBox
                {
                    Location = new Point(20, 90), Width = 425,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 10F)
                };
                reasons.Items.AddRange(new object[] {
                    "Dropped Out", "Stopped Attending", "Transferred", "Other" });
                reasons.SelectedIndex = 0;
                Label notesLabel = new Label
                {
                    Text = "Additional explanation (optional)",
                    Location = new Point(20, 127), AutoSize = true
                };
                TextBox notes = new TextBox
                {
                    Location = new Point(20, 149), Size = new Size(425, 47),
                    Multiline = true, MaxLength = 300, ScrollBars = ScrollBars.Vertical
                };
                Button confirm = new Button
                {
                    Text = "Deactivate", Location = new Point(231, 215),
                    Width = 106, Height = 34, DialogResult = DialogResult.OK
                };
                Button cancel = new Button
                {
                    Text = "Cancel", Location = new Point(346, 215),
                    Width = 99, Height = 34, DialogResult = DialogResult.Cancel
                };
                dialog.Controls.AddRange(new Control[] {
                    instruction, reasonLabel, reasons, notesLabel, notes, confirm, cancel });
                dialog.AcceptButton = confirm;
                dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                if (MessageBox.Show("Deactivate student #" + studentId +
                    " as " + reasons.SelectedItem + "?\n\n" +
                    "Enrollment, payment, and receipt records will NOT be deleted.",
                    "Confirm Deactivation", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) != DialogResult.Yes) return;
                try
                {
                    int result = studentController.DeactivateStudent(studentId,
                        Convert.ToString(reasons.SelectedItem), notes.Text,
                        EduVanceSession.Username);
                    if (result == 0)
                    {
                        MessageBox.Show("Student not found or already inactive.");
                        return;
                    }
                    MessageBox.Show("Student deactivated. The reason and date have been saved.\n" +
                        "Enrollment and payment history remain unchanged.");
                    if (!chkShowInactiveStudents.Checked)
                        chkShowInactiveStudents.Checked = true;
                    else
                        LoadStudents(txtSearchName.Text.Trim(), txtSearchId.Text.Trim());
                    SelectStudentRow(studentId);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Unable to deactivate student:\n" + ex.Message);
                }
            }
        }

        private void ReactivateSelectedStudent()
        {
            if (selectedStudentId <= 0)
            {
                MessageBox.Show("Select an inactive student first.");
                return;
            }
            int studentId = selectedStudentId;
            if (MessageBox.Show("Reactivate student #" + studentId + "?\n\n" +
                "This makes the student active again, but does not create a new enrollment.",
                "Confirm Reactivation", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                int result = studentController.ReactivateStudent(studentId,
                    EduVanceSession.Username);
                if (result == 0)
                {
                    MessageBox.Show("Student not found or already active.");
                    return;
                }
                MessageBox.Show("Student reactivated. Status change saved in history.");
                LoadStudents(txtSearchName.Text.Trim(), txtSearchId.Text.Trim());
                SelectStudentRow(studentId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to reactivate student:\n" + ex.Message);
            }
        }

        private void SelectStudentRow(int studentId)
        {
            foreach (DataGridViewRow row in dgvStudents.Rows)
            {
                if (!row.IsNewRow && ReadCell(row, "StudentID") == studentId.ToString())
                {
                    row.Selected = true;
                    dgvStudents.CurrentCell = row.Cells["StudentID"];
                    dgvStudents_SelectionChanged(dgvStudents, EventArgs.Empty);
                    return;
                }
            }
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
            txtMiddleName = NewField(75);
            txtLastName = NewField(75);
            txtStreetAddress = NewField(150);
            txtBarangay = NewField(100);
            txtCityMunicipality = NewField(100);
            txtProvince = NewField(100);
            txtPostalCode = NewField(15);
            txtGuardianName = NewField(150);
            txtGuardianRelationship = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F),
                IntegralHeight = false,
                Margin = new Padding(4, 8, 4, 6)
            };
            txtGuardianRelationship.Items.AddRange(new object[] {
                "Mother", "Father", "Grandmother", "Grandfather", "Aunt", "Uncle",
                "Brother", "Sister", "Legal Guardian", "Other"
            });
            txtOtherRelationship = NewField(50);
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
            AddEditorRow(layout, "Middle Name (optional)", txtMiddleName, 48);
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
            guardianLayout = layout;
            otherRelationshipRow = layout.RowCount;
            AddEditorRow(layout, "Specify Relationship *", txtOtherRelationship, 48);
            txtGuardianRelationship.SelectedIndexChanged += (sender, args) =>
                UpdateOtherRelationshipVisibility();
            UpdateOtherRelationshipVisibility();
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
            txtMiddleName.TextChanged += (sender, args) => UpdateCalculatedFields();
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
            txtFullName.Text = String.Join(" ", new[] {
                    txtFirstName.Text.Trim(), txtMiddleName.Text.Trim(), txtLastName.Text.Trim()
                }.Where(part => part.Length > 0).ToArray());

            List<string> address = new List<string>();
            AddIfEntered(address, txtStreetAddress.Text);
            AddIfEntered(address, txtBarangay.Text);
            AddIfEntered(address, txtCityMunicipality.Text);
            AddIfEntered(address, txtProvince.Text);
            AddIfEntered(address, txtPostalCode.Text);
            if (address.Count > 0)
                txtaddress.Text = String.Join(", ", address.ToArray());
        }

        private void UpdateOtherRelationshipVisibility()
        {
            if (guardianLayout == null || txtOtherRelationship == null) return;
            bool isOther = txtGuardianRelationship.SelectedItem != null &&
                txtGuardianRelationship.SelectedItem.ToString() == "Other";
            guardianLayout.RowStyles[otherRelationshipRow].Height = isOther ? 48 : 0;
            txtOtherRelationship.Visible = isOther;
            foreach (Control ctl in guardianLayout.Controls)
            {
                if (guardianLayout.GetRow(ctl) == otherRelationshipRow &&
                    ctl != txtOtherRelationship) ctl.Visible = isOther;
            }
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
                "FirstName", "MiddleName", "LastName", "StreetAddress", "Barangay",
                "CityMunicipality", "Province", "PostalCode",
                "GuardianName", "GuardianRelationship", "GuardianContactNumber",
                "IsActive", "DeactivationReason", "DeactivatedAt"
            };
            foreach (string name in names)
                if (dgvStudents.Columns.Contains(name))
                    dgvStudents.Columns[name].Visible = false;
        }
    }
}
