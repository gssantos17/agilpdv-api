using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.RegrasPrecoPagamento;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Services;

public sealed class RegraPrecoPagamentoService : IRegraPrecoPagamentoService
{
    private readonly IRegraPrecoPagamentoRepository _repository;
    private readonly IRegraPrecoPagamentoDomainService _domainService;

    public RegraPrecoPagamentoService(IRegraPrecoPagamentoRepository repository, IRegraPrecoPagamentoDomainService domainService)
    {
        _repository = repository;
        _domainService = domainService;
    }

    public async Task<IReadOnlyList<RegraPrecoPagamentoResponseDto>> ObterTodosAsync() =>
        (await _repository.ObterTodosAsync()).Select(Mapear).ToList();

    public async Task<IReadOnlyList<RegraPrecoPagamentoResponseDto>> ObterAtivosAsync() =>
        (await _repository.ObterAtivosAsync()).Select(Mapear).ToList();

    public async Task<RegraPrecoPagamentoResponseDto> ObterPorIdAsync(long id) =>
        Mapear(await _repository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Regra de preço com ID '{id}' não foi encontrada."));

    public async Task<RegraPrecoPagamentoResponseDto> CriarAsync(CriarRegraPrecoPagamentoDto dto, long usuarioId)
    {
        var regra = new RegraPrecoPagamento
        {
            FormaPagamento = dto.FormaPagamento,
            PercentualAcrescimo = dto.PercentualAcrescimo,
            Ativo = true,
            CriadoPorUsuarioId = usuarioId,
            CriadoEm = DateTime.UtcNow
        };
        await _domainService.ValidarConfiguracaoAsync(regra);
        regra.Id = await _repository.CriarAsync(regra);
        return await ObterPorIdAsync(regra.Id);
    }

    public async Task AtualizarAsync(long id, AtualizarRegraPrecoPagamentoDto dto)
    {
        var regra = await _repository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Regra de preço com ID '{id}' não foi encontrada.");

        regra.FormaPagamento = dto.FormaPagamento;
        regra.PercentualAcrescimo = dto.PercentualAcrescimo;
        regra.Ativo = dto.Ativo;
        regra.AtualizadoEm = DateTime.UtcNow;
        await _domainService.ValidarConfiguracaoAsync(regra, id);
        await _repository.AtualizarAsync(regra);
    }

    public async Task<decimal> AplicarAcrescimosAsync(IEnumerable<PagamentoVenda> pagamentos)
    {
        var lista = pagamentos.ToList();
        var regras = await _repository.ObterAtivosAsync();
        return _domainService.AplicarAcrescimos(lista, regras);
    }

    private static RegraPrecoPagamentoResponseDto Mapear(RegraPrecoPagamento regra) => new()
    {
        Id = regra.Id,
        FormaPagamento = regra.FormaPagamento,
        PercentualAcrescimo = regra.PercentualAcrescimo,
        Ativo = regra.Ativo,
        CriadoPorUsuarioId = regra.CriadoPorUsuarioId,
        CriadoEm = regra.CriadoEm,
        AtualizadoEm = regra.AtualizadoEm
    };
}
