using System;
using System.Drawing;
using System.Windows.Forms;

namespace Login_UI
{
    public partial class EnrollmentModuleUI
    {
        private CheckBox chkForm127;
        private CheckBox chkGoodMoral;
        private Button btnUpdateRequirements;
        private Label lblRequirementsRecord;
        private int selectedRequirementsEnrollmentId;

        private void SetupEnrollmentRequirementsUI()
        {
            // Reuse the existing row above Save/Clear and preserve the Designer file.
            // SectionCapacityUI previously put its availability label into this row.
            tblForm.Controls.Remove(lblSectionAvailability);

            var panel = new TableLayoutPanel();
            panel.Name = "pnlEnrollmentRequirements";
            panel.ColumnCount = 1;
            panel.RowCount = 3;
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0);
            panel.Padding = new Padding(3, 0, 3, 0);
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 51));

            lblSectionAvailability.Dock = DockStyle.Fill;
            panel.Controls.Add(lblSectionAvailability, 0, 0);

            var checks = new FlowLayoutPanel();
            checks.Dock = DockStyle.Fill;
            checks.WrapContents = true;
            checks.Margin = new Padding(0);

            chkForm127 = new CheckBox();
            chkForm127.Text = "Form 127 submitted";
            chkForm127.AutoSize = true;
            chkForm127.ThreeState = true;
            chkForm127.Margin = new Padding(2, 6, 16, 1);
            chkForm127.CheckState = CheckState.Unchecked;

            chkGoodMoral = new CheckBox();
            chkGoodMoral.Text = "Good Moral submitted";
            chkGoodMoral.AutoSize = true;
            chkGoodMoral.ThreeState = true;
            chkGoodMoral.Margin = new Padding(2, 6, 0, 1);
            chkGoodMoral.CheckState = CheckState.Unchecked;

            var tips = new ToolTip();
            tips.SetToolTip(chkForm127, "Checked = Submitted; unchecked = Missing; dash = historical status not recorded.");
            tips.SetToolTip(chkGoodMoral, "Checked = Submitted; unchecked = Missing; dash = historical status not recorded.");
            checks.Controls.Add(chkForm127);
            checks.Controls.Add(chkGoodMoral);
            panel.Controls.Add(checks, 0, 1);

            var footer = new FlowLayoutPanel();
            footer.Dock = DockStyle.Fill;
            footer.WrapContents = false;
            footer.Margin = new Padding(0);
            footer.AutoScroll = true;

            btnUpdateRequirements = new Button();
            btnUpdateRequirements.Text = "Update Requirements";
            btnUpdateRequirements.AutoSize = true;
            btnUpdateRequirements.Enabled = false;
            btnUpdateRequirements.Visible = string.Equals(EduVanceSession.Role, "Admin",
                StringComparison.OrdinalIgnoreCase);
            btnUpdateRequirements.Margin = new Padding(0, 4, 7, 0);
            btnUpdateRequirements.Click += (s, e) => UpdateSelectedRequirements();

            lblRequirementsRecord = new Label();
            lblRequirementsRecord.Text = "Both documents required for approval.";
            lblRequirementsRecord.AutoSize = true;
            lblRequirementsRecord.Font = new Font("Segoe UI", 8.5F);
            lblRequirementsRecord.ForeColor = Color.DimGray;
            lblRequirementsRecord.Margin = new Padding(0, 13, 0, 0);
            footer.Controls.Add(btnUpdateRequirements);
            footer.Controls.Add(lblRequirementsRecord);
            panel.Controls.Add(footer, 0, 2);

            tblForm.RowStyles[7].SizeType = SizeType.Absolute;
            tblForm.RowStyles[7].Height = 114;
            tblForm.AutoScroll = true;
            tblForm.Controls.Add(panel, 0, 7);
            tblForm.SetColumnSpan(panel, 2);

            // Records code already copies the Student ID on a double-click.
            // Load requirement flags from that exact enrollment record ID here.
            dgvEnrollmentRecords.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0 || !dgvEnrollmentRecords.Columns.Contains("EnrollmentID")) return;
                object value = dgvEnrollmentRecords.Rows[e.RowIndex].Cells["EnrollmentID"].Value;
                if (value == null || value == DBNull.Value) return;
                try
                {
                    LoadExistingEnrollmentRequirements(Convert.ToInt32(value));
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not load requirements:\n" + ex.Message,
                        "Enrollment Requirements", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            btnClear.Click += (s, e) => ResetRequirementsEditor();
            txtStudentID.TextChanged += (s, e) =>
            {
                if (selectedRequirementsEnrollmentId > 0)
                    ResetRequirementsEditor();
            };
        }

        private void LoadExistingEnrollmentRequirements(int enrollmentId)
        {
            EnrollmentRequirementRecord record = EnrollmentRequirementsService.Get(enrollmentId);
            selectedRequirementsEnrollmentId = record.EnrollmentID;
            chkForm127.CheckState = ToCheckState(record.Form127Submitted);
            chkGoodMoral.CheckState = ToCheckState(record.GoodMoralSubmitted);
            btnUpdateRequirements.Enabled = true;
            lblRequirementsRecord.Text = "Updating enrollment #" + enrollmentId;
        }

        private static CheckState ToCheckState(bool? value)
        {
            return !value.HasValue ? CheckState.Indeterminate :
                (value.Value ? CheckState.Checked : CheckState.Unchecked);
        }

        private static bool? ToNullableBoolean(CheckState state)
        {
            if (state == CheckState.Indeterminate) return null;
            return state == CheckState.Checked;
        }

        private void ResetRequirementsEditor()
        {
            selectedRequirementsEnrollmentId = 0;
            chkForm127.CheckState = CheckState.Unchecked;
            chkGoodMoral.CheckState = CheckState.Unchecked;
            btnUpdateRequirements.Enabled = false;
            lblRequirementsRecord.Text = "Both documents required for approval.";
        }

        private void UpdateSelectedRequirements()
        {
            if (selectedRequirementsEnrollmentId <= 0)
            {
                MessageBox.Show("Double-click an existing enrollment record first.");
                return;
            }
            bool? form127 = ToNullableBoolean(chkForm127.CheckState);
            bool? goodMoral = ToNullableBoolean(chkGoodMoral.CheckState);
            if (MessageBox.Show("Update requirements for enrollment #" +
                selectedRequirementsEnrollmentId + "?", "Confirm Requirements",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                if (!string.Equals(EduVanceSession.Role, "Admin",
                    StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Only Admin can update enrollment requirements.");
                EnrollmentRequirementsService.Update(selectedRequirementsEnrollmentId,
                    form127, goodMoral, EduVanceSession.Username);
                MessageBox.Show("Requirement status updated successfully.", "Enrollment Requirements",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshEnrollmentRecords();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not update requirements:\n" + ex.Message,
                    "Enrollment Requirements", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
