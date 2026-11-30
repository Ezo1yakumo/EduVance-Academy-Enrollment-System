using System;
using System.Windows.Forms;
using System.Data.SqlClient;


namespace Login_UI
{
    public partial class EnrollmentModuleUI : Form
    {
        public EnrollmentModuleUI()
        {
            InitializeComponent();

            SetupEnrollmentRecords();

            // Keep your other existing constructor code here.
        
        // sample dropdown values
        cmbSchoolYear.Items.AddRange(new object[]
            {
                "2026-2027",
                "2027-2028",
                "2028-2029"
            });

            cmbGradeLevel.Items.AddRange(new object[]
            {
                "Grade 7",
                "Grade 8",
                "Grade 9",
                "Grade 10",
                "Grade 11",
                "Grade 12"
            });

            // Available sections are loaded from SQL based on year, grade, and capacity.

            cmbEnrollmentType.Items.AddRange(new object[]
            {
                "New Student",
                "Old Student",
                "Transferee"
            });

            cmbEnrollmentStatus.Items.AddRange(new object[]
            {
                "Pending",
                "Approved",
                "Rejected"
            });

            if (cmbSchoolYear.Items.Count > 0) cmbSchoolYear.SelectedIndex = 0;
            if (cmbGradeLevel.Items.Count > 0) cmbGradeLevel.SelectedIndex = 0;
            if (cmbSection.Items.Count > 0) cmbSection.SelectedIndex = 0;
            if (cmbEnrollmentType.Items.Count > 0) cmbEnrollmentType.SelectedIndex = 0;
            if (cmbEnrollmentStatus.Items.Count > 0) cmbEnrollmentStatus.SelectedIndex = 0;

            SetupSectionCapacityUI();
            SetupEnrollmentRequirementsUI();
        }


        private void btnFindStudent_Click(object sender, EventArgs e)
        {
            int studentId;

            // Check if Student ID is valid
            if (!int.TryParse(txtStudentID.Text.Trim(), out studentId)
                || studentId <= 0)
            {
                MessageBox.Show(
                    "Please enter a valid Student ID.");
                return;
            }

            try
            {
                // Search student from EduVance database
                using (SqlConnection connection =
                    new SqlConnection(DatabaseConnection.ConnectionString))
                {
                    connection.Open();

                    string sql = @"
                SELECT FullName
                FROM dbo.Students
                WHERE StudentID = @StudentID";

                    using (SqlCommand command =
                        new SqlCommand(sql, connection))
                    {
                        command.Parameters.Add(
                            "@StudentID", System.Data.SqlDbType.Int)
                            .Value = studentId;

                        object result = command.ExecuteScalar();

                        if (result != null && result != DBNull.Value)
                        {
                            string fullName = result.ToString();

                            // Display the selected student in the form
                            groupBoxForm.Text =
                                "Enrollment Form - " + fullName;

                            MessageBox.Show(
                                "Student Found!\n\n" +
                                "Student ID: " + studentId + "\n" +
                                "Full Name: " + fullName,
                                "Student Information",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                        else
                        {
                            groupBoxForm.Text = "Enrollment Form";

                            MessageBox.Show(
                                "Student ID not found in the database.",
                                "Student Not Found",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Database Error:\n" + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            int studentId;
            if (!int.TryParse(txtStudentID.Text.Trim(), out studentId) || studentId <= 0)
            {
                MessageBox.Show("Enter a valid Student ID.");
                return;
            }

            string schoolYear = cmbSchoolYear.Text.Trim();
            string gradeLevel = cmbGradeLevel.Text.Trim();
            string enrollmentType = cmbEnrollmentType.Text.Trim();
            string enrollmentStatus = cmbEnrollmentStatus.Text.Trim();
            if (schoolYear == "" || gradeLevel == "" || enrollmentType == "" ||
                enrollmentStatus == "" || cmbSection.SelectedIndex < 0)
            {
                MessageBox.Show("Complete the enrollment fields and select an available section.");
                return;
            }

            int sectionId;
            if (!int.TryParse(Convert.ToString(cmbSection.SelectedValue), out sectionId))
            {
                MessageBox.Show("Choose an available section from the dropdown.");
                return;
            }

            if (string.Equals(enrollmentStatus, "Approved", StringComparison.OrdinalIgnoreCase) &&
                (chkForm127.CheckState != CheckState.Checked ||
                 chkGoodMoral.CheckState != CheckState.Checked))
            {
                MessageBox.Show("Form 127 and Good Moral Certificate must both be submitted before approval.",
                    "Missing Requirements", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Enroll this student in the selected section?",
                "Confirm Enrollment", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                SectionCapacityService.SaveEnrollment(studentId, schoolYear, gradeLevel,
                    sectionId, dtpEnrollmentDate.Value.Date, enrollmentType, enrollmentStatus,
                    chkForm127.CheckState == CheckState.Checked,
                    chkGoodMoral.CheckState == CheckState.Checked, EduVanceSession.Username);
                MessageBox.Show("Student enrolled successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshEnrollmentRecords();
                LoadAvailableSections();
                ResetRequirementsEditor();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to save enrollment:\n" + ex.Message,
                    "Enrollment", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LoadAvailableSections();
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtSearchStudent.Clear();
            txtSearchID.Clear();
            txtStudentID.Clear();

            if (cmbSchoolYear.Items.Count > 0) cmbSchoolYear.SelectedIndex = 0;
            if (cmbGradeLevel.Items.Count > 0) cmbGradeLevel.SelectedIndex = 0;
            if (cmbSection.Items.Count > 0) cmbSection.SelectedIndex = 0;
            if (cmbEnrollmentType.Items.Count > 0) cmbEnrollmentType.SelectedIndex = 0;
            if (cmbEnrollmentStatus.Items.Count > 0) cmbEnrollmentStatus.SelectedIndex = 0;

            dtpEnrollmentDate.Value = DateTime.Now;
            LoadAvailableSections();
        }

        private void btnYes_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Confirmed.");
        }

        private void btnNo_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Cancelled.");
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Open Dashboard here.");
        }

        private void btnStudents_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Open Students here.");
        }

        private void btnEnrollment_Click(object sender, EventArgs e)
        {
            MessageBox.Show("You are already in Enrollment Module.");
        }

        private void btnAssessment_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Open Assessment here.");
        }

        private void btnPayments_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Open Payments here.");
        }

        private void btnReports_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Open Reports here.");
        }
    }
}