using System;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Estoques;
using AgilPdv.Application.Services; // Ajuste conforme o namespace do seu ProdutoService
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace AgilPdv.UnitTests.Services;

public class ProdutoServiceTests
{
    private readonly Mock<IProdutoRepository> _produtoRepositoryMock;
    private readonly Mock<IEstoqueRepository> _estoqueRepositoryMock;
    private readonly Mock<IProdutoDomainService> _produtoDomainServiceMock;
    private readonly Mock<IDbConnectionFactory> _connectionFactoryMock;
    private readonly Mock<IDbConnection> _dbConnectionMock;
    private readonly Mock<IDbTransaction> _dbTransactionMock;

    private readonly ProdutoService _sut; // SUT = System Under Test

    public ProdutoServiceTests()
    {
        _produtoRepositoryMock = new Mock<IProdutoRepository>();
        _estoqueRepositoryMock = new Mock<IEstoqueRepository>();
        _produtoDomainServiceMock = new Mock<IProdutoDomainService>();
        _connectionFactoryMock = new Mock<IDbConnectionFactory>();
        _dbConnectionMock = new Mock<IDbConnection>();
        _dbTransactionMock = new Mock<IDbTransaction>();

        // Configuração base de conexão e transação mockadas
        _connectionFactoryMock
            .Setup(c => c.CreateConnection())
            .Returns(_dbConnectionMock.Object);

        _dbConnectionMock
            .Setup(c => c.BeginTransaction())
            .Returns(_dbTransactionMock.Object);

        // Instância do serviço testado - Ordem corrigida dos parâmetros:
        _sut = new ProdutoService(
            _produtoRepositoryMock.Object,
            _produtoDomainServiceMock.Object, // <-- DomainService vem aqui
            _estoqueRepositoryMock.Object,       // <-- EstoqueRepository vem aqui
            _connectionFactoryMock.Object
        );
    }

    [Fact]
    public async Task RegistrarEntradaEstoqueAsync_QuandoProdutoNaoExiste_DeveLancarNaoEncontradoException()
    {
        // Arrange
        long produtoIdInexistente = 999;
        long usuarioId = 1;
        var dto = CriarDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produtoIdInexistente))
            .ReturnsAsync((Produto?)null);

        // Act
        Func<Task> act = async () => await _sut.RegistrarEntradaEstoqueAsync(produtoIdInexistente, usuarioId, dto);

        // Assert
        await act.Should()
            .ThrowAsync<NaoEncontradoException>()
            .WithMessage($"Produto com ID '{produtoIdInexistente}' não foi encontrado.");

        _produtoDomainServiceMock.Verify(d => d.ValidarEntradaEstoque(
            It.IsAny<Produto>(), It.IsAny<decimal>(), It.IsAny<TipoMovimentacaoEstoque>(), It.IsAny<decimal?>(), It.IsAny<decimal?>()), Times.Never);
        _dbConnectionMock.Verify(c => c.Open(), Times.Never);
    }

    [Fact]
    public async Task RegistrarEntradaEstoqueAsync_QuandoValidaDominioFalha_DeveLancarExcecaoEEvitarAberturaDeConexao()
    {
        // Arrange
        var produtoInativo = CriarProdutoValido();
        produtoInativo.Ativo = false;
        var dto = CriarDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produtoInativo.Id))
            .ReturnsAsync(produtoInativo);

        _produtoDomainServiceMock
            .Setup(d => d.ValidarEntradaEstoque(produtoInativo, dto.Quantidade, dto.Tipo, dto.NovoPrecoCusto, dto.NovoPrecoVenda))
            .Throws(new RegraDeNegocioException("Produto está inativo."));

        // Act
        Func<Task> act = async () => await _sut.RegistrarEntradaEstoqueAsync(produtoInativo.Id, 1, dto);

        // Assert
        await act.Should()
            .ThrowAsync<RegraDeNegocioException>()
            .WithMessage("Produto está inativo.");

        _produtoRepositoryMock.Verify(r => r.AdicionarEstoqueAsync(
            It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<decimal?>(), It.IsAny<decimal?>(), It.IsAny<IDbTransaction>()), Times.Never);
        _dbConnectionMock.Verify(c => c.Open(), Times.Never);
    }

    [Fact]
    public async Task RegistrarEntradaEstoqueAsync_QuandoDadosValidos_DeveRegistrarComSucessoECommitarTransacao()
    {
        // Arrange
        var produto = CriarProdutoValido();
        var dto = CriarDtoValido();
        long usuarioId = 10;

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produto.Id))
            .ReturnsAsync(produto);

        _produtoRepositoryMock
            .Setup(r => r.AdicionarEstoqueAsync(produto.Id, dto.Quantidade, dto.NovoPrecoCusto, dto.NovoPrecoVenda, _dbTransactionMock.Object))
            .ReturnsAsync(true);

        // Act
        await _sut.RegistrarEntradaEstoqueAsync(produto.Id, usuarioId, dto);

        // Assert
        // 1. Valida se o Domain Service foi chamado
        _produtoDomainServiceMock.Verify(d => d.ValidarEntradaEstoque(
            produto, dto.Quantidade, dto.Tipo, dto.NovoPrecoCusto, dto.NovoPrecoVenda), Times.Once);

        // 2. Valida atualização no repositório de produto dentro da transação
        _produtoRepositoryMock.Verify(r => r.AdicionarEstoqueAsync(
            produto.Id, dto.Quantidade, dto.NovoPrecoCusto, dto.NovoPrecoVenda, _dbTransactionMock.Object), Times.Once);

        // 3. Valida gravação no repositório de histórico/estoque
        _estoqueRepositoryMock.Verify(e => e.RegistrarMovimentacaoAsync(
            It.Is<MovimentacaoEstoque>(m =>
                m.ProdutoId == produto.Id &&
                m.UsuarioId == usuarioId &&
                m.Tipo == dto.Tipo &&
                m.Quantidade == dto.Quantidade &&
                m.Observacao == dto.Observacao
            ), _dbTransactionMock.Object), Times.Once);

        // 4. Valida commit da transação
        _dbTransactionMock.Verify(t => t.Commit(), Times.Once);
        _dbTransactionMock.Verify(t => t.Rollback(), Times.Never);
    }

    [Fact]
    public async Task RegistrarEntradaEstoqueAsync_QuandoOcorrerErroNaPersistencia_DeveRealizarRollback()
    {
        // Arrange
        var produto = CriarProdutoValido();
        var dto = CriarDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produto.Id))
            .ReturnsAsync(produto);

        _produtoRepositoryMock
            .Setup(r => r.AdicionarEstoqueAsync(It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<decimal?>(), It.IsAny<decimal?>(), It.IsAny<IDbTransaction>()))
            .ThrowsAsync(new Exception("Erro inesperado no banco de dados."));

        // Act
        Func<Task> act = async () => await _sut.RegistrarEntradaEstoqueAsync(produto.Id, 1, dto);

        // Assert
        await act.Should().ThrowAsync<Exception>();

        // Valida que o rollback foi disparado
        _dbTransactionMock.Verify(t => t.Rollback(), Times.Once);
        _dbTransactionMock.Verify(t => t.Commit(), Times.Never);
    }

    #region Helpers
    private static Produto CriarProdutoValido() => new()
    {
        Id = 1,
        Nome = "Refrigerante Coca-Cola 2L",
        Ativo = true,
        PrecoCusto = 10.0m,
        PrecoVenda = 15.0m,
        EstoqueAtual = 100
    };

    private static EntradaEstoqueDto CriarDtoValido() => new()
    {
        Quantidade = 50,
        Tipo = TipoMovimentacaoEstoque.EntradaPorCompra,
        NovoPrecoCusto = 12.0m,
        NovoPrecoVenda = 18.0m,
        Observacao = "Entrada de lote novo"
    };
    #endregion
}