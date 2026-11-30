using System;
using System.Data;
using System.Data.SqlClient;

namespace Login_UI
{
    internal sealed class EnrollmentRequirementRecord
    {
        public int EnrollmentID { get; set; }
        public string EnrollmentStatus { get; set; }
        public bool? Form127Submitted { get; set; }
        public bool? GoodMoralSubmitted { get; set; }
    }

    internal static class EnrollmentRequirementsService
    {
        public static EnrollmentRequirementRecord Get(int enrollmentId)
        {
            using (SqlConnection connection = new SqlConnection(DatabaseConnection.ConnectionString))
            {
                connection.Open();
                using (SqlCommand cmd = new SqlCommand(@"
SELECT EnrollmentID, EnrollmentStatus, Form127Submitted, GoodMoralSubmitted
FROM dbo.Enrollments WHERE EnrollmentID = @EnrollmentID;", connection))
                {
                    cmd.Parameters.Add("@EnrollmentID", SqlDbType.Int).Value = enrollmentId;
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read()) throw new InvalidOperationException("Enrollment record not found.");
                        return new EnrollmentRequirementRecord
                        {
                            EnrollmentID = reader.GetInt32(0),
                            EnrollmentStatus = Convert.ToString(reader["EnrollmentStatus"]),
                            Form127Submitted = reader.IsDBNull(2) ? (bool?)null : Convert.ToBoolean(reader.GetValue(2)),
                            GoodMoralSubmitted = reader.IsDBNull(3) ? (bool?)null : Convert.ToBoolean(reader.GetValue(3))
                        };
                    }
                }
            }
        }

        public static void Update(int enrollmentId, bool? form127Submitted,
            bool? goodMoralSubmitted, string updatedBy)
        {
            if (enrollmentId <= 0) throw new ArgumentException("Select an enrollment record.");
            using (SqlConnection connection = new SqlConnection(DatabaseConnection.ConnectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string enrollmentStatus;
                        using (SqlCommand cmd = new SqlCommand(@"
SELECT EnrollmentStatus FROM dbo.Enrollments WITH (UPDLOCK, HOLDLOCK)
WHERE EnrollmentID = @EnrollmentID;", connection, transaction))
                        {
                            cmd.Parameters.Add("@EnrollmentID", SqlDbType.Int).Value = enrollmentId;
                            object result = cmd.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                                throw new InvalidOperationException("Enrollment record was not found.");
                            enrollmentStatus = Convert.ToString(result);
                        }
                        if (string.Equals(enrollmentStatus, "Approved", StringComparison.OrdinalIgnoreCase) &&
                            (form127Submitted != true || goodMoralSubmitted != true))
                            throw new InvalidOperationException(
                                "Approved enrollments must have both requirements marked Submitted. " +
                                "Complete both requirements before saving an update.");

                        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.Enrollments
SET Form127Submitted = @Form127, GoodMoralSubmitted = @GoodMoral,
    RequirementsUpdatedAt = SYSUTCDATETIME(), RequirementsUpdatedBy = @UpdatedBy
WHERE EnrollmentID = @EnrollmentID;", connection, transaction))
                        {
                            cmd.Parameters.Add("@EnrollmentID", SqlDbType.Int).Value = enrollmentId;
                            cmd.Parameters.Add("@Form127", SqlDbType.Bit).Value =
                                form127Submitted.HasValue ? (object)form127Submitted.Value : DBNull.Value;
                            cmd.Parameters.Add("@GoodMoral", SqlDbType.Bit).Value =
                                goodMoralSubmitted.HasValue ? (object)goodMoralSubmitted.Value : DBNull.Value;
                            cmd.Parameters.Add("@UpdatedBy", SqlDbType.NVarChar, 50).Value =
                                string.IsNullOrWhiteSpace(updatedBy) ? (object)DBNull.Value : updatedBy.Trim();
                            if (cmd.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("Enrollment record was not updated.");
                        }
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
