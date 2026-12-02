/* =====================================================================
   Archivo    : seed.sql
   Autor      : Jorge Galleguillos Schultzki
   Fecha      : 2026-11-30
   Descripcion: Datos de ejemplo para desarrollo. Todos los datos son
                sinteticos: no hay clientes, correos, RUT ni productos reales.

   Uso        : se ejecuta despues de schema.sql. En docker compose queda
                montado en /docker-entrypoint-initdb.d y se aplica solo al
                crear el contenedor por primera vez.

   Nota       : los precios son de ejemplo. No corresponden a ningun servicio
                real ni a ninguna tarifa publicada.

   Historial:
     2026-11-30  Creacion inicial.
   ===================================================================== */

SET NOCOUNT ON;
GO

INSERT INTO dbo.Customers (Code, Name, TaxId, Email, CreatedAt)
VALUES
    ('CLI-001', 'Comercial Los Andes Ltda.',      '76.000.001-1', 'contacto@losandes.cl',    SYSUTCDATETIME()),
    ('CLI-002', 'Servicios Sur del Pais SpA',      '76.000.002-2', 'administracion@sursur.cl', SYSUTCDATETIME()),
    ('CLI-003', 'Distribuidora Cordillera Ltda.',  '76.000.003-3', 'facturacion@cordillera.cl', SYSUTCDATETIME());
GO

INSERT INTO dbo.Products (Sku, Name, UnitPrice, Currency, IsActive, CreatedAt)
VALUES
    ('SKU-100', 'Servicio mensual de soporte',     1990.00, 'CLP', 1, SYSUTCDATETIME()),
    ('SKU-200', 'Plan de implementacion',         250000.00, 'CLP', 1, SYSUTCDATETIME()),
    ('SKU-300', 'Licencia anual adicional',         890.00, 'CLP', 1, SYSUTCDATETIME()),
    ('SKU-400', 'Producto retirado del catalogo',   450.00, 'CLP', 0, SYSUTCDATETIME());
GO

/* Orden de ejemplo ya sincronizada, con su detalle. */
INSERT INTO dbo.SalesOrders (ExternalRef, CustomerId, Status, Total, Currency, CreatedAt)
VALUES ('ERP-1001', 1, 'Confirmed', 3880.00, 'CLP', DATEADD(DAY, -3, SYSUTCDATETIME()));
GO

INSERT INTO dbo.SalesOrderLines (SalesOrderId, ProductId, Quantity, UnitPrice, DiscountPercent, LineTotal)
VALUES
    (1, 1, 1, 1990.00, 0.00, 1990.00),
    (1, 3, 2,  945.00, 0.00, 1890.00);
GO

/* Fila de la bitacora de fallos: sirve para probar los reportes de error. */
INSERT INTO dbo.IntegrationFailures (Source, ExternalRef, Reason, Payload, HttpStatusCode, OccurredAt)
VALUES
(
    'erp-sync',
    'ERP-0999',
    'sku-no-encontrado-en-erp: El SKU ''SKU-999'' no existe en el catalogo.',
    '{"orderNo":"ERP-0999","custCode":"CLI-001","curr":"CLP"}',
    404,
    DATEADD(HOUR, -6, SYSUTCDATETIME())
);
GO

PRINT 'Datos de ejemplo cargados.';
GO
