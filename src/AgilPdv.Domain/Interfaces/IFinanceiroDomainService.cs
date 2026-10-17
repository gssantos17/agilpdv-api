using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IFinanceiroDomainService
{

    Task ValidarCriacaoContaReceberAsync(ContaReceber conta);
    void ValidarPagamentoContaReceber(ContaReceber conta, decimal valorASerPago);


    Task ValidarCriacaoContaPagarAsync(ContaPagar conta);
    void ValidarBaixaContaPagar(ContaPagar conta, Caixa? caixaAberto = null);
}
