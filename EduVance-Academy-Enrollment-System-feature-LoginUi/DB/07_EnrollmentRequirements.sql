USE [EduVance];
GO
-- Phase 3: track requirements PER ENROLLMENT, not per student.
-- Existing rows retain NULL meaning "not previously recorded".
-- This script does not remove or reset historical enrollments, payments, or assessments.
IF OBJECT_ID(N'dbo.Enrollments', N'U') IS NULL
    THROW 51007, 'dbo.Enrollments table does not exist. Initialize EduVance first.', 1;
GO
IF COL_LENGTH('dbo.Enrollments','Form127Submitted') IS NULL
    ALTER TABLE dbo.Enrollments ADD Form127Submitted BIT NULL;
GO
IF COL_LENGTH('dbo.Enrollments','GoodMoralSubmitted') IS NULL
    ALTER TABLE dbo.Enrollments ADD GoodMoralSubmitted BIT NULL;
GO
IF COL_LENGTH('dbo.Enrollments','RequirementsUpdatedAt') IS NULL
    ALTER TABLE dbo.Enrollments ADD RequirementsUpdatedAt DATETIME2(0) NULL;
GO
IF COL_LENGTH('dbo.Enrollments','RequirementsUpdatedBy') IS NULL
    ALTER TABLE dbo.Enrollments ADD RequirementsUpdatedBy NVARCHAR(50) NULL;
GO
SELECT TOP (30) EnrollmentID, StudentID, SchoolYear, EnrollmentStatus,
       Form127Submitted, GoodMoralSubmitted, RequirementsUpdatedAt, RequirementsUpdatedBy
FROM dbo.Enrollments ORDER BY EnrollmentID DESC;
GO
