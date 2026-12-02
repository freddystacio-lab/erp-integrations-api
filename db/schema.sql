/* =====================================================================
   Archivo    : schema.sql
   Autor      : Jorge Galleguillos Schultzki
   Fecha      : 2026-11-30
   Descripcion: Esquema de la base de datos de la integracion con el ERP.
                Tablas, indices y vista de soporte a los reportes.

   Motor      : SQL Server 2019 o superior.
   Ejecucion  : se aplica una sola vez sobre una base vacia.
                Con docker compose se aplica solo al crear el contenedor,
                porque el script queda montado en /docker-entrypoint-initdb.d.

   Reglas de negocio:
     - Code (cliente), Sku (producto) y ExternalRef (orden) son claves naturales
       y no pueden repetirse: la unicidad se garantiza con indices, no solo
       con validaciones en la aplicacion.
     - ExternalRef es la clave de idempotencia de la sincronizacion: si el ERP
       reenvia una orden, el indice unico impide el duplicado.
     - Los importes se guardan con precision 18,2 (16 digitos enteros + 2 decimales).
     - Los estados de orden se guardan como texto para que el log sea legible
       y no dependa del orden de los valores del enum.

   Nota: la aplicacion NO crea ni altera el esquema. Este archivo es la
   fuente de verdad del modelo de datos en base de datos.

   Historial:
     2026-11-30  Creacion inicial.
   ===================================================================== */

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   Tabla   : dbo.Customers
   Proposito: proyeccion local de los clientes que el ERP mantiene como maestro.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Customers
(
    Id         INT             IDENTITY(1, 1) NOT NULL,
    Code       NVARCHAR(32)    NOT NULL,
    Name       NVARCHAR(200)   NOT NULL,
    TaxId      NVARCHAR(32)    NULL,
    Email      NVARCHAR(256)   NULL,
    CreatedAt  DATETIME2(3)    NOT NULL CONSTRAINT DF_Customers_CreatedAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (Id)
);
GO

/* El codigo es la clave de negocio del cliente en el ERP. */
CREATE UNIQUE NONCLUSTERED INDEX UX_Customers_Code
    ON dbo.Customers (Code);
GO

/* Indice unico filtrado: en SQL Server dos NULL se consideran iguales, asi que
   sin el filtro solo se podria guardar un cliente sin correo. */
CREATE UNIQUE NONCLUSTERED INDEX UX_Customers_Email
    ON dbo.Customers (Email)
    WHERE Email IS NOT NULL;
GO

/* ---------------------------------------------------------------------
   Tabla   : dbo.Products
   Proposito: catalogo de productos proyectado desde el ERP.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Products
(
    Id         INT             IDENTITY(1, 1) NOT NULL,
    Sku        NVARCHAR(32)    NOT NULL,
    Name       NVARCHAR(200)   NOT NULL,
    UnitPrice  DECIMAL(18, 2)  NOT NULL CONSTRAINT DF_Products_UnitPrice DEFAULT (0),
    Currency   CHAR(3)         NOT NULL,
    IsActive   BIT             NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT (1),
    CreatedAt  DATETIME2(3)    NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_Products PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Products_UnitPrice CHECK (UnitPrice >= 0),
    CONSTRAINT CK_Products_Currency CHECK (Currency LIKE '[A-Z][A-Z][A-Z]')
);
GO

CREATE UNIQUE NONCLUSTERED INDEX UX_Products_Sku
    ON dbo.Products (Sku);
GO

/* ---------------------------------------------------------------------
   Tabla   : dbo.SalesOrders
   Proposito: ordenes de venta recibidas del ERP y transformadas al modelo propio.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.SalesOrders
(
    Id           INT             IDENTITY(1, 1) NOT NULL,
    ExternalRef  NVARCHAR(64)    NOT NULL,
    CustomerId   INT             NOT NULL,
    Status       NVARCHAR(20)    NOT NULL CONSTRAINT DF_SalesOrders_Status DEFAULT ('Pending'),
    Total        DECIMAL(18, 2)  NOT NULL CONSTRAINT DF_SalesOrders_Total DEFAULT (0),
    Currency     CHAR(3)         NOT NULL,
    CreatedAt    DATETIME2(3)    NOT NULL CONSTRAINT DF_SalesOrders_CreatedAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_SalesOrders PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_SalesOrders_Customers FOREIGN KEY (CustomerId)
        REFERENCES dbo.Customers (Id)
        ON DELETE NO ACTION,
    CONSTRAINT CK_SalesOrders_Status CHECK (Status IN ('Pending', 'Synced', 'Confirmed', 'Cancelled')),
    CONSTRAINT CK_SalesOrders_Total CHECK (Total >= 0)
);
GO

/* Clave de idempotencia: el ERP puede reenviar la misma orden. */
CREATE UNIQUE NONCLUSTERED INDEX UX_SalesOrders_ExternalRef
    ON dbo.SalesOrders (ExternalRef);
GO

/* Indice no clustered de apoyo al reporte por rango de fechas
   (usp_GetOrdersByDateRange). */
CREATE NONCLUSTERED INDEX IX_SalesOrders_CreatedAt
    ON dbo.SalesOrders (CreatedAt)
    INCLUDE (ExternalRef, Status, Total, Currency);
GO

CREATE NONCLUSTERED INDEX IX_SalesOrders_CustomerId
    ON dbo.SalesOrders (CustomerId)
    INCLUDE (ExternalRef, Status, Total);
GO

/* ---------------------------------------------------------------------
   Tabla   : dbo.SalesOrderLines
   Proposito: detalle de las ordenes. LineTotal se calcula en la aplicacion
              con la misma regla de redondeo que usa el ERP.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.SalesOrderLines
(
    Id               INT             IDENTITY(1, 1) NOT NULL,
    SalesOrderId     INT             NOT NULL,
    ProductId        INT             NOT NULL,
    Quantity         INT             NOT NULL,
    UnitPrice        DECIMAL(18, 2)  NOT NULL,
    DiscountPercent  DECIMAL(5, 2)   NOT NULL CONSTRAINT DF_SalesOrderLines_Discount DEFAULT (0),
    LineTotal        DECIMAL(18, 2)  NOT NULL,

    CONSTRAINT PK_SalesOrderLines PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_SalesOrderLines_SalesOrders FOREIGN KEY (SalesOrderId)
        REFERENCES dbo.SalesOrders (Id)
        ON DELETE CASCADE,
    CONSTRAINT FK_SalesOrderLines_Products FOREIGN KEY (ProductId)
        REFERENCES dbo.Products (Id)
        ON DELETE NO ACTION,
    CONSTRAINT CK_SalesOrderLines_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_SalesOrderLines_UnitPrice CHECK (UnitPrice >= 0),
    CONSTRAINT CK_SalesOrderLines_Discount CHECK (DiscountPercent BETWEEN 0 AND 100),
    CONSTRAINT CK_SalesOrderLines_LineTotal CHECK (LineTotal >= 0)
);
GO

CREATE NONCLUSTERED INDEX IX_SalesOrderLines_SalesOrderId
    ON dbo.SalesOrderLines (SalesOrderId);
GO

CREATE NONCLUSTERED INDEX IX_SalesOrderLines_ProductId
    ON dbo.SalesOrderLines (ProductId)
    INCLUDE (Quantity, LineTotal);
GO

/* ---------------------------------------------------------------------
   Tabla   : dbo.IntegrationFailures
   Proposito: bitacora de fallos de integracion. Permite reintentar manualmente
              lo que fallo y auditar que llego desde el ERP.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.IntegrationFailures
(
    Id              INT             IDENTITY(1, 1) NOT NULL,
    Source          NVARCHAR(50)    NOT NULL,
    ExternalRef     NVARCHAR(64)    NOT NULL,
    Reason          NVARCHAR(1000)  NOT NULL,
    Payload         NVARCHAR(MAX)   NULL,
    HttpStatusCode  INT             NULL,
    OccurredAt      DATETIME2(3)    NOT NULL CONSTRAINT DF_IntegrationFailures_OccurredAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_IntegrationFailures PRIMARY KEY CLUSTERED (Id)
);
GO

CREATE NONCLUSTERED INDEX IX_IntegrationFailures_OccurredAt
    ON dbo.IntegrationFailures (OccurredAt DESC);
GO

CREATE NONCLUSTERED INDEX IX_IntegrationFailures_ExternalRef
    ON dbo.IntegrationFailures (ExternalRef);
GO

/* ---------------------------------------------------------------------
   Vista    : dbo.vw_OrderSummary
   Proposito: resumen de ordenes con el nombre del cliente y la cantidad de
              lineas. Es la base de los reportes: no se duplica la logica de
              agregacion en cada consulta.
   --------------------------------------------------------------------- */
CREATE VIEW dbo.vw_OrderSummary
AS
SELECT
    o.Id                AS OrderId,
    o.ExternalRef,
    o.CreatedAt,
    o.Status,
    o.Currency,
    o.Total,
    c.Id                AS CustomerId,
    c.Code              AS CustomerCode,
    c.Name              AS CustomerName,
    (SELECT COUNT(1) FROM dbo.SalesOrderLines l WHERE l.SalesOrderId = o.Id) AS LineCount
FROM dbo.SalesOrders o
INNER JOIN dbo.Customers c ON c.Id = o.CustomerId;
GO

PRINT 'Esquema erp-integrations-api aplicado correctamente.';
GO
