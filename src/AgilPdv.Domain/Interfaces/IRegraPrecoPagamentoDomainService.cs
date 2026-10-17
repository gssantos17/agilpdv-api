using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IRegraPrecoPagamentoDomainService
{
    Task ValidarConfiguracaoAsync(RegraPrecoPagamento regra, long? idIgnorado = null);
    decimal AplicarAcrescimos(IEnumerable<PagamentoVenda> pagamentos, IReadOnlyCollection<RegraPrecoPagamento> regrasAtivas);
}
