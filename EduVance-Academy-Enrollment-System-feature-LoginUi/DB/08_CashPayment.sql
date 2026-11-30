USE [EduVance];
GO
-- Phase 4: cash tendered and change are distinct from the amount applied.
-- Safe to rerun; it does not delete or modify existing payments.
IF OBJECT_ID(N'dbo.AssessmentPayments', N'U') IS NULL
BEGIN
    RAISERROR('Create the EduVance database tables first.',16,1);
    RETURN;
END;
GO
IF COL_LENGTH('dbo.AssessmentPayments', 'CashTendered') IS NULL
    ALTER TABLE dbo.AssessmentPayments ADD CashTendered DECIMAL(18,2) NULL;
GO
IF COL_LENGTH('dbo.AssessmentPayments', 'ChangeGiven') IS NULL
    ALTER TABLE dbo.AssessmentPayments ADD ChangeGiven DECIMAL(18,2) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_AssessmentPayments_CashTendered' AND parent_object_id = OBJECT_ID(N'dbo.AssessmentPayments'))
    ALTER TABLE dbo.AssessmentPayments WITH CHECK ADD CONSTRAINT CK_AssessmentPayments_CashTendered CHECK (CashTendered IS NULL OR CashTendered >= 0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_AssessmentPayments_ChangeGiven' AND parent_object_id = OBJECT_ID(N'dbo.AssessmentPayments'))
    ALTER TABLE dbo.AssessmentPayments WITH CHECK ADD CONSTRAINT CK_AssessmentPayments_ChangeGiven CHECK (ChangeGiven IS NULL OR ChangeGiven >= 0);
GO
SELECT TOP (20) PaymentID, PaymentMethod, AmountChange AS AppliedPayment,
       CashTendered, ChangeGiven, ReceiptNumber
FROM dbo.AssessmentPayments ORDER BY PaymentID DESC;
GO
