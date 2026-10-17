using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Estoques;
using AgilPdv.Application.DTOs.Produtos;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions;
using AgilPdv.Platform.Abstractions.Paginacao;
using Mapster;

namespace AgilPdv.Application.Services;

public class ProdutoService : IProdutoService
{
    private readonly IProdutoRepository _produtoRepository;
    private readonly IProdutoDomainService _produtoDomainService;
    private readonly IEstoqueRepository _estoqueRepository;
    private readonly IDbConnectionFactory _connectionFactory;

    public ProdutoService(
        IProdutoRepository produtoRepository,
        IProdutoDomainService produtoDomainService,
        IEstoqueRepository estoqueRepository,
        IDbConnectionFactory connectionFactory)
    {
        _produtoRepository = produtoRepository;
        _produtoDomainService = produtoDomainService;
        _estoqueRepository = estoqueRepository;
        _connectionFactory = connectionFactory;
    }

    public async Task<ProdutoResponseDto> ObterPorIdAsync(long id)
    {
        var produto = await _produtoRepository.ObterPorIdAsync(id);
        if (produto == null)
            throw new NaoEncontradoException($"Produto com ID '{id}' não foi encontrado.");
        return produto.Adapt<ProdutoResponseDto>();
    }

    public async Task<ProdutoResponseDto> ObterPorCodigoBarrasAsync(string codigoBarras)
    {
        var produto = await _produtoRepository.ObterPorCodigoBarrasAsync(codigoBarras);

        if (produto == null)
            throw new NaoEncontradoException($"Produto com código de barras '{codigoBarras}' não foi encontrado.");

        return produto.Adapt<ProdutoResponseDto>();
    }

    public async Task<ProdutoListaResponseDto> ObterTodosAsync(
        ProdutoQueryParams queryParams)
    {
        var resultado =
            await _produtoRepository.ObterTodosAsync(queryParams);

        var dtos =
            resultado.Itens.Adapt<IEnumerable<ProdutoResponseDto>>();

        var listaPaginada = new ListaPaginada<ProdutoResponseDto>(
            dtos,
            resultado.TotalRegistros,
            queryParams.Pagina,
            queryParams.Limite
        );

        return new ProdutoListaResponseDto
        {
            Paginacao = listaPaginada,
            Resumo = resultado.Resumo.Adapt<ProdutoResumoResponseDto>()
        };
    }

    public async Task<IEnumerable<ProdutoResponseDto>> BuscarPorNomeAsync(string termo)
    {
        var produtos = await _produtoRepository.BuscarPorNomeAsync(termo);
        return produtos.Adapt<IEnumerable<ProdutoResponseDto>>();
    }

    public async Task<IEnumerable<ProdutoPdvDto>> BuscarParaPdvAsync(string termo)
    {
        var produtos = await _produtoRepository.BuscarParaPdvAsync(termo);
        return produtos.Adapt<IEnumerable<ProdutoPdvDto>>();
    }

    public async Task<ProdutoResponseDto> CriarAsync(CriarProdutoDto dto)
    {
        var produto = dto.Adapt<Produto>();

        await _produtoDomainService.ValidarCriacaoAsync(produto);

        var id = await _produtoRepository.CriarAsync(produto);

        var produtoCriado = await _produtoRepository.ObterPorIdAsync(id);

        return produtoCriado!.Adapt<ProdutoResponseDto>();
    }

    public async Task AtualizarAsync(long id, AtualizarProdutoDto dto)
    {
        var produtoExistente = await _produtoRepository.ObterPorIdAsync(id);
        if (produtoExistente is null)
        {
            throw new NaoEncontradoException($"Produto com ID {id} não foi encontrado.");
        }

        dto.Adapt(produtoExistente);

        await _produtoDomainService.ValidarAtualizacaoAsync(produtoExistente);

        await _produtoRepository.AtualizarAsync(produtoExistente);
    }

    public async Task AlterarStatusAsync(long id, AlterarStatusProdutoDto dto)
    {
        var alterado = await _produtoRepository.AlterarStatusAsync(id, dto.Ativo);

        if (!alterado)
            throw new NaoEncontradoException($"Produto com ID '{id}' não foi encontrado.");
    }

    public async Task<ProdutoResponseDto> RegistrarEntradaEstoqueAsync(long produtoId, long usuarioId, EntradaEstoqueDto dto)
    {
        var produto = await _produtoRepository.ObterPorIdAsync(produtoId)
            ?? throw new NaoEncontradoException($"Produto com ID '{produtoId}' não foi encontrado.");

        _produtoDomainService.ValidarEntradaEstoque(
            produto, dto.Quantidade, dto.Tipo, dto.NovoPrecoCusto, dto.NovoPrecoVenda);

        using var connection = _connectionFactory.CriarConexao();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var produtoAtualizado = await _produtoRepository.AdicionarEstoqueAsync(
                produtoId, dto.Quantidade, dto.NovoPrecoCusto, dto.NovoPrecoVenda, transaction);

            if (!produtoAtualizado)
                throw new NaoEncontradoException($"Produto com ID '{produtoId}' não foi encontrado ao atualizar o estoque.");

            var movimentacao = new MovimentacaoEstoque
            {
                ProdutoId = produtoId,
                UsuarioId = usuarioId,
                Tipo = dto.Tipo,
                Quantidade = dto.Quantidade,
                NovoPrecoCusto = dto.NovoPrecoCusto,
                NovoPrecoVenda = dto.NovoPrecoVenda,
                Observacao = dto.Observacao,
                DataHora = DateTime.UtcNow
            };

            await _estoqueRepository.RegistrarMovimentacaoAsync(movimentacao, transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterPorIdAsync(produtoId);
    }

    public async Task<ProdutoResponseDto> RegistrarSaidaEstoqueAsync(long produtoId, long usuarioId, SaidaEstoqueDto dto)
    {
        var produto = await _produtoRepository.ObterPorIdAsync(produtoId)
            ?? throw new NaoEncontradoException($"Produto com ID '{produtoId}' não foi encontrado.");

        _produtoDomainService.ValidarSaidaEstoque(produto, dto.Quantidade, dto.Tipo);

        using var connection = _connectionFactory.CriarConexao();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var produtoAtualizado = await _produtoRepository.SubtrairEstoqueAsync(produtoId, dto.Quantidade, transaction);

            if (!produtoAtualizado)
                throw new RegraDeNegocioException($"Não foi possível registrar a saída. Saldo insuficiente ou produto com ID '{produtoId}' não encontrado.");

            var movimentacao = new MovimentacaoEstoque
            {
                ProdutoId = produtoId,
                UsuarioId = usuarioId,
                Tipo = dto.Tipo,
                Quantidade = dto.Quantidade,
                Observacao = dto.Observacao,
                DataHora = DateTime.UtcNow
            };

            await _estoqueRepository.RegistrarMovimentacaoAsync(movimentacao, transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterPorIdAsync(produtoId);
    }
}
