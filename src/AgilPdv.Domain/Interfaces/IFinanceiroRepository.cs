using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Interfaces;

public interface IFinanceiroRepository
{
    Task<long> CriarContaReceberAsync(ContaReceber conta, IDbTransaction? transaction = null);
    Task<ContaReceber?> ObterContaReceberPorIdAsync(long id, IDbTransaction? transaction = null);
    Task<IEnumerable<ContaReceber>> ObterContasReceberPorClienteAsync(long clienteId);
    Task<bool> AtualizarPagamentoContaReceberAsync(long id, decimal valorPago, StatusContaReceber status, DateTime? dataQuitacao, IDbTransaction? transaction = null);
    Task CancelarContasReceberPorVendaIdAsync(long vendaId, IDbTransaction transaction);

    Task<long> CriarContaPagarAsync(ContaPagar conta, IDbTransaction? transaction = null);
    Task<ContaPagar?> ObterContaPagarPorIdAsync(long id, IDbTransaction? transaction = null);
    Task<IEnumerable<ContaPagar>> ObterContasPagarPendentesAsync();
    Task<bool> BaixarContaPagarAsync(long id, StatusContaPagar status, DateTime dataPagamento, IDbTransaction? transaction = null);
}