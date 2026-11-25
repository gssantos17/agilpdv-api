using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;
using Mapster;

namespace AgilPdv.Application.Services;

public sealed class ContasPagarService : IContasPagarService
{
    private readonly IFinanceiroRepository _financeiroRepository;
    private readonly IFinanceiroDomainService _financeiroDomainService;
    private readonly IFornecedorRepository _fornecedorRepository;
    private readonly ICaixaRepository _caixaRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ContasPagarService(
        IFinanceiroRepository financeiroRepository,
        IFinanceiroDomainService financeiroDomainService,
        IFornecedorRepository fornecedorRepository,
        ICaixaRepository caixaRepository,
        IUnitOfWork unitOfWork)
    {
        _financeiroRepository = financeiroRepository;
        _financeiroDomainService = financeiroDomainService;
        _fornecedorRepository = fornecedorRepository;
        _caixaRepository = caixaRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ContaPagarResponseDto> CriarContaPagarAsync(
        CriarContaPagarDto dto,
        long? usuarioId = null)
    {
        var conta = dto.Adapt<ContaPagar>();
        conta.Status = StatusContaPagar.Pendente;
        conta.CriadoEm = DateTime.UtcNow;

        await _financeiroDomainService.ValidarCriacaoContaPagarAsync(conta);

        var transaction = _unitOfWork.BeginTransaction();

        try
        {
            var id = await _financeiroRepository.CriarContaPagarAsync(conta, transaction);
            conta.Id = id;

            await FinanceiroMovimentacaoHelper.RegistrarAsync(
                _financeiroRepository,
                TipoContaFinanceira.ContaPagar,
                conta.Id,
                TipoEventoFinanceiro.Criada,
                conta.Valor,
                $"Criação da conta a pagar: {conta.Descricao}",
                usuarioId,
                null,
                null,
                null,
                (short)conta.Status,
                transaction);

            _unitOfWork.Commit();
        }
        catch
        {
            _unitOfWork.Rollback();
            throw;
        }

        return await ObterContaPagarPorIdAsync(conta.Id);
    }

    public async Task<ContaPagarResponseDto> ObterContaPagarPorIdAsync(long id)
    {
        var conta = await _financeiroRepository.ObterContaPagarPorIdAsync(id);
        if (conta is null)
        {
            throw new NaoEncontradoException(
                $"Conta a pagar com ID '{id}' não foi encontrada.");
        }

        var dto = conta.Adapt<ContaPagarResponseDto>();
        if (conta.Fornecedor is not null)
        {
            dto.NomeFornecedor = conta.Fornecedor.NomeFantasia;
        }
        else if (conta.FornecedorId.HasValue)
        {
            var fornecedor = await _fornecedorRepository.ObterPorIdAsync(
                conta.FornecedorId.Value);
            dto.NomeFornecedor = fornecedor?.NomeFantasia;
        }

        return dto;
    }

    public async Task<ListaPaginada<ContaPagarResponseDto>> ObterContasPagarAsync(
        FinanceiroQueryParams queryParams)
    {
        var paginaAtual = queryParams.Pagina <= 0 ? 1 : queryParams.Pagina;
        var limite = queryParams.Limite <= 0 ? 20 : queryParams.Limite;
        limite = Math.Min(limite, 200);

        var resultado = await _financeiroRepository.ObterContasPagarPaginadasAsync(
            new FinanceiroQueryParams
            {
                Pagina = paginaAtual,
                Limite = limite,
                FornecedorId = queryParams.FornecedorId,
                Status = queryParams.Status,
                DataInicio = queryParams.DataInicio,
                DataFim = queryParams.DataFim,
                Busca = queryParams.Busca
            });

        var itens = resultado.Itens
            .Select(conta =>
            {
                var dto = conta.Adapt<ContaPagarResponseDto>();
                dto.NomeFornecedor = conta.Fornecedor?.NomeFantasia;
                return dto;
            })
            .ToList();

        return new ListaPaginada<ContaPagarResponseDto>(
            itens,
            resultado.TotalRegistros,
            paginaAtual,
            limite);
    }

    public async Task<IEnumerable<ContaPagarResponseDto>> ObterContasPagarPendentesAsync()
    {
        var contas = await _financeiroRepository.ObterContasPagarPendentesAsync();
        var dtos = contas.Adapt<List<ContaPagarResponseDto>>();

        foreach (var conta in contas)
        {
            if (conta.Fornecedor is not null)
            {
                var dto = dtos.Find(item => item.Id == conta.Id);
                if (dto is not null)
                {
                    dto.NomeFornecedor = conta.Fornecedor.NomeFantasia;
                }
            }
        }

        return dtos;
    }

    public async Task<ContaPagarResponseDto> BaixarContaPagarAsync(
        long id,
        BaixarContaPagarDto dto,
        long? usuarioId = null)
    {
        var conta = await _financeiroRepository.ObterContaPagarPorIdAsync(id);
        if (conta is null)
        {
            throw new NaoEncontradoException(
                $"Conta a pagar com ID '{id}' não foi encontrada.");
        }

        Caixa? caixaAberto = null;
        if (conta.OrigemPagamento == OrigemPagamento.Caixa)
        {
            if (!dto.CaixaId.HasValue)
            {
                throw new RegraDeNegocioException(
                    "O ID do Caixa deve ser informado para pagamentos originados do caixa.");
            }

            caixaAberto = await _caixaRepository.ObterPorIdAsync(dto.CaixaId.Value);
        }

        _financeiroDomainService.ValidarBaixaContaPagar(conta, caixaAberto);
        var dataPagamento = DateTime.UtcNow;
        var transaction = _unitOfWork.BeginTransaction();

        try
        {
            var baixado = await _financeiroRepository.BaixarContaPagarAsync(
                id,
                StatusContaPagar.Quitado,
                dataPagamento,
                transaction);
            if (!baixado)
            {
                throw new RegraDeNegocioException(
                    $"Não foi possível dar baixa na conta a pagar ID '{id}'.");
            }

            await FinanceiroMovimentacaoHelper.RegistrarAsync(
                _financeiroRepository,
                TipoContaFinanceira.ContaPagar,
                id,
                TipoEventoFinanceiro.Baixa,
                conta.Valor,
                $"Baixa da conta a pagar: {conta.Descricao}",
                usuarioId,
                null,
                null,
                (short)conta.Status,
                (short)StatusContaPagar.Quitado,
                transaction);

            _unitOfWork.Commit();
        }
        catch
        {
            _unitOfWork.Rollback();
            throw;
        }

        return await ObterContaPagarPorIdAsync(id);
    }

    public async Task<IEnumerable<MovimentacaoFinanceiraResponseDto>>
        ObterHistoricoContaPagarAsync(long contaId)
    {
        var conta = await _financeiroRepository.ObterContaPagarPorIdAsync(contaId);
        if (conta is null)
        {
            throw new NaoEncontradoException(
                $"Conta a pagar com ID '{contaId}' não foi encontrada.");
        }

        var historico = await _financeiroRepository.ObterHistoricoFinanceiroAsync(
            (short)TipoContaFinanceira.ContaPagar,
            contaId);
        return historico.Adapt<IEnumerable<MovimentacaoFinanceiraResponseDto>>();
    }
}
