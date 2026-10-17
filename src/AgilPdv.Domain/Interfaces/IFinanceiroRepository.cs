using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Domain.Interfaces;

public interface IFinanceiroRepository
{
    Task<long> CriarContaReceberAsync(ContaReceber conta, IDbTransaction? transaction = null);
    Task<ContaReceber?> ObterContaReceberPorIdAsync(long id, IDbTransaction? transaction = null);
    Task<IEnumerable<ContaReceber>> ObterContasReceberPorVendaIdAsync(long vendaId, IDbTransaction? transaction = null);
    Task<ListaPaginada<ContaReceber>> ObterContasReceberPaginadasAsync(FinanceiroQueryParams queryParams);
    Task<IEnumerable<ContaReceber>> ObterContasReceberPorClienteAsync(long clienteId);
    Task<bool> ClientePossuiContaVencidaEmAbertoAsync(long clienteId, IDbTransaction? transaction = null);
    Task<bool> AtualizarPagamentoContaReceberAsync(long id, decimal valorPago, StatusContaReceber status, DateTime? dataQuitacao, IDbTransaction? transaction = null);
    Task CancelarContasReceberPorVendaIdAsync(long vendaId, IDbTransaction transaction);
    Task RegistrarMovimentacaoFinanceiraAsync(MovimentacaoFinanceira movimentacao, IDbTransaction? transaction = null);
    Task<IEnumerable<MovimentacaoFinanceira>> ObterHistoricoFinanceiroAsync(short tipoConta, long contaId);

    Task<long> CriarContaPagarAsync(ContaPagar conta, IDbTransaction? transaction = null);
    Task<ContaPagar?> ObterContaPagarPorIdAsync(long id, IDbTransaction? transaction = null);
    Task<ListaPaginada<ContaPagar>> ObterContasPagarPaginadasAsync(FinanceiroQueryParams queryParams);
    Task<IEnumerable<ContaPagar>> ObterContasPagarPendentesAsync();
    Task<bool> BaixarContaPagarAsync(long id, StatusContaPagar status, DateTime dataPagamento, IDbTransaction? transaction = null);
}
