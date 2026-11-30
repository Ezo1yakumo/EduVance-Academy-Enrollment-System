using System;
using System.Drawing;
using System.Windows.Forms;

namespace Login_UI
{
    public static class PasswordVisibilityToggle
    {
        public static void Attach(TableLayoutPanel layout, TextBox password)
        {
            if (layout == null || password == null) return;
            CheckBox check = new CheckBox
            {
                Name = "chkShowPassword",
                Text = "Show Password",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI", 9F),
                Checked = false,
                TabIndex = password.TabIndex + 1
            };
            layout.Controls.Add(check, 0, 4);
            if (layout.RowStyles.Count > 4)
                layout.RowStyles[4].Height = Math.Max(layout.RowStyles[4].Height, 9F);
            password.UseSystemPasswordChar = true;
            check.CheckedChanged += (s, e) => password.UseSystemPasswordChar = !check.Checked;
        }
    }
}
