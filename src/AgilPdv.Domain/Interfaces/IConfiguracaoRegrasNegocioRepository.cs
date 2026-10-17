using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IConfiguracaoRegrasNegocioRepository
{
    Task<ConfiguracaoRegrasNegocio> ObterAsync();
    Task AtualizarAsync(ConfiguracaoRegrasNegocio configuracao);
}
