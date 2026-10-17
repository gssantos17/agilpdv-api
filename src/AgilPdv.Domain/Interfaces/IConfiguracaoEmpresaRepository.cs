using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IConfiguracaoEmpresaRepository
{
    Task<ConfiguracaoEmpresa> ObterAsync();
    Task AtualizarDadosAsync(ConfiguracaoEmpresa configuracao);
    Task AtualizarLogoAsync(string? logoUrl);
}
