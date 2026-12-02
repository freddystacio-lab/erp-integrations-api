using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;
using ErpIntegrations.Application.Services;
using ErpIntegrations.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace ErpIntegrations.UnitTests.Services;

/// <summary>
/// Tests de los casos de uso de clientes.
/// </summary>
public sealed class CustomerServiceTests
{
    private readonly FakeCustomerRepository _customers = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private CustomerService CrearServicio() =>
        new(
            _customers,
            _unitOfWork,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)));

    [Fact]
    public async Task Create_ConCodigoNuevo_PersisteElClienteYNormalizaElCodigo()
    {
        var service = CrearServicio();
        var request = new CreateCustomerRequest { Code = "cli-001", Name = "Comercial Los Andes" };

        var result = await service.CreateAsync(request, CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Value!.Code.Should().Be("CLI-001");
        result.Value.CreatedAt.Should().Be(new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc));
        _customers.Items.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Create_ConCodigoDuplicado_DevuelveConflictoYNoGuarda()
    {
        var service = CrearServicio();
        await service.CreateAsync(
            new CreateCustomerRequest { Code = "CLI-001", Name = "Comercial Los Andes" },
            CancellationToken.None);

        var result = await service.CreateAsync(
            new CreateCustomerRequest { Code = "cli-001", Name = "Otro cliente" },
            CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.Conflict);
        _customers.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Create_ConCorreoDuplicado_DevuelveConflicto()
    {
        var service = CrearServicio();
        await service.CreateAsync(
            new CreateCustomerRequest
            {
                Code = "CLI-001",
                Name = "Comercial Los Andes",
                Email = "contacto@losandes.cl"
            },
            CancellationToken.None);

        var result = await service.CreateAsync(
            new CreateCustomerRequest
            {
                Code = "CLI-002",
                Name = "Otra empresa",
                Email = "CONTACTO@losandes.cl"
            },
            CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.Conflict);
        _customers.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task GetById_CuandoNoExiste_DevuelveNoEncontrado()
    {
        var service = CrearServicio();

        var result = await service.GetByIdAsync(42, CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.NotFound);
    }
}
