using System;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace Login_UI
{
    public static class PaymentAllocationMigrations
    {
        public static void Apply()
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(
                DatabaseConnection.ConnectionString);
            builder.InitialCatalog = "EduVance";
            using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
            {
                connection.Open();
                if (HasTable(connection)) return;
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "DB", "09_PaymentAllocation.sql");
                if (!File.Exists(path))
                    throw new FileNotFoundException(
                        "Missing payment allocation migration 09 in output DB folder.", path);
                string sql = File.ReadAllText(path);
                string[] batches = Regex.Split(sql,
                    @"^[ \t]*GO[ \t]*(?:--[^\r\n]*)?\r?$",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase);
                foreach (string batch in batches)
                {
                    if (String.IsNullOrWhiteSpace(batch)) continue;
                    using (SqlCommand command = new SqlCommand(batch, connection))
                    {
                        command.CommandTimeout = 120;
                        command.ExecuteNonQuery();
                    }
                }
                if (!HasTable(connection))
                    throw new InvalidOperationException(
                        "Migration 09 did not create PaymentAllocations.");
            }
        }

        private static bool HasTable(SqlConnection connection)
        {
            using (SqlCommand command = new SqlCommand(
                "SELECT CASE WHEN OBJECT_ID(N'dbo.PaymentAllocations',N'U') IS NOT NULL THEN 1 ELSE 0 END",
                connection))
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
        }
    }
}
