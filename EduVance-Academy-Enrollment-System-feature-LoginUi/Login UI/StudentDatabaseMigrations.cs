using System;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace Login_UI
{
    public static class StudentDatabaseMigrations
    {
        public static void Apply()
        {
            SqlConnectionStringBuilder builder =
                new SqlConnectionStringBuilder(DatabaseConnection.ConnectionString);
            builder.InitialCatalog = "EduVance";

            using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
            {
                connection.Open();

                if (!TableExists(connection, "Students"))
                    throw new InvalidOperationException(
                        "The EduVance Students table is missing. Run the existing DatabaseInitializer first.");

                if (!HasStudentDetails(connection))
                {
                    ExecuteFile(connection, "04_Phase1_StudentDetails.sql");
                    if (!HasStudentDetails(connection))
                        throw new InvalidOperationException(
                            "Student details migration 04 did not create all required columns.");
                }

                if (!HasStudentDeactivation(connection))
                {
                    ExecuteFile(connection, "05_Student_Deactivation.sql");
                    if (!HasStudentDeactivation(connection))
                        throw new InvalidOperationException(
                            "Student deactivation migration 05 did not create all required columns and history table.");
                }
            }
        }

        private static bool TableExists(SqlConnection connection, string tableName)
        {
            using (SqlCommand command = new SqlCommand(
                "SELECT CASE WHEN OBJECT_ID(@Name, 'U') IS NULL THEN 0 ELSE 1 END", connection))
            {
                command.Parameters.AddWithValue("@Name", "dbo." + tableName);
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

        private static bool HasStudentDetails(SqlConnection connection)
        {
            const string sql = @"
SELECT COUNT(*) FROM sys.columns
WHERE object_id = OBJECT_ID(N'dbo.Students')
AND name IN (N'FirstName', N'LastName', N'StreetAddress', N'Barangay',
 N'CityMunicipality', N'Province', N'PostalCode', N'GuardianName',
 N'GuardianRelationship', N'GuardianContactNumber');";
            using (SqlCommand command = new SqlCommand(sql, connection))
                return Convert.ToInt32(command.ExecuteScalar()) == 10;
        }

        private static bool HasStudentDeactivation(SqlConnection connection)
        {
            const string sql = @"
SELECT COUNT(*) FROM sys.columns
WHERE object_id = OBJECT_ID(N'dbo.Students')
AND name IN (N'IsActive', N'StudentStatus', N'DeactivationReason', N'DeactivatedAt');";
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                if (Convert.ToInt32(command.ExecuteScalar()) != 4)
                    return false;
            }
            return TableExists(connection, "StudentStatusHistory");
        }

        private static void ExecuteFile(SqlConnection connection, string fileName)
        {
            string path = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "DB", fileName);

            if (!File.Exists(path))
                throw new FileNotFoundException(
                    "Database migration script is missing from the application output. " +
                    "Set its Build Action to Content and Copy to Output Directory to Copy if newer.",
                    path);

            string script = File.ReadAllText(path);
            string[] batches = Regex.Split(
                script,
                @"^[ \t]*GO[ \t]*(?:--[^\r\n]*)?\r?$",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);

            foreach (string batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch))
                    continue;

                using (SqlCommand command = new SqlCommand(batch, connection))
                {
                    command.CommandTimeout = 120;
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
