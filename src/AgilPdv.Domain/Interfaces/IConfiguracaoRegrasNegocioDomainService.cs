using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IConfiguracaoRegrasNegocioDomainService
{
    void Validar(ConfiguracaoRegrasNegocio configuracao);
}
