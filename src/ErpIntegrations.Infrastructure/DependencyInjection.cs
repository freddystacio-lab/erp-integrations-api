using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Mapping;
using ErpIntegrations.Application.Services;
using ErpIntegrations.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace ErpIntegrations.Infrastructure;

/// <summary>
/// Registro de dependencias de la capa de infraestructura.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registra repositorios y casos de uso de la aplicacion.
    /// La configuracion del DbContext y del cliente HTTP queda en el composition root (la API),
    /// que es el unico lugar que conoce el proveedor de base de datos y la URL del ERP.
    /// </summary>
    /// <param name="services">Contenedor de servicios.</param>
    /// <returns>El mismo contenedor, para permitir encadenar llamadas.</returns>
    public static IServiceCollection AddErpInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ISalesOrderRepository, SalesOrderRepository>();
        services.AddScoped<IIntegrationFailureRepository, IntegrationFailureRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        services.AddScoped<IErpOrderMapper, ErpOrderMapper>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IOrderSyncService, OrderSyncService>();

        return services;
    }
}
