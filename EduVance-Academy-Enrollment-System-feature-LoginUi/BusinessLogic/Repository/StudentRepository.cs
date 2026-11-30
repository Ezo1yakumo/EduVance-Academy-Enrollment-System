using System;
using System.Data;
using System.Data.SqlClient;
using EduVance.Models;

namespace EduVance.BusinessLogic.Repository
{
    public sealed class StudentRepository
    {
        private readonly string connectionString;

        public StudentRepository(string connectionString)
        {
            if (String.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Missing EduVance connection string.");
            this.connectionString = connectionString;
        }

        public DataTable Search(string nameFilter, string idFilter, bool showInactive = false)
        {
            const string sql = @"
                SELECT StudentID, FullName, Gender, DateOfBirth,
                       Address, ContactNumber, EmailAddress,
                       FirstName, MiddleName, LastName, StreetAddress, Barangay,
                       CityMunicipality, Province, PostalCode,
                       GuardianName, GuardianRelationship, GuardianContactNumber,
                       IsActive, StudentStatus, DeactivationReason, DeactivatedAt
                FROM dbo.Students
                WHERE (@Name = '' OR FullName LIKE '%' + @Name + '%')
                  AND (@ID = '' OR CONVERT(NVARCHAR(20), StudentID) = @ID)
                  AND (@ShowInactive = 1 OR IsActive = 1)
                ORDER BY StudentID DESC";

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlDataAdapter adapter = new SqlDataAdapter(sql, connection))
            {
                adapter.SelectCommand.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = nameFilter ?? "";
                adapter.SelectCommand.Parameters.Add("@ID", SqlDbType.NVarChar, 20).Value = idFilter ?? "";
                adapter.SelectCommand.Parameters.Add("@ShowInactive", SqlDbType.Bit).Value = showInactive;
                DataTable table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public int Save(StudentRecord student)
        {
            bool inserting = student.StudentID == 0;
            string sql = inserting
                ? @"INSERT INTO dbo.Students
                    (FullName, Gender, DateOfBirth, Address, ContactNumber, EmailAddress,
                     FirstName, MiddleName, LastName, StreetAddress, Barangay, CityMunicipality,
                     Province, PostalCode, GuardianName, GuardianRelationship, GuardianContactNumber)
                    VALUES
                    (@FullName, @Gender, @DateOfBirth, @Address, @ContactNumber, @EmailAddress,
                     @FirstName, @MiddleName, @LastName, @StreetAddress, @Barangay, @CityMunicipality,
                     @Province, @PostalCode, @GuardianName, @GuardianRelationship, @GuardianContactNumber)"
                : @"UPDATE dbo.Students SET
                    FullName = @FullName, Gender = @Gender, DateOfBirth = @DateOfBirth,
                    Address = @Address, ContactNumber = @ContactNumber, EmailAddress = @EmailAddress,
                    FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName,
                    StreetAddress = @StreetAddress, Barangay = @Barangay,
                    CityMunicipality = @CityMunicipality, Province = @Province,
                    PostalCode = @PostalCode, GuardianName = @GuardianName,
                    GuardianRelationship = @GuardianRelationship,
                    GuardianContactNumber = @GuardianContactNumber
                    WHERE StudentID = @StudentID";

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = student.FullName;
                command.Parameters.Add("@Gender", SqlDbType.NVarChar, 20).Value = student.Gender;
                command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = student.DateOfBirth.Date;
                command.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = student.Address;
                command.Parameters.Add("@ContactNumber", SqlDbType.NVarChar, 30).Value = student.ContactNumber;
                command.Parameters.Add("@EmailAddress", SqlDbType.NVarChar, 150).Value = student.EmailAddress;
                AddText(command, "@FirstName", 75, student.FirstName);
                AddText(command, "@MiddleName", 75, student.MiddleName);
                AddText(command, "@LastName", 75, student.LastName);
                AddText(command, "@StreetAddress", 150, student.StreetAddress);
                AddText(command, "@Barangay", 100, student.Barangay);
                AddText(command, "@CityMunicipality", 100, student.CityMunicipality);
                AddText(command, "@Province", 100, student.Province);
                AddText(command, "@PostalCode", 15, student.PostalCode);
                AddText(command, "@GuardianName", 150, student.GuardianName);
                AddText(command, "@GuardianRelationship", 50, student.GuardianRelationship);
                AddText(command, "@GuardianContactNumber", 30, student.GuardianContactNumber);
                if (!inserting)
                    command.Parameters.Add("@StudentID", SqlDbType.Int).Value = student.StudentID;

                connection.Open();
                return command.ExecuteNonQuery();
            }
        }

        private static void AddText(SqlCommand command, string name, int size, string value)
        {
            command.Parameters.Add(name, SqlDbType.NVarChar, size).Value =
                String.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim();
        }


        public bool HasLinkedRecords(int studentId)
        {
            const string sql = @"SELECT CASE WHEN
                EXISTS (SELECT 1 FROM dbo.Enrollments WHERE StudentID = @ID)
                OR EXISTS (SELECT 1 FROM dbo.StudentStatusHistory WHERE StudentID = @ID)
                THEN 1 ELSE 0 END";
            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@ID", SqlDbType.Int).Value = studentId;
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

        public int Deactivate(int studentId, string status, string reason, string actor)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    const string sql = @"UPDATE dbo.Students
                        SET IsActive = 0,
                            StudentStatus = @Status,
                            DeactivationReason = @Reason,
                            DeactivatedAt = SYSDATETIME()
                        WHERE StudentID = @ID AND IsActive = 1";
                    int affected;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.Add("@ID", SqlDbType.Int).Value = studentId;
                        command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = status;
                        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 300).Value =
                            String.IsNullOrWhiteSpace(reason) ? (object)DBNull.Value : reason;
                        affected = command.ExecuteNonQuery();
                    }
                    if (affected == 1)
                        InsertStatusHistory(connection, transaction, studentId,
                            "Deactivated", status, reason, actor);
                    transaction.Commit();
                    return affected;
                }
            }
        }

        public int Reactivate(int studentId, string actor)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    const string sql = @"UPDATE dbo.Students
                        SET IsActive = 1,
                            StudentStatus = N'Active',
                            DeactivationReason = NULL,
                            DeactivatedAt = NULL
                        WHERE StudentID = @ID AND IsActive = 0";
                    int affected;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.Add("@ID", SqlDbType.Int).Value = studentId;
                        affected = command.ExecuteNonQuery();
                    }
                    if (affected == 1)
                        InsertStatusHistory(connection, transaction, studentId,
                            "Reactivated", "Active", null, actor);
                    transaction.Commit();
                    return affected;
                }
            }
        }

        private static void InsertStatusHistory(SqlConnection connection,
            SqlTransaction transaction, int studentId, string action,
            string status, string reason, string actor)
        {
            const string sql = @"INSERT INTO dbo.StudentStatusHistory
                (StudentID, ActionType, StudentStatus, Reason, ChangedBy)
                VALUES (@ID, @Action, @Status, @Reason, @Actor)";
            using (SqlCommand command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@ID", SqlDbType.Int).Value = studentId;
                command.Parameters.Add("@Action", SqlDbType.NVarChar, 20).Value = action;
                command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = status;
                command.Parameters.Add("@Reason", SqlDbType.NVarChar, 300).Value =
                    String.IsNullOrWhiteSpace(reason) ? (object)DBNull.Value : reason;
                command.Parameters.Add("@Actor", SqlDbType.NVarChar, 50).Value =
                    String.IsNullOrWhiteSpace(actor) ? (object)DBNull.Value : actor;
                command.ExecuteNonQuery();
            }
        }

        public int Delete(int studentId)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand command = new SqlCommand(
                "DELETE FROM dbo.Students WHERE StudentID = @ID", connection))
            {
                command.Parameters.Add("@ID", SqlDbType.Int).Value = studentId;
                connection.Open();
                return command.ExecuteNonQuery();
            }
        }
    }
}
