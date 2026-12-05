-- Monthly purchasing budget for Ykurat Motorparts. Safe to run more than once.
-- Nothing is deleted: every change to the limit is added as a new row (history).
USE YkuratDB;
GO

IF OBJECT_ID('dbo.BudgetSettings', 'U') IS NULL
CREATE TABLE dbo.BudgetSettings (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    MonthlyLimit DECIMAL(12,2) NOT NULL,
    DateSet      DATETIME NOT NULL DEFAULT GETDATE(),
    Note         NVARCHAR(200) NULL,
    CONSTRAINT CK_Budget_Positive CHECK (MonthlyLimit > 0)
);
GO

-- Monthly purchasing budget: PHP 100,000 (change it later in the Budget tab; every change is kept as history)
IF NOT EXISTS (SELECT 1 FROM dbo.BudgetSettings)
INSERT INTO dbo.BudgetSettings (MonthlyLimit, Note)
VALUES (100000.00, 'Monthly budget set by the group');
GO

SELECT * FROM dbo.BudgetSettings;
