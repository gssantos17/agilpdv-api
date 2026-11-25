using AgilPdv.Domain.Helpers;
using FluentAssertions;

namespace AgilPdv.UnitTests.Services;

public class CalculosVendaTests
{
    [Fact]
    public void CalcularSubtotalItem_DeveArredondarCadaItemAntesDeSomar()
    {
        var primeiroItem = CalculosVendaHelper.CalcularSubtotalItem(1m, 1.005m);
        var segundoItem = CalculosVendaHelper.CalcularSubtotalItem(1m, 1.005m);

        (primeiroItem + segundoItem).Should().Be(2.00m);
        decimal.Round(1.005m + 1.005m, 2, MidpointRounding.ToEven)
            .Should().Be(2.01m);
    }
}
