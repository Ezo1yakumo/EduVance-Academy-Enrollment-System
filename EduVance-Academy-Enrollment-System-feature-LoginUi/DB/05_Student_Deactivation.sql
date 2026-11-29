USE [EduVance];
GO
-- EduVance Student Deactivation (safe to run more than once).
-- Back up your database first. Preserves Students, Enrollments, Assessments and payments.
IF OBJECT_ID(N'dbo.Students', N'U') IS NULL
BEGIN
    RAISERROR('dbo.Students does not exist. Initialize the EduVance database first.', 16, 1);
    RETURN;
END;
GO
IF COL_LENGTH(N'dbo.Students', N'IsActive') IS NULL
BEGIN
    ALTER TABLE dbo.Students ADD IsActive BIT NOT NULL
        CONSTRAINT DF_Students_IsActive DEFAULT (1) WITH VALUES;
END;
GO
IF COL_LENGTH(N'dbo.Students', N'StudentStatus') IS NULL
BEGIN
    ALTER TABLE dbo.Students ADD StudentStatus NVARCHAR(30) NOT NULL
        CONSTRAINT DF_Students_StudentStatus DEFAULT (N'Active') WITH VALUES;
END;
GO
IF COL_LENGTH(N'dbo.Students', N'DeactivationReason') IS NULL
    ALTER TABLE dbo.Students ADD DeactivationReason NVARCHAR(300) NULL;
GO
IF COL_LENGTH(N'dbo.Students', N'DeactivatedAt') IS NULL
    ALTER TABLE dbo.Students ADD DeactivatedAt DATETIME2(0) NULL;
GO
IF OBJECT_ID(N'dbo.StudentStatusHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StudentStatusHistory
    (
        HistoryID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StudentID INT NOT NULL,
        ActionType NVARCHAR(20) NOT NULL,
        StudentStatus NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(300) NULL,
        ChangedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_StudentStatusHistory_ChangedAt DEFAULT (SYSDATETIME()),
        ChangedBy NVARCHAR(50) NULL,
        CONSTRAINT FK_StudentStatusHistory_Students FOREIGN KEY (StudentID)
            REFERENCES dbo.Students(StudentID)
    );
END;
GO
-- Verify: existing students are Active by default; existing data is preserved.
SELECT StudentID, FullName, IsActive, StudentStatus,
       DeactivationReason, DeactivatedAt
FROM dbo.Students
ORDER BY StudentID DESC;
GO
