namespace ErpIntegrations.Application.Common;

/// <summary>
/// Parametros de paginado ya normalizados.
/// Se centraliza aqui para que ningun endpoint acepte <c>size=100000</c> por accidente.
/// </summary>
/// <param name="Page">Numero de pagina, empezando en 1.</param>
/// <param name="Size">Cantidad de elementos por pagina.</param>
public sealed record PaginationParameters(int Page, int Size)
{
    /// <summary>Pagina por defecto.</summary>
    public const int DefaultPage = 1;

    /// <summary>Cantidad de elementos por defecto.</summary>
    public const int DefaultSize = 20;

    /// <summary>Cantidad maxima de elementos por pagina.</summary>
    public const int MaxSize = 100;

    /// <summary>
    /// Normaliza los parametros recibidos por query string.
    /// </summary>
    /// <param name="page">Pagina solicitada.</param>
    /// <param name="size">Cantidad solicitada.</param>
    /// <returns>Parametros dentro de rango.</returns>
    public static PaginationParameters Create(int? page, int? size) =>
        new(
            Math.Max(page ?? DefaultPage, DefaultPage),
            Math.Clamp(size ?? DefaultSize, 1, MaxSize));

    /// <summary>Cantidad de registros a omitir para llegar a la pagina solicitada.</summary>
    public int Skip => (Page - 1) * Size;
}
