using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IEstoqueRepository
{
    Task RegistrarMovimentacaoAsync(MovimentacaoEstoque movimentacao, IDbTransaction? transaction = null);

    Task<IEnumerable<MovimentacaoEstoque>> ObterPorProdutoIdAsync(long produtoId);
}
