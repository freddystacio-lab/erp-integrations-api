using ErpIntegrations.Application.Common;
using FluentAssertions;
using Xunit;

namespace ErpIntegrations.UnitTests.Common;

/// <summary>
/// Tests de la normalizacion de los parametros de paginado.
/// </summary>
public sealed class PaginationParametersTests
{
    [Fact]
    public void Create_ConSizeMayorAlMaximo_LimitaA100()
    {
        var pagination = PaginationParameters.Create(page: 1, size: 5000);

        pagination.Size.Should().Be(PaginationParameters.MaxSize);
    }

    [Fact]
    public void Create_ConPaginaCero_UsaLaPaginaPorDefecto()
    {
        var pagination = PaginationParameters.Create(page: 0, size: null);

        pagination.Page.Should().Be(PaginationParameters.DefaultPage);
        pagination.Size.Should().Be(PaginationParameters.DefaultSize);
        pagination.Skip.Should().Be(0);
    }
}
