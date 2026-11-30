using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Login_UI
{
    public partial class PaymentModuleUI
    {
        private Label lblFeeChoice;
        private Label lblFeePreview;
        private ComboBox cmbFeeChoice;
        private FeeBalances currentFeeBalances;

        private void InitializeFeeAllocation()
        {
            txtDescription.Multiline = true;
            txtDescription.ScrollBars = ScrollBars.Vertical;
            txtDescription.BackColor = Color.White;
            txtDescription.ForeColor = Color.Black;

            lblFeeChoice = new Label
            {
                Name = "lblFeeChoice", Text = "Apply Payment To",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cmbFeeChoice = new ComboBox
            {
                Name = "cmbFeeChoice",
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 10F),
                Margin = new Padding(5, 8, 5, 0)
            };
            cmbFeeChoice.Items.AddRange(new object[]
            {
                "Auto (Tuition → Miscellaneous → Other)",
                "Tuition", "Miscellaneous", "Other"
            });
            cmbFeeChoice.SelectedIndex = 0;
            lblFeePreview = new Label
            {
                Name="lblFeePreview",
                AutoSize=false,
                Dock=DockStyle.Fill,
                ForeColor=Color.FromArgb(45,85,150),
                Font=new Font("Segoe UI",9F),
                TextAlign=ContentAlignment.MiddleLeft
            };

            // This partial form retains the original Designer-generated payment controls.
            tblPayment.SuspendLayout();
            tblPayment.RowCount = 9;
            tblPayment.RowStyles.Clear();
            for (int i=0;i<4;i++)
                tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute,54F));
            tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute,46F));
            tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute,46F));
            tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute,46F));
            tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute,55F));
            tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute, 130F));

            tblPayment.AutoScroll = true;

            tblPayment.SetRow(lblDescription,8);
            tblPayment.SetRow(txtDescription,8);
            tblPayment.Controls.Add(lblFeeChoice,0,6);
            tblPayment.Controls.Add(cmbFeeChoice,1,6);
            tblPayment.SetColumnSpan(lblFeePreview,2);
            tblPayment.Controls.Add(lblFeePreview,0,7);
            tblPayment.ResumeLayout(true);

            cmbFeeChoice.SelectedIndexChanged += (s,e) => RefreshFeePreview();
            txtAmount.TextChanged += (s,e) => RefreshFeePreview();
            RefreshFeePreview();
        }

        private string SelectedFeeCategory()
        {
            string text = cmbFeeChoice == null ? "" : cmbFeeChoice.Text;
            if (text == "Tuition" || text == "Miscellaneous" || text == "Other")
                return text;
            return "Auto";
        }

        private void RefreshFeeBalances()
        {
            currentFeeBalances = null;
            if (assessmentId > 0)
            {
                using (SqlConnection connection = GetConnection())
                {
                    connection.Open();
                    currentFeeBalances = PaymentAllocationService.GetBalances(
                        connection,null,assessmentId);
                }
            }
            RefreshFeePreview();
        }

        private void RefreshFeePreview()
        {
            if (lblFeePreview == null) return;
            if (currentFeeBalances == null)
            {
                lblFeePreview.Text = "Select a student with an assessment to view fee allocation.";
                return;
            }
            FeeBalances b = currentFeeBalances;
            string summary = "Available: Tuition " + Money(b.TuitionRemaining)
                + " | Misc " + Money(b.MiscRemaining)
                + " | Other " + Money(b.OtherRemaining);
            decimal amount;
            if (Decimal.TryParse(txtAmount.Text.Trim(),NumberStyles.Number,
                CultureInfo.InvariantCulture,out amount) && amount > 0m)
            {
                string selected = SelectedFeeCategory();
                if (selected == "Auto")
                {
                    decimal t = Math.Min(amount,b.TuitionRemaining);
                    decimal m = Math.Min(amount-t,b.MiscRemaining);
                    decimal o = Math.Min(amount-t-m,b.OtherRemaining);
                    decimal left = amount-t-m-o;
                    summary += "\nThis payment: Tuition " + Money(t)
                        + " | Misc " + Money(m) + " | Other " + Money(o)
                        + (left>0m ? " (EXCEEDS DUES)" : "");
                }
                else
                    summary += "\nThis payment: " + Money(amount) + " to " + selected;
            }
            if (b.UnclassifiedHistoricalPaid > 0m)
                summary += "\nOlder payments: historical category unavailable; balances estimated by priority.";
            lblFeePreview.Text = summary;
        }
    }
}
