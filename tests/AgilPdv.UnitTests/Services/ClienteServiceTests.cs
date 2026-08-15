using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Clientes;
using AgilPdv.Application.Services;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;
using FluentAssertions;
using Moq;
using Xunit;

namespace AgilPdv.UnitTests.Services;

public class ClienteServiceTests
{
    private readonly Mock<IClienteRepository> _clienteRepositoryMock = new();
    private readonly Mock<IClienteDomainService> _clienteDomainServiceMock = new();
    private readonly Mock<IDbConnectionFactory> _connectionFactoryMock = new();
    private readonly Mock<IDbConnection> _dbConnectionMock = new();
    private readonly Mock<IDbTransaction> _dbTransactionMock = new();
    private readonly ClienteService _sut;

    public ClienteServiceTests()
    {
        _connectionFactoryMock.Setup(c => c.CreateConnection()).Returns(_dbConnectionMock.Object);
        _dbConnectionMock.Setup(c => c.BeginTransaction()).Returns(_dbTransactionMock.Object);

        _sut = new ClienteService(
            _clienteRepositoryMock.Object,
            _clienteDomainServiceMock.Object,
            _connectionFactoryMock.Object);
    }

    [Fact]
    public async Task ObterTodosAsync_QuandoExistemClientes_DeveRetornarListaPaginada()
    {
        var query = new ClienteQueryParams { Pagina = 2, Limite = 10, Nome = "jo" };
        var clientes = new[]
        {
            new Cliente { Id = 11, Nome = "Joao", LimiteCredito = 1000m, SaldoDevedor = 200m },
            new Cliente { Id = 12, Nome = "Joaquina", LimiteCredito = 1000m, SaldoDevedor = 150m }
        };

        _clienteRepositoryMock
            .Setup(r => r.ObterTodosAsync(query))
            .ReturnsAsync((clientes, 42));

        var resultado = await _sut.ObterTodosAsync(query);

        resultado.Should().BeOfType<ListaPaginada<ClienteResponseDto>>();
        resultado.PaginaAtual.Should().Be(2);
        resultado.TotalPaginas.Should().Be(5);
        resultado.TotalRegistros.Should().Be(42);
        resultado.Itens.Should().HaveCount(2);
    }

    [Fact]
    public async Task MovimentarSaldoDevedorAsync_QuandoDebitoValido_DeveRegistrarHistorico()
    {
        var cliente = new Cliente
        {
            Id = 7,
            Nome = "Cliente Teste",
            LimiteCredito = 500m,
            SaldoDevedor = 100m
        };

        var dto = new MovimentarSaldoClienteDto
        {
            Valor = 50m,
            Tipo = TipoMovimentacaoSaldo.Debito,
            Observacao = "Compra fiada"
        };

        _clienteRepositoryMock.Setup(r => r.ObterPorIdAsync(7, null)).ReturnsAsync(cliente);
        _clienteRepositoryMock.Setup(r => r.AdicionarSaldoDevedorAsync(7, 50m, _dbTransactionMock.Object)).ReturnsAsync(true);
        _clienteRepositoryMock
            .Setup(r => r.RegistrarMovimentacaoSaldoAsync(7, 42, 50m, TipoMovimentacaoSaldo.Debito, "Compra fiada", 100m, 150m, _dbTransactionMock.Object))
            .Returns(Task.CompletedTask);

        await _sut.MovimentarSaldoDevedorAsync(7, 42, dto);

        _clienteRepositoryMock.Verify(r => r.RegistrarMovimentacaoSaldoAsync(
            7,
            42,
            50m,
            TipoMovimentacaoSaldo.Debito,
            "Compra fiada",
            100m,
            150m,
            _dbTransactionMock.Object), Times.Once);
    }
}
