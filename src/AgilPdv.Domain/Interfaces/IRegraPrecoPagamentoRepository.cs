using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IRegraPrecoPagamentoRepository
{
    Task<IReadOnlyList<RegraPrecoPagamento>> ObterTodosAsync();
    Task<IReadOnlyList<RegraPrecoPagamento>> ObterAtivosAsync();
    Task<RegraPrecoPagamento?> ObterPorIdAsync(long id);
    Task<RegraPrecoPagamento?> ObterPorFormaPagamentoAsync(int formaPagamento, long? idIgnorado = null);
    Task<long> CriarAsync(RegraPrecoPagamento regra);
    Task AtualizarAsync(RegraPrecoPagamento regra);
}
