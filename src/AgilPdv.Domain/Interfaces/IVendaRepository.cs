using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IVendaRepository
{
    Task<long> ObterProximoNumeroSequencialAsync(ITransactionContext? transaction = null);
    Task<long> CriarAsync(Venda venda, ITransactionContext? transaction = null);
    Task InserirItensAsync(IEnumerable<ItemVenda> itens, ITransactionContext? transaction = null);
    Task InserirPagamentosAsync(IEnumerable<PagamentoVenda> pagamentos, ITransactionContext? transaction = null);
    Task<Venda?> ObterPorIdAsync(long id);
    Task<IEnumerable<Venda>> ObterPorCaixaIdAsync(long caixaId);
    Task<bool> CancelarAsync(long id, ITransactionContext? transaction = null);
    Task<decimal> ObterTotalVendasEmDinheiroPorCaixaIdAsync(long caixaId, ITransactionContext? transaction = null);
}
