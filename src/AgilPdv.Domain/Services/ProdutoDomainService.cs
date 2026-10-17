using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public class ProdutoDomainService : IProdutoDomainService
{
    private readonly IProdutoRepository _produtoRepository;
    private readonly ICategoriaRepository _categoriaRepository;

    public ProdutoDomainService(
        IProdutoRepository produtoRepository,
        ICategoriaRepository categoriaRepository)
    {
        _produtoRepository = produtoRepository;
        _categoriaRepository = categoriaRepository;
    }

    public async Task ValidarCriacaoAsync(Produto produto)
    {
        await ValidarDadosBasicosAsync(produto, null);
    }

    public async Task ValidarAtualizacaoAsync(Produto produto)
    {
        await ValidarDadosBasicosAsync(produto, produto.Id);
    }

    private async Task ValidarDadosBasicosAsync(Produto produto, long? produtoIdIgnorado)
    {
        if (string.IsNullOrWhiteSpace(produto.Nome))
        {
            throw new RegraDeNegocioException(
                "O nome do produto não pode ser vazio.");
        }

        if (!string.IsNullOrWhiteSpace(produto.CodigoBarras))
        {
            var produtoExistente =
                await _produtoRepository.ObterPorCodigoBarrasAsync(
                    produto.CodigoBarras);

            if (produtoExistente is not null && produtoExistente.Id != produtoIdIgnorado)
            {
                throw new RegraDeNegocioException(
                    $"Já existe um produto cadastrado com o código de barras '{produto.CodigoBarras}'.");
            }
        }

        if (produto.PrecoVenda < produto.PrecoCusto)
        {
            throw new RegraDeNegocioException(
                "O preço de venda não pode ser menor do que o preço de custo.");
        }

        if (produto.CategoriaId <= 0 || !await _categoriaRepository.ExisteAsync(produto.CategoriaId))
        {
            throw new RegraDeNegocioException("A categoria informada para o produto não é válida.");
        }
    }

    public void ValidarEntradaEstoque(
        Produto produto,
        decimal quantidade,
        TipoMovimentacaoEstoque tipo,
        decimal? novoPrecoCusto,
        decimal? novoPrecoVenda)
    {
        if (!produto.Ativo)
        {
            throw new RegraDeNegocioException(
                $"Não é possível registrar entrada de estoque para o produto '{produto.Nome}', pois ele está inativo.");
        }

        if (quantidade <= 0)
        {
            throw new RegraDeNegocioException(
                "A quantidade de entrada deve ser maior que zero.");
        }

        if (tipo != TipoMovimentacaoEstoque.EntradaPorCompra)
        {
            throw new RegraDeNegocioException(
                "Tipo de movimentação inválido para entrada de estoque.");
        }

        if (novoPrecoCusto.HasValue && novoPrecoCusto < 0)
        {
            throw new RegraDeNegocioException(
                "O preço de custo não pode ser negativo.");
        }

        if (novoPrecoVenda.HasValue && novoPrecoVenda < 0)
        {
            throw new RegraDeNegocioException(
                "O preço de venda não pode ser negativo.");
        }

        var precoCustoFinal =
            novoPrecoCusto ?? produto.PrecoCusto;

        var precoVendaFinal =
            novoPrecoVenda ?? produto.PrecoVenda;

        if (precoVendaFinal < precoCustoFinal)
        {
            throw new RegraDeNegocioException(
                "O preço de venda não pode ser menor do que o preço de custo.");
        }
    }

    public void ValidarSaidaEstoque(
        Produto produto,
        decimal quantidade,
        TipoMovimentacaoEstoque tipo)
    {
        if (!produto.Ativo)
        {
            throw new RegraDeNegocioException(
                $"Não é possível registrar saída de estoque para o produto '{produto.Nome}', pois ele está inativo.");
        }

        if (quantidade <= 0)
        {
            throw new RegraDeNegocioException(
                "A quantidade de saída deve ser maior que zero.");
        }

        if (tipo != TipoMovimentacaoEstoque.SaidaPorVenda &&
            tipo != TipoMovimentacaoEstoque.AjustePorPerdaAvaria)
        {
            throw new RegraDeNegocioException(
                "Tipo de movimentação inválido para saída de estoque.");
        }

        if (produto.EstoqueAtual < quantidade)
        {
            throw new RegraDeNegocioException(
                $"Saldo insuficiente em estoque para o produto '{produto.Nome}'. " +
                $"Saldo atual: {produto.EstoqueAtual}, quantidade solicitada: {quantidade}.");
        }
    }
}
