-- Purchasing module tables for Ykurat Motorparts (run AFTER the Requisition/Inventory tables exist).
-- Safe to run more than once. Nothing is deleted; Suppliers use IsActive instead of delete.
USE YkuratDB;
GO

IF OBJECT_ID('dbo.Suppliers', 'U') IS NULL
CREATE TABLE dbo.Suppliers (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    Name          NVARCHAR(100) NOT NULL UNIQUE,
    ContactNumber NVARCHAR(50)  NULL,
    Address       NVARCHAR(200) NULL,
    IsActive      BIT NOT NULL DEFAULT 1
);
GO

IF OBJECT_ID('dbo.SupplierQuotations', 'U') IS NULL
CREATE TABLE dbo.SupplierQuotations (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    ReplenishmentFormId INT NOT NULL REFERENCES dbo.ReplenishmentForms(Id),
    SupplierId          INT NOT NULL REFERENCES dbo.Suppliers(Id),
    UnitPrice           DECIMAL(12,2) NOT NULL,
    Specifications      NVARCHAR(200) NULL,
    LeadTimeDays        INT NOT NULL DEFAULT 1,
    DateRecorded        DATETIME NOT NULL DEFAULT GETDATE(),
    IsSelected          BIT NOT NULL DEFAULT 0
);
GO

IF OBJECT_ID('dbo.PurchaseOrders', 'U') IS NULL
CREATE TABLE dbo.PurchaseOrders (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    PoNumber            NVARCHAR(20) NOT NULL UNIQUE,
    ReplenishmentFormId INT NOT NULL REFERENCES dbo.ReplenishmentForms(Id),
    SupplierId          INT NOT NULL REFERENCES dbo.Suppliers(Id),
    TotalAmount         DECIMAL(12,2) NOT NULL,
    PaymentMethod       NVARCHAR(20) NOT NULL,
    Status              NVARCHAR(20) NOT NULL DEFAULT 'Ordered',
    DateCreated         DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_PO_Payment CHECK (PaymentMethod IN ('COD', 'Bank transfer')),
    CONSTRAINT CK_PO_Status  CHECK (Status IN ('Ordered', 'Received', 'Cancelled'))
);
GO

IF OBJECT_ID('dbo.PurchaseOrderItems', 'U') IS NULL
CREATE TABLE dbo.PurchaseOrderItems (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    PurchaseOrderId INT NOT NULL REFERENCES dbo.PurchaseOrders(Id),
    ItemId          INT NOT NULL REFERENCES dbo.Items(Id),
    Quantity        INT NOT NULL,
    UnitPrice       DECIMAL(12,2) NOT NULL
);
GO

-- Starter suppliers (edit later in the Suppliers page)
IF NOT EXISTS (SELECT 1 FROM dbo.Suppliers)
INSERT INTO dbo.Suppliers (Name, ContactNumber, Address) VALUES
('Cebu Industrial Supply',  '0917-000-0001', 'Cebu City'),
('Mactan Hardware',         '0917-000-0002', 'Lapu-Lapu City'),
('Lapu-Lapu Tools Trading', '0917-000-0003', 'Lapu-Lapu City');
GO

SELECT name FROM sys.tables ORDER BY name;
