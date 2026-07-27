using AgilPdv.Domain.Entities;
using AgilPdv.Domain.QueryParams;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgilPdv.Domain.Interfaces;

public interface IProdutoRepository
{
	Task<(IEnumerable<Produto> Itens, int TotalRegistros)> ObterTodosAsync(ProdutoQueryParams queryParams);

	Task<Produto?> ObterPorIdAsync(long id);

	Task<Produto?> ObterPorCodigoBarrasAsync(string codigoBarras);

	Task<IEnumerable<Produto>> BuscarPorNomeAsync(string termo);

	Task<IEnumerable<Produto>> BuscarParaPdvAsync(string termo);

	Task<long> CriarAsync(Produto produto);

	Task AtualizarAsync(Produto produto);

	Task AlterarStatusAsync(long id, bool ativo);
}