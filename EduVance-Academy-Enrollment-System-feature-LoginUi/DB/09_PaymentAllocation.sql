USE [EduVance];
GO
-- Phase 5: Payment allocation ledger. Does not alter existing payments.
-- Older payment categories remain unrecorded; no historical category is invented.
IF OBJECT_ID(N'dbo.AssessmentPayments', N'U') IS NULL
BEGIN
    RAISERROR('EduVance payment table is missing. Run earlier migrations first.', 16, 1);
    RETURN;
END;
GO
IF OBJECT_ID(N'dbo.PaymentAllocations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentAllocations
    (
        AllocationID INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_PaymentAllocations PRIMARY KEY,
        PaymentID INT NOT NULL,
        FeeCategory NVARCHAR(30) NOT NULL,
        AmountApplied DECIMAL(18,2) NOT NULL,
        CONSTRAINT FK_PaymentAllocations_Payments
            FOREIGN KEY (PaymentID)
            REFERENCES dbo.AssessmentPayments (PaymentID),
        CONSTRAINT UQ_PaymentAllocations_PaymentCategory
            UNIQUE (PaymentID, FeeCategory),
        CONSTRAINT CK_PaymentAllocations_FeeCategory
            CHECK (FeeCategory IN (N'Tuition',N'Miscellaneous',N'Other')),
        CONSTRAINT CK_PaymentAllocations_Nonzero
            CHECK (AmountApplied <> 0)
    );
END;
GO
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.PaymentAllocations')
      AND name = N'IX_PaymentAllocations_PaymentID'
)
BEGIN
    CREATE INDEX IX_PaymentAllocations_PaymentID
        ON dbo.PaymentAllocations (PaymentID)
        INCLUDE (FeeCategory, AmountApplied);
END;
GO
SELECT COUNT(*) AS ExistingPaymentsPreserved
FROM dbo.AssessmentPayments;
SELECT COUNT(*) AS ExplicitAllocationRows
FROM dbo.PaymentAllocations;
GO
