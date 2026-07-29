using System;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Caixas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using Mapster;

namespace AgilPdv.Application.Services;

public class CaixaService : ICaixaService
{
    private readonly ICaixaRepository _caixaRepository;
    private readonly ICaixaDomainService _caixaDomainService;

    public CaixaService(
        ICaixaRepository caixaRepository,
        ICaixaDomainService caixaDomainService)
    {
        _caixaRepository = caixaRepository;
        _caixaDomainService = caixaDomainService;
    }

    public async Task<CaixaResponseDto> ObterPorIdAsync(long id)
    {
        var caixa = await _caixaRepository.ObterPorIdAsync(id);

        if (caixa == null)
            throw new NaoEncontradoException($"Caixa com ID '{id}' não foi encontrado.");

        return caixa.Adapt<CaixaResponseDto>();
    }

    public async Task<CaixaResponseDto?> ObterAbertoPorUsuarioAsync(long usuarioId)
    {
        var caixa = await _caixaRepository.ObterAbertoPorUsuarioAsync(usuarioId);
        return caixa?.Adapt<CaixaResponseDto>();
    }

    public async Task<CaixaResponseDto> AbrirCaixaAsync(long usuarioId, AbrirCaixaDto dto)
    {
        var caixaAbertoAtual = await _caixaRepository.ObterAbertoPorUsuarioAsync(usuarioId);

        _caixaDomainService.ValidarAbertura(caixaAbertoAtual, dto.ValorAbertura);

        var novoCaixa = new Caixa
        {
            UsuarioId = usuarioId,
            DataAbertura = DateTime.UtcNow,
            ValorAbertura = dto.ValorAbertura,
            Status = StatusCaixa.Aberto
        };

        var caixaId = await _caixaRepository.AbrirAsync(novoCaixa);

        return await ObterPorIdAsync(caixaId);
    }

    public async Task<CaixaResponseDto> FecharCaixaAsync(long id, FecharCaixaDto dto)
    {
        var caixa = await _caixaRepository.ObterPorIdAsync(id);

        _caixaDomainService.ValidarFechamento(caixa, dto.ValorFechamentoInformado);

        decimal valorCalculado = caixa!.ValorAbertura;

        caixa.DataFechamento = DateTime.UtcNow;
        caixa.ValorFechamentoInformado = dto.ValorFechamentoInformado;
        caixa.ValorFechamentoCalculado = valorCalculado;
        caixa.Diferenca = dto.ValorFechamentoInformado - valorCalculado;
        caixa.Status = StatusCaixa.Fechado;

        await _caixaRepository.FecharAsync(caixa);

        return caixa.Adapt<CaixaResponseDto>();
    }
}