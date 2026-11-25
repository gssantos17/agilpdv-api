using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Domain.Interfaces;

public interface IFinanceiroRepository
{
    Task<long> CriarContaReceberAsync(ContaReceber conta, ITransactionContext? transaction = null);
    Task<ContaReceber?> ObterContaReceberPorIdAsync(long id, ITransactionContext? transaction = null);
    Task<IEnumerable<ContaReceber>> ObterContasReceberPorVendaIdAsync(long vendaId, ITransactionContext? transaction = null);
    Task<ListaPaginada<ContaReceber>> ObterContasReceberPaginadasAsync(FinanceiroQueryParams queryParams);
    Task<IEnumerable<ContaReceber>> ObterContasReceberPorClienteAsync(long clienteId);
    Task<bool> ClientePossuiContaVencidaEmAbertoAsync(long clienteId, ITransactionContext? transaction = null);
    Task<bool> AtualizarPagamentoContaReceberAsync(long id, decimal valorPago, StatusContaReceber status, DateTime? dataQuitacao, ITransactionContext? transaction = null);
    Task CancelarContasReceberPorVendaIdAsync(long vendaId, ITransactionContext transaction);
    Task RegistrarMovimentacaoFinanceiraAsync(MovimentacaoFinanceira movimentacao, ITransactionContext? transaction = null);
    Task<IEnumerable<MovimentacaoFinanceira>> ObterHistoricoFinanceiroAsync(short tipoConta, long contaId);

    Task<long> CriarContaPagarAsync(ContaPagar conta, ITransactionContext? transaction = null);
    Task<ContaPagar?> ObterContaPagarPorIdAsync(long id, ITransactionContext? transaction = null);
    Task<ListaPaginada<ContaPagar>> ObterContasPagarPaginadasAsync(FinanceiroQueryParams queryParams);
    Task<IEnumerable<ContaPagar>> ObterContasPagarPendentesAsync();
    Task<bool> BaixarContaPagarAsync(long id, StatusContaPagar status, DateTime dataPagamento, ITransactionContext? transaction = null);
}
