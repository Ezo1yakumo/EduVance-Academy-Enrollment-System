using System;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace Login_UI
{
    public static class SectionCapacityMigrations
    {
        public static void Apply()
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(
                DatabaseConnection.ConnectionString);
            builder.InitialCatalog = "EduVance";

            using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
            {
                connection.Open();
                using (SqlCommand check = new SqlCommand(
                    "SELECT OBJECT_ID(N'dbo.SectionCapacity', N'U')", connection))
                {
                    if (check.ExecuteScalar() != DBNull.Value)
                        return;
                }

                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "DB", "06_SectionCapacity.sql");
                if (!File.Exists(path))
                    throw new FileNotFoundException("Missing 06_SectionCapacity.sql in output DB folder.", path);
                string sql = File.ReadAllText(path);
                foreach (string batch in Regex.Split(sql,
                    @"^[ \t]*GO[ \t]*(?:--[^\r\n]*)?\r?$",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(batch)) continue;
                    using (SqlCommand command = new SqlCommand(batch, connection))
                    {
                        command.CommandTimeout = 120;
                        command.ExecuteNonQuery();
                    }
                }

                using (SqlCommand check = new SqlCommand(
                    "SELECT OBJECT_ID(N'dbo.SectionCapacity', N'U')", connection))
                {
                    if (check.ExecuteScalar() == DBNull.Value)
                        throw new InvalidOperationException("Section capacity migration did not create the table.");
                }
            }
        }
    }
}
