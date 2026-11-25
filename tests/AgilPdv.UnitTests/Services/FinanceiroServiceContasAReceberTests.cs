using AgilPdv.Application.Services;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;
using FluentAssertions;
using Moq;

namespace AgilPdv.UnitTests.Services;

public class FinanceiroServiceContasAReceberTests
{
    private readonly Mock<IFinanceiroRepository> _financeiroRepositoryMock = new();
    private readonly Mock<IFinanceiroDomainService> _financeiroDomainServiceMock = new();
    private readonly Mock<IClienteRepository> _clienteRepositoryMock = new();
    private readonly Mock<IFornecedorRepository> _fornecedorRepositoryMock = new();
    private readonly Mock<ICaixaRepository> _caixaRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly FinanceiroService _service;

    public FinanceiroServiceContasAReceberTests()
    {
        _service = new FinanceiroService(
            _financeiroRepositoryMock.Object,
            _financeiroDomainServiceMock.Object,
            _clienteRepositoryMock.Object,
            _fornecedorRepositoryMock.Object,
            _caixaRepositoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task ObterContasReceberAsync_DeveUsarClienteCarregadoNaConsultaPaginada()
    {
        var conta = new ContaReceber
        {
            Id = 1,
            ClienteId = 7,
            Cliente = new Cliente { Id = 7, Nome = "Cliente A" }
        };
        _financeiroRepositoryMock
            .Setup(repository => repository.ObterContasReceberPaginadasAsync(
                It.IsAny<FinanceiroQueryParams>()))
            .ReturnsAsync(new ListaPaginada<ContaReceber>([conta], 1, 1, 10));

        var resultado = await _service.ObterContasReceberAsync(
            new FinanceiroQueryParams { Pagina = 1, Limite = 10 });

        resultado.Itens.Should().ContainSingle()
            .Which.NomeCliente.Should().Be("Cliente A");
        _clienteRepositoryMock.Verify(
            repository => repository.ObterPorIdAsync(
                It.IsAny<long>(),
                It.IsAny<System.Data.IDbTransaction>()),
            Times.Never);
    }
}
