using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace Login_UI
{
    // Add this file to the EXISTING WinForms UI project.
    // It uses controls already present on the existing Dashboard form.
    public partial class Dashboard
    {
        private ComboBox dashboardSchoolYearCombo;
        private Label dashboardSchoolYearLabel;
        private bool dashboardSchoolYearsLoading;

        private void InitializeDashboardSchoolYearFilter()
        {
            dashboardSchoolYearLabel = new Label
            {
                Name = "dashboardSchoolYearLabel",
                Text = "School Year",
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 48, 60),
                BackColor = Color.Transparent
            };

            dashboardSchoolYearCombo = new ComboBox
            {
                Name = "dashboardSchoolYearCombo",
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F),
                Width = 160,
                Height = 28
            };

            pnlHeader.Controls.Add(dashboardSchoolYearLabel);
            pnlHeader.Controls.Add(dashboardSchoolYearCombo);

            Action positionControls = () =>
            {
                dashboardSchoolYearCombo.Location = new Point(
                    Math.Max(125, pnlHeader.ClientSize.Width - dashboardSchoolYearCombo.Width - 16),
                    16);
                dashboardSchoolYearLabel.Location = new Point(
                    Math.Max(8, dashboardSchoolYearCombo.Left - 100),
                    20);
            };
            pnlHeader.Resize += (s, e) => positionControls();
            positionControls();

            dashboardSchoolYearCombo.SelectedIndexChanged += (s, e) =>
            {
                if (!dashboardSchoolYearsLoading)
                {
                    RefreshDashboardForSelectedSchoolYear();
                }
            };

            this.Shown += (s, e) => LoadDashboardSchoolYears();
        }

        private void LoadDashboardSchoolYears()
        {
            if (dashboardSchoolYearCombo == null) return;

            string previouslySelected = dashboardSchoolYearCombo.SelectedItem as string;
            dashboardSchoolYearsLoading = true;
            try
            {
                dashboardSchoolYearCombo.Items.Clear();
                dashboardSchoolYearCombo.Items.Add("All School Years");

                using (SqlConnection connection =
                    new SqlConnection(DatabaseConnection.ConnectionString))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT DISTINCT LTRIM(RTRIM(SchoolYear)) AS SchoolYear
                    FROM dbo.Enrollments
                    WHERE SchoolYear IS NOT NULL
                      AND LTRIM(RTRIM(SchoolYear)) <> ''
                    ORDER BY SchoolYear DESC;", connection))
                {
                    connection.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            dashboardSchoolYearCombo.Items.Add(
                                Convert.ToString(reader["SchoolYear"]));
                        }
                    }
                }

                int oldIndex = previouslySelected == null ? -1 :
                    dashboardSchoolYearCombo.Items.IndexOf(previouslySelected);

                // First opening: latest stored school year, or All when empty.
                dashboardSchoolYearCombo.SelectedIndex = oldIndex >= 0
                    ? oldIndex
                    : (dashboardSchoolYearCombo.Items.Count > 1 ? 1 : 0);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to load school years:\n" + ex.Message,
                    "Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                dashboardSchoolYearsLoading = false;
            }
        }

        private void RefreshDashboardForSelectedSchoolYear()
        {
            if (dashboardSchoolYearCombo == null ||
                dashboardSchoolYearCombo.SelectedItem == null)
            {
                return;
            }

            string year = Convert.ToString(dashboardSchoolYearCombo.SelectedItem);
            if (year == "All School Years") year = "";

            try
            {
                using (SqlConnection connection =
                    new SqlConnection(DatabaseConnection.ConnectionString))
                {
                    connection.Open();

                    // Count unique enrolled students, including pending enrollments.
                    // Count enrollment records and active sections for the selected school year.
                    using (SqlCommand command = new SqlCommand(@"
                    
                    SELECT
                        COUNT(DISTINCT e.StudentID) AS TotalStudents,
                        COUNT(*) AS TotalEnrollments,
                        COUNT(DISTINCT CASE
                            WHEN sec.IsActive = 1 THEN e.SectionID
                        END) AS ActiveSections
                    FROM dbo.Enrollments e
                    INNER JOIN dbo.Students s
                        ON e.StudentID = s.StudentID
                    LEFT JOIN dbo.Sections sec
                        ON e.SectionID = sec.SectionID
                    WHERE s.IsActive = 1
                        AND (@SchoolYear = '' OR e.SchoolYear = @SchoolYear);
                                        ",
                        connection))
                    {
                        command.Parameters.Add("@SchoolYear", SqlDbType.NVarChar, 30)
                            .Value = year;
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                lblTotalStudentsValue.Text =
                                    Convert.ToString(reader["TotalStudents"]);
                                lblTotalEnrollmentsValue.Text =
                                    Convert.ToString(reader["TotalEnrollments"]);
                                lblActiveSectionsValue.Text =
                                    Convert.ToString(reader["ActiveSections"]);
                            }
                        }
                    }

                    // Show only active students for the selected school year.
                    // Inactive students remain saved in the database.
                    using (SqlDataAdapter adapter = new SqlDataAdapter(@"
                        SELECT
                          e.EnrollmentID AS [Enrollment ID],
                          s.StudentID AS [Student ID],
                          s.FullName AS [Student Name],
                          e.SchoolYear AS [School Year],
                          e.GradeLevel AS [Grade Level],
                          COALESCE(sec.SectionName, 'Unassigned') AS [Section],
                          e.EnrollmentStatus AS [Status],
                          e.EnrollmentDate AS [Enrollment Date]
                        FROM dbo.Enrollments e
                        INNER JOIN dbo.Students s
                          ON e.StudentID = s.StudentID
                        LEFT JOIN dbo.Sections sec
                          ON e.SectionID = sec.SectionID       
                        WHERE s.IsActive = 1
                          AND (@SchoolYear = '' OR e.SchoolYear = @SchoolYear)
                        ORDER BY e.EnrollmentDate DESC, e.EnrollmentID DESC;
                        ",
                        connection))
                    {
                        adapter.SelectCommand.Parameters.Add(
                            "@SchoolYear", SqlDbType.NVarChar, 30).Value = year;
                        DataTable records = new DataTable();
                        adapter.Fill(records);
                        dgvEnrollmentOverview.DataSource = records;
                        dgvEnrollmentOverview.ClearSelection();
                        if (dgvEnrollmentOverview.Columns.Contains("Enrollment Date"))
                        {
                            dgvEnrollmentOverview.Columns["Enrollment Date"]
                                .DefaultCellStyle.Format = "MMM dd, yyyy";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                refreshTimer.Stop();
                MessageBox.Show("Unable to refresh Dashboard:\n" + ex.Message,
                    "Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
