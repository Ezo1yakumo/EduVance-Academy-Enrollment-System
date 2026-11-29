USE [EduVance];
GO
-- Run once against EACH existing LocalDB instance, after taking a backup.
-- Safe to re-run: only missing nullable columns are added.
-- Keep the old FullName and Address columns so other existing modules keep working.

IF OBJECT_ID(N'dbo.Students', N'U') IS NULL
BEGIN
    RAISERROR('dbo.Students does not exist. Initialize the database first.', 16, 1);
    RETURN;
END;
GO

IF COL_LENGTH('dbo.Students', 'FirstName') IS NULL
    ALTER TABLE dbo.Students ADD FirstName NVARCHAR(75) NULL;
IF COL_LENGTH('dbo.Students', 'LastName') IS NULL
    ALTER TABLE dbo.Students ADD LastName NVARCHAR(75) NULL;
IF COL_LENGTH('dbo.Students', 'StreetAddress') IS NULL
    ALTER TABLE dbo.Students ADD StreetAddress NVARCHAR(150) NULL;
IF COL_LENGTH('dbo.Students', 'Barangay') IS NULL
    ALTER TABLE dbo.Students ADD Barangay NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Students', 'CityMunicipality') IS NULL
    ALTER TABLE dbo.Students ADD CityMunicipality NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Students', 'Province') IS NULL
    ALTER TABLE dbo.Students ADD Province NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Students', 'PostalCode') IS NULL
    ALTER TABLE dbo.Students ADD PostalCode NVARCHAR(15) NULL;
IF COL_LENGTH('dbo.Students', 'GuardianName') IS NULL
    ALTER TABLE dbo.Students ADD GuardianName NVARCHAR(150) NULL;
IF COL_LENGTH('dbo.Students', 'GuardianRelationship') IS NULL
    ALTER TABLE dbo.Students ADD GuardianRelationship NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Students', 'GuardianContactNumber') IS NULL
    ALTER TABLE dbo.Students ADD GuardianContactNumber NVARCHAR(30) NULL;
GO

SELECT c.name AS [Student Column], t.name AS [SQL Type]
FROM sys.columns AS c
INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id
WHERE c.object_id = OBJECT_ID(N'dbo.Students')
ORDER BY c.column_id;
GO
