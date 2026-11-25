using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IEstoqueRepository
{
    Task RegistrarMovimentacaoAsync(MovimentacaoEstoque movimentacao, ITransactionContext? transaction = null);

    Task<IEnumerable<MovimentacaoEstoque>> ObterPorProdutoIdAsync(long produtoId);
}
