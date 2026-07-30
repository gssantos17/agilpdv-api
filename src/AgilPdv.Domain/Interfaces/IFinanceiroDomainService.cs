using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IFinanceiroDomainService
{
    // Validações de Contas a Receber
    Task ValidarCriacaoContaReceberAsync(ContaReceber conta);
    void ValidarPagamentoContaReceber(ContaReceber conta, decimal valorASerPago);

    // Validações de Contas a Pagar
    Task ValidarCriacaoContaPagarAsync(ContaPagar conta);
    void ValidarBaixaContaPagar(ContaPagar conta, Caixa? caixaAberto = null);
}