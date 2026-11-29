using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Login_UI
{
    public partial class EnrollmentModuleUI
    {
        private Button btnManageSections;
        private Label lblSectionAvailability;
        private bool sectionOptionsLoading;

        private void SetupSectionCapacityUI()
        {
            cmbSchoolYear.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbGradeLevel.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSection.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSection.DataSource = null;
            cmbSection.Items.Clear(); // Remove hardcoded choices: use configured SQL sections only.

            lblSectionAvailability = new Label();
            lblSectionAvailability.Text = "Select the school year and grade to view available sections.";
            lblSectionAvailability.Font = new Font("Segoe UI", 9F);
            lblSectionAvailability.ForeColor = Color.DimGray;
            lblSectionAvailability.Dock = DockStyle.Fill;
            lblSectionAvailability.TextAlign = ContentAlignment.MiddleLeft;
            lblSectionAvailability.AutoEllipsis = true;
            tblForm.Controls.Add(lblSectionAvailability, 0, 7);
            tblForm.SetColumnSpan(lblSectionAvailability, 2);

            btnManageSections = new Button();
            btnManageSections.Text = "Manage Sections";
            btnManageSections.Size = new Size(170, 38);
            btnManageSections.Font = new Font("Segoe UI", 10F);
            btnManageSections.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnManageSections.Visible = string.Equals(
                EduVanceSession.Role, "Admin", StringComparison.OrdinalIgnoreCase);
            pnlHeader.Controls.Add(btnManageSections);
            PositionManageSectionsButton();
            pnlHeader.Resize += (s, e) => PositionManageSectionsButton();

            btnManageSections.Click += (s, e) =>
            {
                using (SectionMaintenanceForm form = new SectionMaintenanceForm(
                    cmbSchoolYear.Text, cmbGradeLevel.Text))
                {
                    form.ShowDialog(this);
                }
                LoadAvailableSections();
                RefreshEnrollmentRecords();
            };

            cmbSchoolYear.SelectedIndexChanged += (s, e) => LoadAvailableSections();
            cmbGradeLevel.SelectedIndexChanged += (s, e) => LoadAvailableSections();
            Shown += (s, e) => LoadAvailableSections();
        }

        private void PositionManageSectionsButton()
        {
            btnManageSections.Location = new Point(
                Math.Max(0, pnlHeader.ClientSize.Width - btnManageSections.Width - 8), 5);
        }

        private void LoadAvailableSections()
        {
            if (sectionOptionsLoading || cmbSchoolYear.SelectedIndex < 0 ||
                cmbGradeLevel.SelectedIndex < 0) return;
            sectionOptionsLoading = true;
            try
            {
                DataTable sections = SectionCapacityService.GetAvailableSections(
                    cmbSchoolYear.Text.Trim(), cmbGradeLevel.Text.Trim());
                cmbSection.DataSource = null;
                cmbSection.DisplayMember = "DisplayText";
                cmbSection.ValueMember = "SectionID";
                cmbSection.DataSource = sections;
                cmbSection.SelectedIndex = -1; // Require an explicit choice.
                lblSectionAvailability.Text = sections.Rows.Count == 0
                    ? "No open sections with available slots. Ask an admin to configure a section."
                    : "Select a section. Remaining slots are shown beside its name.";
            }
            catch (Exception ex)
            {
                cmbSection.DataSource = null;
                cmbSection.Items.Clear();
                lblSectionAvailability.Text = "Section availability could not be loaded.";
                MessageBox.Show("Could not load section availability:\n" + ex.Message,
                    "Sections", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { sectionOptionsLoading = false; }
        }
    }
}
