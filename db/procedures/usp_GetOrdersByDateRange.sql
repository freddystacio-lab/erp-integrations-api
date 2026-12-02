/* =====================================================================
   Procedure : usp_GetOrdersByDateRange
   Autor     : Jorge Galleguillos Schultzki
   Fecha     : 2026-11-30
   Descripcion: Devuelve las ordenes sincronizadas en un rango de fechas, con
                el detalle de lineas y el nombre del cliente.

   Reglas de negocio:
     - El rango es inclusivo en ambas fechas.
     - Por defecto se excluyen las ordenes canceladas: no aportan a la
       facturacion y distorten los totales.
     - El total se recalcula en la consulta a partir de las lineas, de modo que
       un total guardado desactualizado no altera el reporte.
     - Si @Desde es NULL se toma el inicio de la historia; si @Hasta es NULL,
       la fecha actual.

   Parametros:
     @Desde    DATE   - Fecha inicial, inclusiva.
     @Hasta    DATE   - Fecha final, inclusiva.
     @CustomerId INT  - Filtro opcional por cliente. NULL = todos.
     @IncluirCanceladas BIT - 1 para incluir las ordenes canceladas.

   Retorna: ExternalRef, fecha, cliente, estado, moneda, total y lineas.
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.usp_GetOrdersByDateRange
    @Desde             DATE         = NULL,
    @Hasta             DATE         = NULL,
    @CustomerId        INT          = NULL,
    @IncluirCanceladas BIT          = 0
AS
BEGIN
    SET NOCOUNT ON;

    -- Se normalizan los limites una sola vez para que el filtro sea el mismo
    -- en el CTE y en la consulta final.
    DECLARE @FechaDesde DATE = COALESCE(@Desde, '1900-01-01');
    DECLARE @FechaHasta DATE = COALESCE(@Hasta, CAST(GETDATE() AS DATE));

    IF @FechaDesde > @FechaHasta
    {
        RAISERROR('La fecha inicial (%s) no puede ser posterior a la fecha final (%s).',
                  16, 1, @FechaDesde, @FechaHasta);
        RETURN;
    END;

    ;WITH OrdenesEnRango AS
    (
        SELECT
            o.Id,
            o.ExternalRef,
            o.CreatedAt,
            o.Status,
            o.Currency,
            o.CustomerId,
            c.Code AS CustomerCode,
            c.Name AS CustomerName
        FROM dbo.SalesOrders o
        INNER JOIN dbo.Customers c ON c.Id = o.CustomerId
        WHERE CAST(o.CreatedAt AS DATE) BETWEEN @FechaDesde AND @FechaHasta
          AND (@CustomerId IS NULL OR o.CustomerId = @CustomerId)
          AND (@IncluirCanceladas = 1 OR o.Status <> 'Cancelled')
    )
    SELECT
        e.ExternalRef,
        e.CreatedAt,
        e.CustomerCode,
        e.CustomerName,
        e.Status,
        e.Currency,
        l.Sku,
        l.Quantity,
        l.UnitPrice,
        l.DiscountPercent,
        l.LineTotal,
        SUM(l.LineTotal) OVER (PARTITION BY e.Id) AS OrderTotal
    FROM OrdenesEnRango e
    INNER JOIN dbo.SalesOrderLines l ON l.SalesOrderId = e.Id
    ORDER BY e.CreatedAt DESC, e.ExternalRef, l.Id;
END;
GO
