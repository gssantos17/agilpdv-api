using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Domain.QueryResults;

namespace AgilPdv.Domain.Interfaces;

public interface IProdutoRepository
{
    Task<ProdutoListaResultado> ObterTodosAsync(ProdutoQueryParams queryParams);

    Task<Produto?> ObterPorIdAsync(long id);

    Task<IEnumerable<Produto>> ObterPorIdsAsync(IEnumerable<long> ids);
    Task<IEnumerable<Produto>> ObterPorIdsParaVendaAsync(IEnumerable<long> ids);

    Task<Produto?> ObterPorCodigoBarrasAsync(string codigoBarras);

    Task<IEnumerable<Produto>> BuscarPorNomeAsync(string termo);

    Task<IEnumerable<Produto>> BuscarParaPdvAsync(string termo);

    Task<long> CriarAsync(Produto produto);

    Task AtualizarAsync(Produto produto);

    Task<bool> AlterarStatusAsync(long id, bool ativo);

    Task<bool> AdicionarEstoqueAsync(long id, decimal quantidade, decimal? novoPrecoCusto = null, decimal? novoPrecoVenda = null, IDbTransaction? transaction = null);

    Task<bool> SubtrairEstoqueAsync(long id, decimal quantidade, IDbTransaction? transaction = null);
}
