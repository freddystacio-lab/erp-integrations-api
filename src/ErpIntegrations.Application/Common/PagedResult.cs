namespace ErpIntegrations.Application.Common;

/// <summary>
/// Pagina de resultados con los metadatos que necesita el cliente para paginar.
/// </summary>
/// <typeparam name="T">Tipo de los elementos de la pagina.</typeparam>
/// <param name="Items">Elementos de la pagina actual.</param>
/// <param name="Page">Numero de pagina, empezando en 1.</param>
/// <param name="Size">Cantidad de elementos por pagina.</param>
/// <param name="Total">Cantidad total de elementos que cumplen el filtro.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int Size, long Total)
{
    /// <summary>Cantidad total de paginas disponibles.</summary>
    public int TotalPages => Size <= 0 ? 0 : (int)Math.Ceiling(Total / (double)Size);
}
