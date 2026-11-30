using System;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace Login_UI
{
    public static class EnrollmentRequirementsMigrations
    {
        public static void Apply()
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(
                DatabaseConnection.ConnectionString);
            builder.InitialCatalog = "EduVance";
            using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
            {
                connection.Open();
                if (HasAllColumns(connection)) return;
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "DB", "07_EnrollmentRequirements.sql");
                if (!File.Exists(path))
                    throw new FileNotFoundException("Missing migration script 07 in output DB folder.", path);
                string sql = File.ReadAllText(path);
                string[] batches = Regex.Split(sql, @"^[ \t]*GO[ \t]*(?:--[^\r\n]*)?\r?$",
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
                if (!HasAllColumns(connection))
                    throw new InvalidOperationException("Migration 07 did not add all required columns.");
            }
        }

        private static bool HasAllColumns(SqlConnection connection)
        {
            using (SqlCommand cmd = new SqlCommand(@"
SELECT CASE WHEN
    COL_LENGTH('dbo.Enrollments','Form127Submitted') IS NOT NULL AND
    COL_LENGTH('dbo.Enrollments','GoodMoralSubmitted') IS NOT NULL AND
    COL_LENGTH('dbo.Enrollments','RequirementsUpdatedAt') IS NOT NULL AND
    COL_LENGTH('dbo.Enrollments','RequirementsUpdatedBy') IS NOT NULL
THEN 1 ELSE 0 END", connection))
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }
    }
}
