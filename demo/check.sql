SET NOCOUNT ON;
DECLARE @lines dbo.OrderLineInput, @first int, @again int, @customer int;
SELECT @customer = Id FROM dbo.Customers WHERE Code = 'CLI-001';
INSERT @lines SELECT Id, 2, 100, 10 FROM dbo.Products WHERE Sku = 'SKU-100';
BEGIN TRANSACTION;
EXEC dbo.usp_InsertOrderWithLines 'SP-DEMO', @customer, 'CLP', '20261120', @lines, @first OUTPUT;
EXEC dbo.usp_InsertOrderWithLines 'SP-DEMO', @customer, 'CLP', '20261120', @lines, @again OUTPUT;
IF @first IS NULL OR @first <> @again OR NOT EXISTS
    (SELECT 1 FROM dbo.SalesOrders WHERE Id = @first AND Total = 180)
    THROW 50002, 'Fallo de total o idempotencia', 1;
EXEC dbo.usp_GetOrdersByDateRange '20261120', '20261120', @customer;
EXEC dbo.usp_GetCustomerSummary '20261120', '20261120';
BEGIN TRY
    INSERT dbo.SalesOrders (ExternalRef, CustomerId, Status, Total, Currency)
    VALUES ('SP-DEMO', @customer, 'Synced', 0, 'CLP');
    THROW 50003, 'El indice permitio un duplicado', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
END CATCH;
IF @@TRANCOUNT > 0 ROLLBACK;
