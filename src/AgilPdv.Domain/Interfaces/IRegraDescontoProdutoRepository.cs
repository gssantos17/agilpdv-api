using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IRegraDescontoProdutoRepository
{
    Task<IReadOnlyList<RegraDescontoProduto>> ObterTodosAsync();
    Task<IReadOnlyList<RegraDescontoProduto>> ObterAtivosAsync();
    Task<RegraDescontoProduto?> ObterPorIdAsync(long id);
    Task<long> CriarAsync(RegraDescontoProduto regra);
    Task AtualizarAsync(RegraDescontoProduto regra);
    Task<IReadOnlyList<long>> ObterProdutosEmOutrasRegrasAtivasAsync(IEnumerable<long> produtoIds, long? regraIgnoradaId = null);
}
