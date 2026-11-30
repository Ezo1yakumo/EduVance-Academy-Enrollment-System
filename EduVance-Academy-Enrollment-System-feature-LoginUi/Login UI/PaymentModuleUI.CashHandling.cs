using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Login_UI
{
    public partial class PaymentModuleUI
    {
        private Label lblCashTendered;
        private Label lblCashChange;
        private TextBox txtCashTendered;
        private TextBox txtCashChange;

        private void InitializeCashHandling()
        {
            lblCashTendered = new Label
            {
                Name = "lblCashTendered",
                Text = "Cash Received",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            lblCashChange = new Label
            {
                Name = "lblCashChange",
                Text = "Change to Return",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            txtCashTendered = new TextBox
            {
                Name = "txtCashTendered",
                Font = new Font("Segoe UI", 11F),
                Dock = DockStyle.Top,
                Margin = new Padding(5, 10, 5, 0)
            };
            txtCashChange = new TextBox
            {
                Name = "txtCashChange",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Dock = DockStyle.Top,
                Margin = new Padding(5, 10, 5, 0),
                ReadOnly = true,
                TabStop = false
            };

            // Add cash-only rows without modifying the WinForms Designer file.
            tblPayment.SuspendLayout();
            tblPayment.RowCount = 7;
            tblPayment.RowStyles.Clear();
            for (int i = 0; i < 4; i++)
                tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            tblPayment.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            tblPayment.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tblPayment.SetRow(lblDescription, 6);
            tblPayment.SetRow(txtDescription, 6);
            tblPayment.Controls.Add(lblCashTendered, 0, 4);
            tblPayment.Controls.Add(txtCashTendered, 1, 4);
            tblPayment.Controls.Add(lblCashChange, 0, 5);
            tblPayment.Controls.Add(txtCashChange, 1, 5);
            tblPayment.ResumeLayout(true);

            txtAmount.TextChanged += (s, e) => RefreshCashChange();
            txtCashTendered.TextChanged += (s, e) => RefreshCashChange();
            cmbMethod.SelectedIndexChanged += (s, e) => UpdateCashInputs();
            UpdateCashInputs();
        }

        private void UpdateCashInputs()
        {
            if (txtCashTendered == null) return;
            bool isCash = cmbMethod.Text.Equals("Cash", StringComparison.OrdinalIgnoreCase);
            lblReference.Text = isCash ? "Reference (optional)" : "Reference Number *";
            txtCashTendered.ReadOnly = !CanProcessPayment();
            lblCashTendered.Visible = isCash;
            lblCashChange.Visible = isCash;
            txtCashTendered.Visible = isCash;
            txtCashChange.Visible = isCash;
            tblPayment.RowStyles[4].Height = isCash ? 46F : 0F;
            tblPayment.RowStyles[5].Height = isCash ? 46F : 0F;
            RefreshCashChange();
            tblPayment.PerformLayout();
        }

        private void RefreshCashChange()
        {
            if (txtCashChange == null) return;
            txtCashChange.Text = "—";
            if (!cmbMethod.Text.Equals("Cash", StringComparison.OrdinalIgnoreCase))
                return;
            decimal payment;
            decimal received;
            if (!decimal.TryParse(txtAmount.Text.Trim(), NumberStyles.Number,
                    CultureInfo.InvariantCulture, out payment)
                || payment <= 0m
                || !decimal.TryParse(txtCashTendered.Text.Trim(), NumberStyles.Number,
                    CultureInfo.InvariantCulture, out received)
                || received < 0m)
                return;

            txtCashChange.Text = received < payment
                ? "Insufficient cash"
                : Money(received - payment);
        }

        private bool TryReadCashTendered(
            decimal paymentAmount, out decimal cashTendered, out decimal change)
        {
            cashTendered = 0m;
            change = 0m;
            if (!decimal.TryParse(txtCashTendered.Text.Trim(), NumberStyles.Number,
                    CultureInfo.InvariantCulture, out cashTendered)
                || cashTendered <= 0m
                || decimal.Round(cashTendered, 2) != cashTendered
                || cashTendered > 9999999999999999.99m)
            {
                MessageBox.Show("Enter valid cash received (up to 2 decimal places).");
                return false;
            }
            if (cashTendered < paymentAmount)
            {
                MessageBox.Show("Cash received must be at least the payment amount.");
                return false;
            }
            change = cashTendered - paymentAmount;
            return true;
        }
    }
}
