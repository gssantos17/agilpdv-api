using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public sealed class ConfiguracaoRegrasNegocioDomainService : IConfiguracaoRegrasNegocioDomainService
{
    public void Validar(ConfiguracaoRegrasNegocio configuracao)
    {
        if (configuracao.DiasVencimentoCrediario is < 1 or > 365)
            throw new RegraDeNegocioException("O prazo do crediário deve estar entre 1 e 365 dias.");
        if (configuracao.DiasAvisoVencimento is < 0 or > 90)
            throw new RegraDeNegocioException("O aviso de vencimento deve estar entre 0 e 90 dias.");
        if (configuracao.TaxaEntregaPadrao < 0)
            throw new RegraDeNegocioException("A taxa padrão de entrega não pode ser negativa.");
        if (configuracao.PercentualMaximoVoucher is <= 0 or > 100)
            throw new RegraDeNegocioException("O percentual máximo de voucher deve estar entre 0 e 100.");
    }
}
