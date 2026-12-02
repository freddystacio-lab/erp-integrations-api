/* =====================================================================
   Procedure : usp_GetCustomerSummary
   Autor     : Jorge Galleguillos Schultzki
   Fecha     : 2026-11-30
   Descripcion: Resume la actividad comercial por cliente: cantidad de ordenes,
                monto total, ticket promedio y ultima orden sincronizada.

   Reglas de negocio:
     - Se consideran solo ordenes en estado Synced o Confirmed: las canceladas
       no deben alterar los indicadores de venta.
     - El monto se agrupa por moneda: sumar CLP con USD no es un total valido.
     - Los clientes sin ordenes no aparecen: el reporte es de actividad, no
       de cartera de clientes.
     - El ticket promedio se calcula sobre ordenes, no sobre lineas.

   Parametros:
     @Desde    DATE  - Fecha inicial, inclusiva. NULL = todo el historico.
     @Hasta    DATE  - Fecha final, inclusiva.   NULL = hoy.

   Retorna: codigo y nombre del cliente, moneda, ordenes, monto total,
            ticket promedio y fecha de la ultima orden.
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.usp_GetCustomerSummary
    @Desde DATE = NULL,
    @Hasta DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FechaDesde DATE = COALESCE(@Desde, '1900-01-01');
    DECLARE @FechaHasta DATE = COALESCE(@Hasta, CAST(GETDATE() AS DATE));

    SELECT
        c.Code                                       AS CustomerCode,
        c.Name                                       AS CustomerName,
        o.Currency,
        COUNT(DISTINCT o.Id)                         AS OrderCount,
        SUM(o.Total)                                 AS TotalAmount,
        AVG(o.Total)                                 AS AverageTicket,
        MAX(o.CreatedAt)                             AS LastOrderAt
    FROM dbo.SalesOrders o
    INNER JOIN dbo.Customers c ON c.Id = o.CustomerId
    WHERE CAST(o.CreatedAt AS DATE) BETWEEN @FechaDesde AND @FechaHasta
      AND o.Status IN ('Synced', 'Confirmed')
    GROUP BY c.Id, c.Code, c.Name, o.Currency
    ORDER BY TotalAmount DESC, c.Code;
END;
GO
