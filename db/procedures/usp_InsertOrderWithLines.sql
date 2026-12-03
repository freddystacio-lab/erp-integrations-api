/* ---------------------------------------------------------------------
   Tipo de tabla que usa el procedimiento para recibir el detalle.
   Se declara antes del procedure porque SQL Server exige que el tipo exista
   al momento de compilar el procedimiento.
   --------------------------------------------------------------------- */
CREATE TYPE dbo.OrderLineInput AS TABLE
(
    ProductId        INT           NOT NULL,
    Quantity         INT           NOT NULL,
    UnitPrice        DECIMAL(18,2) NOT NULL,
    DiscountPercent  DECIMAL(5,2)  NOT NULL DEFAULT (0)
);
GO

/* =====================================================================
   Procedure : usp_InsertOrderWithLines
   Autor     : Jorge Galleguillos Schultzki
   Fecha     : 2026-11-30
   Descripcion: Inserta una orden con sus lineas en una sola transaccion.
                Es el camino seguro para el proceso de carga masiva: si una
                linea falla, no queda una orden a medias.

   Reglas de negocio:
     - Todo el alta ocurre dentro de una transaccion: o se guarda la orden
       completa, o no se guarda nada.
     - Si el ExternalRef ya existe, la operacion es idempotente: se devuelve
       el Id de la orden existente y no se inserta un duplicado.
     - El total de la orden se calcula con las mismas reglas de la aplicacion:
       descuento por linea y redondeo a dos decimales.
     - Si el producto no existe, la operacion falla completa: no se admiten
       ordenes con lineas huerfanas.

   Parametros:
     @ExternalRef NVARCHAR(64)  - Referencia de la orden en el ERP.
     @CustomerId  INT            - Id del cliente en dbo.Customers.
     @Currency    CHAR(3)        - Codigo ISO 4217 de la moneda.
     @CreatedAt   DATETIME2(3)   - Fecha de emision de la orden.
     @Lines       TABLE          - Detalle: ProductId, Quantity, UnitPrice,
                                   DiscountPercent.
     @OrderId     INT OUTPUT     - Id de la orden insertada o ya existente.

   Retorna: @OrderId con el identificador de la orden.
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.usp_InsertOrderWithLines
    @ExternalRef NVARCHAR(64),
    @CustomerId  INT,
    @Currency    CHAR(3),
    @CreatedAt   DATETIME2(3),
    @Lines       dbo.OrderLineInput READONLY,
    @OrderId     INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Idempotencia: si la orden ya fue cargada, se devuelve la existente.
        SET @OrderId = NULL;
        SELECT @OrderId = Id
        FROM dbo.SalesOrders WITH (UPDLOCK, HOLDLOCK)
        WHERE ExternalRef = @ExternalRef;

        IF @OrderId IS NOT NULL
        BEGIN
            COMMIT TRANSACTION;
            RETURN;
        END;

        IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Id = @CustomerId)
        BEGIN
            RAISERROR('El cliente %d no existe en dbo.Customers.', 16, 1, @CustomerId);
            ROLLBACK TRANSACTION;
            RETURN;
        END;

        IF NOT EXISTS (SELECT 1 FROM @Lines)
        BEGIN
            RAISERROR('La orden %s no tiene lineas de detalle.', 16, 1, @ExternalRef);
            ROLLBACK TRANSACTION;
            RETURN;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM @Lines l
            LEFT JOIN dbo.Products p ON p.Id = l.ProductId
            WHERE p.Id IS NULL
        )
        BEGIN
            RAISERROR('Alguna linea de la orden %s referencia un producto inexistente.', 16, 1, @ExternalRef);
            ROLLBACK TRANSACTION;
            RETURN;
        END;

        INSERT INTO dbo.SalesOrders (ExternalRef, CustomerId, Status, Total, Currency, CreatedAt)
        VALUES
        (
            @ExternalRef,
            @CustomerId,
            'Synced',
            0,
            @Currency,
            ISNULL(@CreatedAt, SYSUTCDATETIME())
        );

        SET @OrderId = SCOPE_IDENTITY();

        INSERT INTO dbo.SalesOrderLines
        (
            SalesOrderId,
            ProductId,
            Quantity,
            UnitPrice,
            DiscountPercent,
            LineTotal
        )
        SELECT
            @OrderId,
            l.ProductId,
            l.Quantity,
            l.UnitPrice,
            l.DiscountPercent,
            -- Misma regla de la aplicacion: descuento aplicado sobre el bruto
            -- y redondeo hacia arriba en los empates.
            ROUND(l.Quantity * l.UnitPrice * (1 - (l.DiscountPercent / 100)), 2)
        FROM @Lines l;

        UPDATE o
        SET o.Total = (SELECT SUM(l.LineTotal) FROM dbo.SalesOrderLines l WHERE l.SalesOrderId = o.Id)
        FROM dbo.SalesOrders o
        WHERE o.Id = @OrderId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO
