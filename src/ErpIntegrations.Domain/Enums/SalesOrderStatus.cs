namespace ErpIntegrations.Domain.Enums;

/// <summary>
/// Estado del ciclo de vida de una orden sincronizada desde el ERP.
/// </summary>
public enum SalesOrderStatus
{
    /// <summary>Orden creada localmente, todavia no validada contra el ERP.</summary>
    Pending = 0,

    /// <summary>Orden recibida del ERP y persistida de forma correcta.</summary>
    Synced = 1,

    /// <summary>Orden persistida y acuse de recibo entregado al ERP.</summary>
    Confirmed = 2,

    /// <summary>Orden anulada; no debe procesarse.</summary>
    Cancelled = 3
}
