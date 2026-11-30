using System;
using System.Data;
using System.Data.SqlClient;

namespace Login_UI
{
    internal static class SectionCapacityService
    {
        private static SqlConnection OpenConnection()
        {
            SqlConnection c = new SqlConnection(DatabaseConnection.ConnectionString);
            c.Open();
            return c;
        }

        public static DataTable GetAvailableSections(string schoolYear, string gradeLevel)
        {
            const string sql = @"
SELECT s.SectionID,
       s.SectionName + N' (' + CONVERT(NVARCHAR(10), sc.MaxCapacity - seats.Occupied) + N' slots left)' AS DisplayText
FROM dbo.Sections s
INNER JOIN dbo.SectionCapacity sc ON sc.SectionID = s.SectionID
CROSS APPLY
(
    SELECT COUNT(*) AS Occupied
    FROM dbo.Enrollments e
    INNER JOIN dbo.Students st ON st.StudentID = e.StudentID
    WHERE e.SectionID = s.SectionID
      AND e.SchoolYear = sc.SchoolYear
      AND e.GradeLevel = sc.GradeLevel
      AND e.EnrollmentStatus IN (N'Pending', N'Approved')
      AND st.IsActive = 1
) seats
WHERE s.IsActive = 1 AND sc.IsOpen = 1
  AND sc.SchoolYear = @SchoolYear AND sc.GradeLevel = @GradeLevel
  AND seats.Occupied < sc.MaxCapacity
ORDER BY s.SectionName, s.SectionID;";
            DataTable table = new DataTable();
            using (SqlConnection connection = OpenConnection())
            using (SqlDataAdapter adapter = new SqlDataAdapter(sql, connection))
            {
                adapter.SelectCommand.Parameters.Add("@SchoolYear", SqlDbType.NVarChar, 20).Value = schoolYear;
                adapter.SelectCommand.Parameters.Add("@GradeLevel", SqlDbType.NVarChar, 30).Value = gradeLevel;
                adapter.Fill(table);
            }
            return table;
        }

        public static DataTable GetSectionRows(string schoolYear, string gradeLevel)
        {
            const string sql = @"
SELECT s.SectionID, s.SectionName, s.IsActive,
       sc.MaxCapacity, sc.IsOpen,
       seats.Occupied AS OccupiedSlots,
       CASE WHEN sc.MaxCapacity IS NULL THEN NULL
            ELSE sc.MaxCapacity - seats.Occupied END AS RemainingSlots,
       CASE WHEN sc.SectionCapacityID IS NULL THEN N'Not configured'
            WHEN s.IsActive = 0 THEN N'Inactive section'
            WHEN sc.IsOpen = 0 THEN N'Closed'
            WHEN seats.Occupied >= sc.MaxCapacity THEN N'Full'
            ELSE N'Open' END AS Availability
FROM dbo.Sections s
LEFT JOIN dbo.SectionCapacity sc
  ON sc.SectionID = s.SectionID
 AND sc.SchoolYear = @SchoolYear AND sc.GradeLevel = @GradeLevel
CROSS APPLY
(
    SELECT COUNT(*) AS Occupied
    FROM dbo.Enrollments e
    INNER JOIN dbo.Students st ON st.StudentID = e.StudentID
    WHERE e.SectionID = s.SectionID
      AND e.SchoolYear = @SchoolYear AND e.GradeLevel = @GradeLevel
      AND e.EnrollmentStatus IN (N'Pending', N'Approved')
      AND st.IsActive = 1
) seats
ORDER BY s.SectionName, s.SectionID;";
            DataTable table = new DataTable();
            using (SqlConnection connection = OpenConnection())
            using (SqlDataAdapter adapter = new SqlDataAdapter(sql, connection))
            {
                adapter.SelectCommand.Parameters.Add("@SchoolYear", SqlDbType.NVarChar, 20).Value = schoolYear;
                adapter.SelectCommand.Parameters.Add("@GradeLevel", SqlDbType.NVarChar, 30).Value = gradeLevel;
                adapter.Fill(table);
            }
            return table;
        }

        public static void SaveSectionConfiguration(int sectionId, string name, string schoolYear,
            string gradeLevel, int maximum, bool sectionActive, bool openForEnrollment)
        {
            name = (name ?? "").Trim();
            schoolYear = (schoolYear ?? "").Trim();
            gradeLevel = (gradeLevel ?? "").Trim();
            if (name.Length == 0 || name.Length > 100)
                throw new ArgumentException("Enter a section name (maximum 100 characters).");
            if (schoolYear.Length == 0 || schoolYear.Length > 20 ||
                gradeLevel.Length == 0 || gradeLevel.Length > 30)
                throw new ArgumentException("Choose a valid school year and grade level.");
            if (maximum < 1 || maximum > 999)
                throw new ArgumentException("Maximum capacity must be between 1 and 999.");

            using (SqlConnection connection = OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    using (SqlCommand dupe = new SqlCommand(@"
SELECT COUNT(*) FROM dbo.Sections WITH (UPDLOCK, HOLDLOCK)
WHERE SectionName = @Name AND SectionID <> @SectionID;", connection, transaction))
                    {
                        dupe.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
                        dupe.Parameters.Add("@SectionID", SqlDbType.Int).Value = sectionId;
                        if (Convert.ToInt32(dupe.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("A section with this name already exists.");
                    }

                    if (sectionId == 0)
                    {
                        using (SqlCommand create = new SqlCommand(@"
INSERT INTO dbo.Sections (SectionName, IsActive)
VALUES (@Name, @IsActive);
SELECT CONVERT(INT, SCOPE_IDENTITY());", connection, transaction))
                        {
                            create.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
                            create.Parameters.Add("@IsActive", SqlDbType.Bit).Value = sectionActive;
                            sectionId = Convert.ToInt32(create.ExecuteScalar());
                        }
                    }
                    else
                    {
                        using (SqlCommand update = new SqlCommand(@"
UPDATE dbo.Sections SET SectionName = @Name, IsActive = @IsActive
WHERE SectionID = @SectionID;", connection, transaction))
                        {
                            update.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
                            update.Parameters.Add("@IsActive", SqlDbType.Bit).Value = sectionActive;
                            update.Parameters.Add("@SectionID", SqlDbType.Int).Value = sectionId;
                            if (update.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("The selected section no longer exists.");
                        }
                    }

                    int occupied;
                    using (SqlCommand count = new SqlCommand(@"
SELECT COUNT(*) FROM dbo.Enrollments e WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.Students st ON st.StudentID = e.StudentID
WHERE e.SectionID = @SectionID AND e.SchoolYear = @SchoolYear
  AND e.GradeLevel = @GradeLevel
  AND e.EnrollmentStatus IN (N'Pending', N'Approved') AND st.IsActive = 1;", connection, transaction))
                    {
                        AddKeys(count, sectionId, schoolYear, gradeLevel);
                        occupied = Convert.ToInt32(count.ExecuteScalar());
                    }
                    if (maximum < occupied)
                        throw new InvalidOperationException("Capacity cannot be lower than the " + occupied +
                            " occupied slots. Existing enrollments are preserved.");

                    using (SqlCommand save = new SqlCommand(@"
IF EXISTS (SELECT 1 FROM dbo.SectionCapacity WITH (UPDLOCK, HOLDLOCK)
           WHERE SectionID = @SectionID AND SchoolYear = @SchoolYear AND GradeLevel = @GradeLevel)
BEGIN
    UPDATE dbo.SectionCapacity
    SET MaxCapacity = @MaxCapacity, IsOpen = @IsOpen
    WHERE SectionID = @SectionID AND SchoolYear = @SchoolYear AND GradeLevel = @GradeLevel;
END
ELSE
BEGIN
    INSERT INTO dbo.SectionCapacity (SectionID, SchoolYear, GradeLevel, MaxCapacity, IsOpen)
    VALUES (@SectionID, @SchoolYear, @GradeLevel, @MaxCapacity, @IsOpen);
END", connection, transaction))
                    {
                        AddKeys(save, sectionId, schoolYear, gradeLevel);
                        save.Parameters.Add("@MaxCapacity", SqlDbType.Int).Value = maximum;
                        save.Parameters.Add("@IsOpen", SqlDbType.Bit).Value = openForEnrollment;
                        save.ExecuteNonQuery();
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

        public static void SaveEnrollment(int studentId, string schoolYear, string gradeLevel,
            int sectionId, DateTime enrollmentDate, string enrollmentType, string enrollmentStatus,
            bool form127Submitted, bool goodMoralSubmitted, string recordedBy)
        {
            if (studentId <= 0 || sectionId <= 0)
                throw new ArgumentException("Choose an existing student and an available section.");
            if (string.Equals(enrollmentStatus, "Approved", StringComparison.OrdinalIgnoreCase) &&
                (!form127Submitted || !goodMoralSubmitted))
                throw new InvalidOperationException(
                    "Both Form 127 and Good Moral Certificate must be submitted before approval.");

            using (SqlConnection connection = OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    using (SqlCommand student = new SqlCommand(@"
SELECT IsActive FROM dbo.Students WITH (UPDLOCK, HOLDLOCK)
WHERE StudentID = @StudentID;", connection, transaction))
                    {
                        student.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        object active = student.ExecuteScalar();
                        if (active == null || active == DBNull.Value)
                            throw new InvalidOperationException("Student ID not found.");
                        if (!Convert.ToBoolean(active))
                            throw new InvalidOperationException("This student is inactive. Reactivate them before enrolling.");
                    }

                    using (SqlCommand duplicate = new SqlCommand(@"
SELECT COUNT(*) FROM dbo.Enrollments WITH (UPDLOCK, HOLDLOCK)
WHERE StudentID = @StudentID AND SchoolYear = @SchoolYear;", connection, transaction))
                    {
                        duplicate.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        duplicate.Parameters.Add("@SchoolYear", SqlDbType.NVarChar, 20).Value = schoolYear;
                        if (Convert.ToInt32(duplicate.ExecuteScalar()) != 0)
                            throw new InvalidOperationException("This student already has an enrollment for the school year.");
                    }

                    int maximum;
                    using (SqlCommand config = new SqlCommand(@"
SELECT sc.MaxCapacity
FROM dbo.SectionCapacity sc WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.Sections s WITH (UPDLOCK, HOLDLOCK) ON sc.SectionID = s.SectionID
WHERE sc.SectionID = @SectionID AND sc.SchoolYear = @SchoolYear
  AND sc.GradeLevel = @GradeLevel AND sc.IsOpen = 1 AND s.IsActive = 1;", connection, transaction))
                    {
                        AddKeys(config, sectionId, schoolYear, gradeLevel);
                        object result = config.ExecuteScalar();
                        if (result == null || result == DBNull.Value)
                            throw new InvalidOperationException("The section is unavailable or has no capacity configured for this year and grade.");
                        maximum = Convert.ToInt32(result);
                    }

                    int occupied;
                    using (SqlCommand seats = new SqlCommand(@"
SELECT COUNT(*) FROM dbo.Enrollments e WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.Students st ON e.StudentID = st.StudentID
WHERE e.SectionID = @SectionID AND e.SchoolYear = @SchoolYear
  AND e.GradeLevel = @GradeLevel
  AND e.EnrollmentStatus IN (N'Pending', N'Approved') AND st.IsActive = 1;", connection, transaction))
                    {
                        AddKeys(seats, sectionId, schoolYear, gradeLevel);
                        occupied = Convert.ToInt32(seats.ExecuteScalar());
                    }
                    if (occupied >= maximum)
                        throw new InvalidOperationException("Section is full. Please select another available section.");

                    using (SqlCommand insert = new SqlCommand(@"
INSERT INTO dbo.Enrollments
 (StudentID, SchoolYear, GradeLevel, SectionID, EnrollmentDate, EnrollmentType,
  EnrollmentStatus, Form127Submitted, GoodMoralSubmitted, RequirementsUpdatedAt,
  RequirementsUpdatedBy)
VALUES
 (@StudentID, @SchoolYear, @GradeLevel, @SectionID, @EnrollmentDate, @EnrollmentType,
  @EnrollmentStatus, @Form127, @GoodMoral, SYSUTCDATETIME(), @RecordedBy);", connection, transaction))
                    {
                        insert.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        AddKeys(insert, sectionId, schoolYear, gradeLevel);
                        insert.Parameters.Add("@EnrollmentDate", SqlDbType.DateTime).Value = enrollmentDate.Date;
                        insert.Parameters.Add("@EnrollmentType", SqlDbType.NVarChar, 50).Value = enrollmentType;
                        insert.Parameters.Add("@EnrollmentStatus", SqlDbType.NVarChar, 30).Value = enrollmentStatus;
                        insert.Parameters.Add("@Form127", SqlDbType.Bit).Value = form127Submitted;
                        insert.Parameters.Add("@GoodMoral", SqlDbType.Bit).Value = goodMoralSubmitted;
                        insert.Parameters.Add("@RecordedBy", SqlDbType.NVarChar, 50).Value =
                            string.IsNullOrWhiteSpace(recordedBy) ? (object)DBNull.Value : recordedBy.Trim();
                        insert.ExecuteNonQuery();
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

        private static void AddKeys(SqlCommand command, int sectionId, string year, string grade)
        {
            command.Parameters.Add("@SectionID", SqlDbType.Int).Value = sectionId;
            command.Parameters.Add("@SchoolYear", SqlDbType.NVarChar, 20).Value = year;
            command.Parameters.Add("@GradeLevel", SqlDbType.NVarChar, 30).Value = grade;
        }
    }
}
