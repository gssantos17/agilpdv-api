using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Application.Services;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;
using FluentAssertions;
using Moq;
using Xunit;

namespace AgilPdv.UnitTests.Services;

public class FinanceiroServiceContasAPagarTests
{
    private readonly Mock<IFinanceiroRepository> _financeiroRepositoryMock = new();
    private readonly Mock<IFinanceiroDomainService> _financeiroDomainServiceMock = new();
    private readonly Mock<IClienteRepository> _clienteRepositoryMock = new();
    private readonly Mock<IFornecedorRepository> _fornecedorRepositoryMock = new();
    private readonly Mock<ICaixaRepository> _caixaRepositoryMock = new();
    private readonly Mock<IDbConnectionFactory> _connectionFactoryMock = new();
    private readonly Mock<IDbConnection> _dbConnectionMock = new();
    private readonly Mock<IDbTransaction> _dbTransactionMock = new();

    private readonly FinanceiroService _service;

    public FinanceiroServiceContasAPagarTests()
    {
        _connectionFactoryMock
            .Setup(f => f.CriarConexao())
            .Returns(_dbConnectionMock.Object);

        _dbConnectionMock
            .Setup(c => c.BeginTransaction())
            .Returns(_dbTransactionMock.Object);

        _service = new FinanceiroService(
            _financeiroRepositoryMock.Object,
            _financeiroDomainServiceMock.Object,
            _clienteRepositoryMock.Object,
            _fornecedorRepositoryMock.Object,
            _caixaRepositoryMock.Object,
            _connectionFactoryMock.Object
        );
    }

    [Fact]
    public async Task CriarContaPagarAsync_DeveCriarECommitarTransacao_QuandoDadosForemValidos()
    {

        var dto = new CriarContaPagarDto
        {
            FornecedorId = 1,
            Descricao = "Energia Elétrica",
            Valor = 150.00m,
            DataVencimento = DateTime.UtcNow.AddDays(5)
        };

        var contaGeradaId = 10L;

        _financeiroRepositoryMock
            .Setup(r => r.CriarContaPagarAsync(It.IsAny<ContaPagar>(), It.IsAny<IDbTransaction>()))
            .ReturnsAsync(contaGeradaId);

        _financeiroRepositoryMock
            .Setup(r => r.ObterContaPagarPorIdAsync(contaGeradaId, It.IsAny<IDbTransaction>()))
            .ReturnsAsync(new ContaPagar { Id = contaGeradaId, Valor = dto.Valor, Descricao = dto.Descricao });


        var resultado = await _service.CriarContaPagarAsync(dto);


        resultado.Should().NotBeNull();
        resultado.Id.Should().Be(contaGeradaId);

        _financeiroDomainServiceMock.Verify(d => d.ValidarCriacaoContaPagarAsync(It.IsAny<ContaPagar>()), Times.Once);
        _financeiroRepositoryMock.Verify(r => r.CriarContaPagarAsync(It.IsAny<ContaPagar>(), _dbTransactionMock.Object), Times.Once);
        _dbTransactionMock.Verify(t => t.Commit(), Times.Once);
    }

    [Fact]
    public async Task ObterContaPagarPorIdAsync_DeveLancarNaoEncontradoException_QuandoIdNaoExistir()
    {

        var idInexistente = 99L;

        _financeiroRepositoryMock
            .Setup(r => r.ObterContaPagarPorIdAsync(idInexistente, It.IsAny<IDbTransaction>()))
            .ReturnsAsync((ContaPagar?)null);


        Func<Task> acao = async () => await _service.ObterContaPagarPorIdAsync(idInexistente);


        await acao.Should().ThrowAsync<NaoEncontradoException>()
            .WithMessage("*Conta a pagar com ID '99'*");
    }

    [Fact]
    public async Task ObterContasPagarPendentesAsync_DeveRetornarListaDeContas_ComNomeDoFornecedor()
    {

        var contasMock = new List<ContaPagar>
        {
            new() { Id = 1, FornecedorId = 5, Valor = 100m, Status = StatusContaPagar.Pendente },
            new() { Id = 2, FornecedorId = null, Valor = 50m, Status = StatusContaPagar.Pendente }
        };

        var fornecedorMock = new Fornecedor { Id = 5, NomeFantasia = "Distribuidora ABC" };

        _financeiroRepositoryMock
            .Setup(r => r.ObterContasPagarPendentesAsync())
            .ReturnsAsync(contasMock);

        _fornecedorRepositoryMock
            .Setup(f => f.ObterPorIdAsync(5, It.IsAny<IDbTransaction>()))
            .ReturnsAsync(fornecedorMock);


        var resultado = await _service.ObterContasPagarPendentesAsync();


        resultado.Should().NotBeNull();
        resultado.Should().HaveCount(2);
    }

    [Fact]
    public async Task ObterContasPagarAsync_DeveUsarFornecedorCarregadoNaConsultaPaginada()
    {
        var conta = new ContaPagar
        {
            Id = 1,
            FornecedorId = 5,
            Fornecedor = new Fornecedor { Id = 5, NomeFantasia = "Distribuidora ABC" }
        };
        _financeiroRepositoryMock
            .Setup(repository => repository.ObterContasPagarPaginadasAsync(
                It.IsAny<FinanceiroQueryParams>()))
            .ReturnsAsync(new ListaPaginada<ContaPagar>([conta], 1, 1, 10));

        var resultado = await _service.ObterContasPagarAsync(
            new FinanceiroQueryParams { Pagina = 1, Limite = 10 });

        resultado.Itens.Should().ContainSingle()
            .Which.NomeFornecedor.Should().Be("Distribuidora ABC");
        _fornecedorRepositoryMock.Verify(
            repository => repository.ObterPorIdAsync(
                It.IsAny<long>(),
                It.IsAny<IDbTransaction>()),
            Times.Never);
    }

    [Fact]
    public async Task BaixarContaPagarAsync_DeveLancarRegraDeNegocioException_QuandoOrigemForCaixaECaixaIdForNulo()
    {

        var contaId = 1L;
        var conta = new ContaPagar
        {
            Id = contaId,
            Valor = 200m,
            OrigemPagamento = OrigemPagamento.Caixa
        };

        var dtoInvalido = new BaixarContaPagarDto { CaixaId = null };

        _financeiroRepositoryMock
            .Setup(r => r.ObterContaPagarPorIdAsync(contaId, It.IsAny<IDbTransaction>()))
            .ReturnsAsync(conta);


        Func<Task> acao = async () => await _service.BaixarContaPagarAsync(contaId, dtoInvalido);


        await acao.Should().ThrowAsync<RegraDeNegocioException>()
            .WithMessage("O ID do Caixa deve ser informado para pagamentos originados do caixa.");
    }

    [Fact]
    public async Task BaixarContaPagarAsync_DeveExecutarComSucesso_QuandoDadosForemValidos()
    {

        var contaId = 1L;
        var conta = new ContaPagar
        {
            Id = contaId,
            Valor = 200m,
            Status = StatusContaPagar.Pendente
        };

        var dto = new BaixarContaPagarDto();

        _financeiroRepositoryMock
            .Setup(r => r.ObterContaPagarPorIdAsync(contaId, It.IsAny<IDbTransaction>()))
            .ReturnsAsync(conta);

        _financeiroRepositoryMock
            .Setup(r => r.BaixarContaPagarAsync(contaId, StatusContaPagar.Quitado, It.IsAny<DateTime>(), It.IsAny<IDbTransaction>()))
            .ReturnsAsync(true);


        var resultado = await _service.BaixarContaPagarAsync(contaId, dto);


        resultado.Should().NotBeNull();
        _financeiroDomainServiceMock.Verify(d => d.ValidarBaixaContaPagar(It.IsAny<ContaPagar>(), It.IsAny<Caixa>()), Times.Once);
        _dbTransactionMock.Verify(t => t.Commit(), Times.Once);
    }
}
