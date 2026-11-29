USE [EduVance];
GO
-- Phase 2: Section capacities are configured per section, school year, and grade.
-- The existing Sections and Enrollments tables are NOT dropped or altered.
-- Safe to run repeatedly after taking a database backup.
IF OBJECT_ID(N'dbo.Sections', N'U') IS NULL
    THROW 50001, 'dbo.Sections is missing. Initialize the EduVance database first.', 1;
IF OBJECT_ID(N'dbo.Enrollments', N'U') IS NULL
    THROW 50002, 'dbo.Enrollments is missing. Initialize the EduVance database first.', 1;
GO
IF OBJECT_ID(N'dbo.SectionCapacity', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SectionCapacity
    (
        SectionCapacityID INT IDENTITY(1,1) NOT NULL,
        SectionID INT NOT NULL,
        SchoolYear NVARCHAR(20) NOT NULL,
        GradeLevel NVARCHAR(30) NOT NULL,
        MaxCapacity INT NOT NULL,
        IsOpen BIT NOT NULL CONSTRAINT DF_SectionCapacity_IsOpen DEFAULT (1),
        CONSTRAINT PK_SectionCapacity PRIMARY KEY (SectionCapacityID),
        CONSTRAINT FK_SectionCapacity_Sections FOREIGN KEY (SectionID)
            REFERENCES dbo.Sections (SectionID),
        CONSTRAINT UQ_SectionCapacity_SectionYearGrade
            UNIQUE (SectionID, SchoolYear, GradeLevel),
        CONSTRAINT CK_SectionCapacity_MaxCapacity
            CHECK (MaxCapacity BETWEEN 1 AND 999),
        CONSTRAINT CK_SectionCapacity_SchoolYear
            CHECK (LEN(LTRIM(RTRIM(SchoolYear))) > 0),
        CONSTRAINT CK_SectionCapacity_GradeLevel
            CHECK (LEN(LTRIM(RTRIM(GradeLevel))) > 0)
    );
END;
GO
-- No limits have been invented or applied; set actual limits in Section Maintenance.
SELECT s.SectionID, s.SectionName, s.IsActive
FROM dbo.Sections AS s ORDER BY s.SectionName;
SELECT * FROM dbo.SectionCapacity ORDER BY SchoolYear DESC, GradeLevel, SectionID;
GO
