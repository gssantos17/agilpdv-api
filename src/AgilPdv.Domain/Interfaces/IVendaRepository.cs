using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IVendaRepository
{
    Task<long> ObterProximoNumeroSequencialAsync(IDbTransaction? transaction = null);
    Task<long> CriarAsync(Venda venda, IDbTransaction? transaction = null);
    Task InserirItensAsync(IEnumerable<ItemVenda> itens, IDbTransaction? transaction = null);
    Task InserirPagamentosAsync(IEnumerable<PagamentoVenda> pagamentos, IDbTransaction? transaction = null);
    Task<Venda?> ObterPorIdAsync(long id);
    Task<IEnumerable<Venda>> ObterPorCaixaIdAsync(long caixaId);
    Task<bool> CancelarAsync(long id, IDbTransaction? transaction = null);
    Task<decimal> ObterTotalVendasEmDinheiroPorCaixaIdAsync(long caixaId, IDbTransaction? transaction = null);
}
