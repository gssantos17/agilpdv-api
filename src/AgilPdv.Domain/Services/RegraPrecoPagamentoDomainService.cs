using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public sealed class RegraPrecoPagamentoDomainService : IRegraPrecoPagamentoDomainService
{
    private readonly IRegraPrecoPagamentoRepository _repository;

    public RegraPrecoPagamentoDomainService(IRegraPrecoPagamentoRepository repository) => _repository = repository;

    public async Task ValidarConfiguracaoAsync(RegraPrecoPagamento regra, long? idIgnorado = null)
    {
        if (!Enum.IsDefined(regra.FormaPagamento))
            throw new RegraDeNegocioException("Selecione uma forma de pagamento válida.");

        if (regra.PercentualAcrescimo <= 0 || regra.PercentualAcrescimo > 100)
            throw new RegraDeNegocioException("O percentual de acréscimo deve ser maior que zero e menor ou igual a 100.");

        var existente = await _repository.ObterPorFormaPagamentoAsync((int)regra.FormaPagamento, idIgnorado);
        if (existente is not null)
            throw new RegraDeNegocioException("Já existe uma regra cadastrada para esta forma de pagamento.");
    }

    public decimal AplicarAcrescimos(IEnumerable<PagamentoVenda> pagamentos, IReadOnlyCollection<RegraPrecoPagamento> regrasAtivas)
    {
        var regrasPorForma = regrasAtivas.ToDictionary(regra => regra.FormaPagamento);
        decimal totalAcrescimos = 0;

        foreach (var pagamento in pagamentos)
        {
            pagamento.ValorBase = decimal.Round(pagamento.Valor, 2, MidpointRounding.AwayFromZero);
            pagamento.PercentualAcrescimo = 0;
            pagamento.ValorAcrescimo = 0;

            if (regrasPorForma.TryGetValue(pagamento.FormaPagamento, out var regra))
            {
                pagamento.PercentualAcrescimo = regra.PercentualAcrescimo;
                pagamento.ValorAcrescimo = decimal.Round(
                    pagamento.ValorBase * regra.PercentualAcrescimo / 100m,
                    2,
                    MidpointRounding.AwayFromZero);
                pagamento.Valor = pagamento.ValorBase + pagamento.ValorAcrescimo;
                totalAcrescimos += pagamento.ValorAcrescimo;
            }
        }

        return decimal.Round(totalAcrescimos, 2, MidpointRounding.AwayFromZero);
    }
}
