
using System;
using System.Windows.Forms;

namespace Login_UI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                DatabaseInitializer.Initialize();
                StudentDatabaseMigrations.Apply();
                SectionCapacityMigrations.Apply();
                EnrollmentRequirementsMigrations.Apply();
                PaymentCashMigrations.Apply();
                PaymentAllocationMigrations.Apply();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Database setup failed:\n\n" + ex.Message,
                    "EduVance Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return;
            }

            Application.Run(new LoginForm());
        }
    }
}