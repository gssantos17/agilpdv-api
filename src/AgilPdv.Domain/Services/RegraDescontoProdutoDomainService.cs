using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public sealed class RegraDescontoProdutoDomainService : IRegraDescontoProdutoDomainService
{
    private readonly IProdutoRepository _produtoRepository;
    private readonly IRegraDescontoProdutoRepository _regraRepository;

    public RegraDescontoProdutoDomainService(IProdutoRepository produtoRepository, IRegraDescontoProdutoRepository regraRepository)
    {
        _produtoRepository = produtoRepository;
        _regraRepository = regraRepository;
    }

    public async Task ValidarAsync(RegraDescontoProduto regra, long? idIgnorado = null)
    {
        regra.Nome = regra.Nome.Trim();
        regra.ProdutoIds = regra.ProdutoIds.Where(id => id > 0).Distinct().ToArray();
        if (regra.Nome.Length is < 3 or > 100)
            throw new RegraDeNegocioException("Informe um nome de 3 a 100 caracteres para a promoção.");
        if (regra.PercentualDesconto <= 0 || regra.PercentualDesconto >= 100)
            throw new RegraDeNegocioException("O desconto por produto deve ser maior que 0% e menor que 100%.");
        if (regra.ProdutoIds.Count == 0)
            throw new RegraDeNegocioException("Selecione ao menos um produto para a promoção.");

        var produtos = await _produtoRepository.ObterPorIdsAsync(regra.ProdutoIds);
        if (produtos.Count() != regra.ProdutoIds.Count || produtos.Any(p => !p.Ativo))
            throw new RegraDeNegocioException("A promoção só pode incluir produtos existentes e ativos.");

        if (regra.Ativo)
        {
            var conflitos = await _regraRepository.ObterProdutosEmOutrasRegrasAtivasAsync(regra.ProdutoIds, idIgnorado);
            if (conflitos.Count > 0)
                throw new RegraDeNegocioException("Um ou mais produtos já pertencem a outra promoção ativa. Desative ou edite a regra conflitante.");
        }
    }
}
