using System;
using System.Data.SqlClient;

namespace Login_UI
{
    public static class StudentMiddleNameMigrations
    {
        public static void Apply()
        {
            const string sql = @"
                IF OBJECT_ID(N'dbo.Students', N'U') IS NULL
                    THROW 51001, 'Students table is missing. Run StudentDatabaseMigrations first.', 1;
                IF COL_LENGTH(N'dbo.Students', N'MiddleName') IS NULL
                    ALTER TABLE dbo.Students ADD MiddleName NVARCHAR(75) NULL;";
            using (SqlConnection connection = new SqlConnection(DatabaseConnection.ConnectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                connection.Open();
                command.ExecuteNonQuery();
            }
        }
    }
}
