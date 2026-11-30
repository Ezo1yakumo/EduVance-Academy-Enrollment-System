using System;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace Login_UI
{
    public static class PaymentCashMigrations
    {
        public static void Apply()
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(
                DatabaseConnection.ConnectionString);
            builder.InitialCatalog = "EduVance";
            using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
            {
                connection.Open();
                if (HasCashColumns(connection)) return;
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "DB", "08_CashPayment.sql");
                if (!File.Exists(path))
                    throw new FileNotFoundException(
                        "Missing payment cash migration script 08 in output DB folder.", path);
                string sql = File.ReadAllText(path);
                string[] batches = Regex.Split(sql,
                    @"^[ \t]*GO[ \t]*(?:--[^\r\n]*)?\r?$",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase);
                foreach (string batch in batches)
                {
                    if (string.IsNullOrWhiteSpace(batch)) continue;
                    using (SqlCommand cmd = new SqlCommand(batch, connection))
                    {
                        cmd.CommandTimeout = 120;
                        cmd.ExecuteNonQuery();
                    }
                }
                if (!HasCashColumns(connection))
                    throw new InvalidOperationException(
                        "Cash payment migration 08 did not add its columns.");
            }
        }

        private static bool HasCashColumns(SqlConnection connection)
        {
            using (SqlCommand cmd = new SqlCommand(@"
SELECT CASE WHEN
    COL_LENGTH('dbo.AssessmentPayments', 'CashTendered') IS NOT NULL AND
    COL_LENGTH('dbo.AssessmentPayments', 'ChangeGiven') IS NOT NULL
THEN 1 ELSE 0 END", connection))
            {
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }
    }
}
