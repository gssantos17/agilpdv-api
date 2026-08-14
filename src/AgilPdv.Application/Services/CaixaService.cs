using System;
using System.Collections.Generic;
using System.Linq;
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
            throw new NaoEncontradoException($"Caixa com ID '{id}' n�o foi encontrado.");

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

    public async Task<MovimentacaoCaixaResponseDto> AdicionarMovimentacaoAsync(long caixaId, long usuarioId, MovimentarCaixaDto dto)
    {
        var caixa = await _caixaRepository.ObterPorIdAsync(caixaId);

        _caixaDomainService.ValidarMovimentacao(caixa, dto.Tipo, dto.Valor);

        var movimentacao = new MovimentacaoCaixa
        {
            CaixaId = caixaId,
            UsuarioId = usuarioId,
            Tipo = dto.Tipo,
            Valor = dto.Valor,
            FormaPagamento = dto.FormaPagamento,
            Observacao = dto.Observacao,
            DataHora = DateTime.UtcNow
        };

        var movimentacaoId = await _caixaRepository.AdicionarMovimentacaoAsync(movimentacao);
        movimentacao.Id = movimentacaoId;

        return movimentacao.Adapt<MovimentacaoCaixaResponseDto>();
    }

    public async Task<IEnumerable<MovimentacaoCaixaResponseDto>> ObterMovimentacoesPorCaixaIdAsync(long caixaId)
    {
        var caixa = await _caixaRepository.ObterPorIdAsync(caixaId);

        if (caixa == null)
            throw new NaoEncontradoException($"Caixa com ID '{caixaId}' n�o foi encontrado.");

        var movimentacoes = await _caixaRepository.ObterMovimentacoesPorCaixaIdAsync(caixaId);

        return movimentacoes.Adapt<IEnumerable<MovimentacaoCaixaResponseDto>>();
    }

    public async Task<CaixaResponseDto> FecharCaixaAsync(long id, FecharCaixaDto dto)
    {
        var caixa = await _caixaRepository.ObterPorIdAsync(id);

        _caixaDomainService.ValidarFechamento(caixa, dto.ValorFechamentoInformado);

        var resumo = await _caixaRepository.ObterResumoFechamentoAsync(id);

        if (resumo == null)
            throw new NaoEncontradoException(
                "Não foi possível obter o resumo do caixa para fechamento.");

        caixa!.DataFechamento = DateTime.UtcNow;
        caixa.ValorFechamentoInformado = dto.ValorFechamentoInformado;
        caixa.ValorFechamentoCalculado = resumo.ValorCalculado;
        caixa.Diferenca = dto.ValorFechamentoInformado - resumo.ValorCalculado;
        caixa.Status = StatusCaixa.Fechado;

        await _caixaRepository.FecharAsync(caixa);

        return caixa.Adapt<CaixaResponseDto>();
    }
    
    public async Task<ResumoFechamentoCaixaResponseDto> ObterResumoFechamentoAsync(long usuarioId)
    {
        var caixa = await _caixaRepository.ObterAbertoPorUsuarioAsync(usuarioId);

        if (caixa == null)
            throw new NaoEncontradoException(
                "Não existe um caixa aberto para o usuário.");

        var resumo = await _caixaRepository.ObterResumoFechamentoAsync(caixa.Id);

        if (resumo == null)
            throw new NaoEncontradoException(
                "Não foi possível obter o resumo do caixa aberto.");

        return resumo.Adapt<ResumoFechamentoCaixaResponseDto>();
    }
}