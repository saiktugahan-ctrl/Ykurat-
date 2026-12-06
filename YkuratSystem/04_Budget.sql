USE YkuratDB;
GO

-- One row per delivery received from a supplier (the Delivery Receipt, DR)
IF OBJECT_ID('dbo.DeliveryReceipts', 'U') IS NULL
CREATE TABLE dbo.DeliveryReceipts (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    DrNumber        NVARCHAR(20)  NOT NULL UNIQUE,
    PurchaseOrderId INT NOT NULL REFERENCES dbo.PurchaseOrders(Id),
    DateReceived    DATETIME NOT NULL DEFAULT GETDATE(),
    ReceivedBy      NVARCHAR(100) NOT NULL,
    Remarks         NVARCHAR(200) NULL
);
GO

-- One row per item in that delivery (delivered, accepted, rejected)
IF OBJECT_ID('dbo.DeliveryReceiptItems', 'U') IS NULL
CREATE TABLE dbo.DeliveryReceiptItems (
    Id                INT IDENTITY(1,1) PRIMARY KEY,
    DeliveryReceiptId INT NOT NULL REFERENCES dbo.DeliveryReceipts(Id),
    ItemId            INT NOT NULL REFERENCES dbo.Items(Id),
    QuantityDelivered INT NOT NULL,
    QuantityAccepted  INT NOT NULL,
    QuantityRejected  INT NOT NULL DEFAULT 0,
    Remarks           NVARCHAR(200) NULL,
    CONSTRAINT CK_DRI_Qty CHECK (QuantityDelivered >= 0 AND QuantityAccepted >= 0
        AND QuantityRejected >= 0 AND QuantityAccepted + QuantityRejected = QuantityDelivered)
);
GO

-- One row per issuance (Issuance Slip / Acknowledgment Receipt, IS/AR)
IF OBJECT_ID('dbo.IssuanceSlips', 'U') IS NULL
CREATE TABLE dbo.IssuanceSlips (
    Id               INT IDENTITY(1,1) PRIMARY KEY,
    IsNumber         NVARCHAR(20)  NOT NULL UNIQUE,
    RequisitionId    INT NOT NULL REFERENCES dbo.Requisitions(Id),
    IssuedTo         NVARCHAR(100) NOT NULL,
    IssuedBy         NVARCHAR(100) NOT NULL,
    DateIssued       DATETIME NOT NULL DEFAULT GETDATE(),
    AcknowledgedBy   NVARCHAR(100) NULL,
    DateAcknowledged DATETIME NULL,
    Status           NVARCHAR(20) NOT NULL DEFAULT 'Prepared',
    CONSTRAINT CK_IS_Status CHECK (Status IN ('Prepared', 'Acknowledged'))
);
GO

IF OBJECT_ID('dbo.IssuanceSlipItems', 'U') IS NULL
CREATE TABLE dbo.IssuanceSlipItems (
    Id             INT IDENTITY(1,1) PRIMARY KEY,
    IssuanceSlipId INT NOT NULL REFERENCES dbo.IssuanceSlips(Id),
    ItemId         INT NOT NULL REFERENCES dbo.Items(Id),
    Quantity       INT NOT NULL CHECK (Quantity > 0)
);
GO

SELECT name FROM sys.tables ORDER BY name;