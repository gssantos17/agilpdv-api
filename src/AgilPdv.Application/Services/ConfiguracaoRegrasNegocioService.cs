using System.Threading.Tasks;
using AgilPdv.Application.DTOs.ConfiguracaoRegrasNegocio;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Services;

public sealed class ConfiguracaoRegrasNegocioService : IConfiguracaoRegrasNegocioService
{
    private readonly IConfiguracaoRegrasNegocioRepository _repository;
    private readonly IConfiguracaoRegrasNegocioDomainService _domainService;

    public ConfiguracaoRegrasNegocioService(IConfiguracaoRegrasNegocioRepository repository, IConfiguracaoRegrasNegocioDomainService domainService)
    {
        _repository = repository;
        _domainService = domainService;
    }

    public async Task<ConfiguracaoRegrasNegocioDto> ObterAsync() => Mapear(await _repository.ObterAsync());

    public async Task<ConfiguracaoRegrasNegocio> ObterConfiguracaoAsync() => await _repository.ObterAsync();

    public async Task<ConfiguracaoRegrasNegocioDto> AtualizarAsync(AtualizarConfiguracaoRegrasNegocioDto dto)
    {
        var configuracao = new ConfiguracaoRegrasNegocio
        {
            DiasVencimentoCrediario = dto.DiasVencimentoCrediario,
            BloquearCrediarioComAtraso = dto.BloquearCrediarioComAtraso,
            DiasAvisoVencimento = dto.DiasAvisoVencimento,
            AlertarEstoqueMinimo = dto.AlertarEstoqueMinimo,
            TaxaEntregaPadrao = dto.TaxaEntregaPadrao,
            PercentualMaximoVoucher = dto.PercentualMaximoVoucher
        };
        _domainService.Validar(configuracao);
        await _repository.AtualizarAsync(configuracao);
        return await ObterAsync();
    }

    private static ConfiguracaoRegrasNegocioDto Mapear(ConfiguracaoRegrasNegocio c) => new(
        c.DiasVencimentoCrediario, c.BloquearCrediarioComAtraso, c.DiasAvisoVencimento,
        c.AlertarEstoqueMinimo, c.TaxaEntregaPadrao, c.PercentualMaximoVoucher, c.AtualizadoEm);
}
