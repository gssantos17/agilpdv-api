using System;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Estoques;
using AgilPdv.Application.Interfaces;
using AgilPdv.Application.Services;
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
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ITransactionContext> _dbTransactionMock;

    private readonly ProdutoService _sut;

    public ProdutoServiceTests()
    {
        _produtoRepositoryMock = new Mock<IProdutoRepository>();
        _estoqueRepositoryMock = new Mock<IEstoqueRepository>();
        _produtoDomainServiceMock = new Mock<IProdutoDomainService>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _dbTransactionMock = new Mock<ITransactionContext>();

        _unitOfWorkMock
            .Setup(unitOfWork => unitOfWork.BeginTransaction())
            .Returns(_dbTransactionMock.Object);


        _sut = new ProdutoService(
            _produtoRepositoryMock.Object,
            _produtoDomainServiceMock.Object,
            _estoqueRepositoryMock.Object,
            _unitOfWorkMock.Object
        );
    }

    [Fact]
    public async Task RegistrarEntradaEstoqueAsync_QuandoProdutoNaoExiste_DeveLancarNaoEncontradoException()
    {

        long produtoIdInexistente = 999;
        long usuarioId = 1;
        var dto = CriarDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produtoIdInexistente))
            .ReturnsAsync((Produto?)null);


        Func<Task> act = async () => await _sut.RegistrarEntradaEstoqueAsync(produtoIdInexistente, usuarioId, dto);


        await act.Should()
            .ThrowAsync<NaoEncontradoException>()
            .WithMessage($"Produto com ID '{produtoIdInexistente}' não foi encontrado.");

        _produtoDomainServiceMock.Verify(d => d.ValidarEntradaEstoque(
            It.IsAny<Produto>(), It.IsAny<decimal>(), It.IsAny<TipoMovimentacaoEstoque>(), It.IsAny<decimal?>(), It.IsAny<decimal?>()), Times.Never);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.BeginTransaction(), Times.Never);
    }

    [Fact]
    public async Task RegistrarEntradaEstoqueAsync_QuandoValidaDominioFalha_DeveLancarExcecaoEEvitarAberturaDeConexao()
    {

        var produtoInativo = CriarProdutoValido();
        produtoInativo.Ativo = false;
        var dto = CriarDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produtoInativo.Id))
            .ReturnsAsync(produtoInativo);

        _produtoDomainServiceMock
            .Setup(d => d.ValidarEntradaEstoque(produtoInativo, dto.Quantidade, dto.Tipo, dto.NovoPrecoCusto, dto.NovoPrecoVenda))
            .Throws(new RegraDeNegocioException("Produto está inativo."));


        Func<Task> act = async () => await _sut.RegistrarEntradaEstoqueAsync(produtoInativo.Id, 1, dto);


        await act.Should()
            .ThrowAsync<RegraDeNegocioException>()
            .WithMessage("Produto está inativo.");

        _produtoRepositoryMock.Verify(r => r.AdicionarEstoqueAsync(
            It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<decimal?>(), It.IsAny<decimal?>(), It.IsAny<ITransactionContext>()), Times.Never);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.BeginTransaction(), Times.Never);
    }

    [Fact]
    public async Task RegistrarEntradaEstoqueAsync_QuandoDadosValidos_DeveRegistrarComSucessoECommitarTransacao()
    {

        var produto = CriarProdutoValido();
        var dto = CriarDtoValido();
        long usuarioId = 10;

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produto.Id))
            .ReturnsAsync(produto);

        _produtoRepositoryMock
            .Setup(r => r.AdicionarEstoqueAsync(produto.Id, dto.Quantidade, dto.NovoPrecoCusto, dto.NovoPrecoVenda, _dbTransactionMock.Object))
            .ReturnsAsync(true);


        await _sut.RegistrarEntradaEstoqueAsync(produto.Id, usuarioId, dto);



        _produtoDomainServiceMock.Verify(d => d.ValidarEntradaEstoque(
            produto, dto.Quantidade, dto.Tipo, dto.NovoPrecoCusto, dto.NovoPrecoVenda), Times.Once);


        _produtoRepositoryMock.Verify(r => r.AdicionarEstoqueAsync(
            produto.Id, dto.Quantidade, dto.NovoPrecoCusto, dto.NovoPrecoVenda, _dbTransactionMock.Object), Times.Once);


        _estoqueRepositoryMock.Verify(e => e.RegistrarMovimentacaoAsync(
            It.Is<MovimentacaoEstoque>(m =>
                m.ProdutoId == produto.Id &&
                m.UsuarioId == usuarioId &&
                m.Tipo == dto.Tipo &&
                m.Quantidade == dto.Quantidade &&
                m.Observacao == dto.Observacao
            ), _dbTransactionMock.Object), Times.Once);


        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Commit(), Times.Once);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Rollback(), Times.Never);
    }

    [Fact]
    public async Task RegistrarEntradaEstoqueAsync_QuandoOcorrerErroNaPersistencia_DeveRealizarRollback()
    {

        var produto = CriarProdutoValido();
        var dto = CriarDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produto.Id))
            .ReturnsAsync(produto);

        _produtoRepositoryMock
            .Setup(r => r.AdicionarEstoqueAsync(It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<decimal?>(), It.IsAny<decimal?>(), It.IsAny<ITransactionContext>()))
            .ThrowsAsync(new Exception("Erro inesperado no banco de dados."));


        Func<Task> act = async () => await _sut.RegistrarEntradaEstoqueAsync(produto.Id, 1, dto);


        await act.Should().ThrowAsync<Exception>();


        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Rollback(), Times.Once);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Commit(), Times.Never);
    }

    [Fact]
    public async Task RegistrarSaidaEstoqueAsync_QuandoProdutoNaoExiste_DeveLancarNaoEncontradoException()
    {

        long produtoIdInexistente = 999;
        long usuarioId = 1;
        var dto = CriarSaidaDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produtoIdInexistente))
            .ReturnsAsync((Produto?)null);


        Func<Task> act = async () => await _sut.RegistrarSaidaEstoqueAsync(produtoIdInexistente, usuarioId, dto);


        await act.Should()
            .ThrowAsync<NaoEncontradoException>()
            .WithMessage($"Produto com ID '{produtoIdInexistente}' não foi encontrado.");

        _produtoDomainServiceMock.Verify(d => d.ValidarSaidaEstoque(
            It.IsAny<Produto>(), It.IsAny<decimal>(), It.IsAny<TipoMovimentacaoEstoque>()), Times.Never);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.BeginTransaction(), Times.Never);
    }

    [Fact]
    public async Task RegistrarSaidaEstoqueAsync_QuandoValidacaoDominioFalha_DeveLancarExcecaoEEvitarAberturaDeConexao()
    {

        var produto = CriarProdutoValido();
        var dto = CriarSaidaDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produto.Id))
            .ReturnsAsync(produto);

        _produtoDomainServiceMock
            .Setup(d => d.ValidarSaidaEstoque(produto, dto.Quantidade, dto.Tipo))
            .Throws(new RegraDeNegocioException("Saldo insuficiente em estoque."));


        Func<Task> act = async () => await _sut.RegistrarSaidaEstoqueAsync(produto.Id, 1, dto);


        await act.Should()
            .ThrowAsync<RegraDeNegocioException>()
            .WithMessage("Saldo insuficiente em estoque.");

        _produtoRepositoryMock.Verify(r => r.SubtrairEstoqueAsync(
            It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<ITransactionContext>()), Times.Never);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.BeginTransaction(), Times.Never);
    }

    [Fact]
    public async Task RegistrarSaidaEstoqueAsync_QuandoSubtrairEstoqueRetornaFalso_DeveLancarRegraDeNegocioExceptionERealizarRollback()
    {

        var produto = CriarProdutoValido();
        var dto = CriarSaidaDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produto.Id))
            .ReturnsAsync(produto);

        _produtoRepositoryMock
            .Setup(r => r.SubtrairEstoqueAsync(produto.Id, dto.Quantidade, _dbTransactionMock.Object))
            .ReturnsAsync(false);


        Func<Task> act = async () => await _sut.RegistrarSaidaEstoqueAsync(produto.Id, 1, dto);


        await act.Should()
            .ThrowAsync<RegraDeNegocioException>()
            .WithMessage($"Não foi possível registrar a saída. Saldo insuficiente ou produto com ID '{produto.Id}' não encontrado.");

        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Rollback(), Times.Once);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Commit(), Times.Never);
    }

    [Fact]
    public async Task RegistrarSaidaEstoqueAsync_QuandoDadosValidos_DeveRegistrarComSucessoECommitarTransacao()
    {

        var produto = CriarProdutoValido();
        var dto = CriarSaidaDtoValido();
        long usuarioId = 10;

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produto.Id))
            .ReturnsAsync(produto);

        _produtoRepositoryMock
            .Setup(r => r.SubtrairEstoqueAsync(produto.Id, dto.Quantidade, _dbTransactionMock.Object))
            .ReturnsAsync(true);


        await _sut.RegistrarSaidaEstoqueAsync(produto.Id, usuarioId, dto);



        _produtoDomainServiceMock.Verify(d => d.ValidarSaidaEstoque(produto, dto.Quantidade, dto.Tipo), Times.Once);


        _produtoRepositoryMock.Verify(r => r.SubtrairEstoqueAsync(produto.Id, dto.Quantidade, _dbTransactionMock.Object), Times.Once);


        _estoqueRepositoryMock.Verify(e => e.RegistrarMovimentacaoAsync(
            It.Is<MovimentacaoEstoque>(m =>
                m.ProdutoId == produto.Id &&
                m.UsuarioId == usuarioId &&
                m.Tipo == dto.Tipo &&
                m.Quantidade == dto.Quantidade &&
                m.Observacao == dto.Observacao &&
                m.NovoPrecoCusto == null &&
                m.NovoPrecoVenda == null
            ), _dbTransactionMock.Object), Times.Once);


        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Commit(), Times.Once);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Rollback(), Times.Never);
    }

    [Fact]
    public async Task RegistrarSaidaEstoqueAsync_QuandoOcorrerErroNaPersistencia_DeveRealizarRollback()
    {

        var produto = CriarProdutoValido();
        var dto = CriarSaidaDtoValido();

        _produtoRepositoryMock
            .Setup(r => r.ObterPorIdAsync(produto.Id))
            .ReturnsAsync(produto);

        _produtoRepositoryMock
            .Setup(r => r.SubtrairEstoqueAsync(It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<ITransactionContext>()))
            .ThrowsAsync(new Exception("Erro inesperado de banco de dados."));


        Func<Task> act = async () => await _sut.RegistrarSaidaEstoqueAsync(produto.Id, 1, dto);


        await act.Should().ThrowAsync<Exception>();

        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Rollback(), Times.Once);
        _unitOfWorkMock.Verify(unitOfWork => unitOfWork.Commit(), Times.Never);
    }

    #region Helpers

    private static SaidaEstoqueDto CriarSaidaDtoValido() => new()
    {
        Quantidade = 10,
        Tipo = TipoMovimentacaoEstoque.SaidaPorVenda,
        Observacao = "Saída para teste unitário"
    };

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
