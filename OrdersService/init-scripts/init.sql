-- יצירת מסד נתונים OrdersDb
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'OrdersDb')
BEGIN
    CREATE DATABASE OrdersDb;
END
GO

USE OrdersDb;
GO

IF OBJECT_ID('ORDERS.OrderItems', 'U') IS NOT NULL
    DROP TABLE ORDERS.OrderItems;
GO

-- מחיקת Orders
IF OBJECT_ID('ORDERS.Orders', 'U') IS NOT NULL
    DROP TABLE ORDERS.Orders;
GO

-- יצירת סכמה ORDERS
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = N'ORDERS')
BEGIN
    EXEC('CREATE SCHEMA ORDERS');
END
GO


IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Orders' AND schema_id = SCHEMA_ID('ORDERS'))
BEGIN
    CREATE TABLE ORDERS.Orders (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        CustomerId NVARCHAR(100) NOT NULL,
        Status INT NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        Version ROWVERSION NOT NULL,
        TotalAmount DECIMAL(18,2) NOT NULL
    );
END
GO

-- יצירת טבלת OrderItems
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'OrderItems' AND schema_id = SCHEMA_ID('ORDERS'))
BEGIN
    CREATE TABLE ORDERS.OrderItems (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
OrderId UNIQUEIDENTIFIER NOT NULL,
        Sku NVARCHAR(100) NOT NULL,
        Quantity INT NOT NULL,
        UnitPrice DECIMAL(18,2) NOT NULL,
        CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId)
            REFERENCES ORDERS.Orders(Id)
            ON DELETE CASCADE
    );
END
GO
