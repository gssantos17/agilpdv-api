using System.Threading.Tasks;
using AgilPdv.Application.DTOs.ConfiguracaoRegrasNegocio;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Application.Interfaces;

public interface IConfiguracaoRegrasNegocioService
{
    Task<ConfiguracaoRegrasNegocioDto> ObterAsync();
    Task<ConfiguracaoRegrasNegocioDto> AtualizarAsync(AtualizarConfiguracaoRegrasNegocioDto dto);
    Task<ConfiguracaoRegrasNegocio> ObterConfiguracaoAsync();
}
