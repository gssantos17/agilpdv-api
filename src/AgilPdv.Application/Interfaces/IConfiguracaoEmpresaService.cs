using System.Threading.Tasks;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;

namespace AgilPdv.Application.Interfaces;

public interface IConfiguracaoEmpresaService
{
    Task<ConfiguracaoEmpresaDto> ObterAsync();
    Task<ConfiguracaoEmpresaDto> AtualizarAsync(AtualizarConfiguracaoEmpresaDto dto);
    Task<ConfiguracaoEmpresaDto> AtualizarLogoAsync(string? logoUrl);
}
