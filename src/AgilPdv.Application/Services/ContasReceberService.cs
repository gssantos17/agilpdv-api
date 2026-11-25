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

public sealed class ContasReceberService : IContasReceberService
{
    private readonly IFinanceiroRepository _financeiroRepository;
    private readonly IFinanceiroDomainService _financeiroDomainService;
    private readonly IClienteRepository _clienteRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ContasReceberService(
        IFinanceiroRepository financeiroRepository,
        IFinanceiroDomainService financeiroDomainService,
        IClienteRepository clienteRepository,
        IUnitOfWork unitOfWork)
    {
        _financeiroRepository = financeiroRepository;
        _financeiroDomainService = financeiroDomainService;
        _clienteRepository = clienteRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ContaReceberResponseDto> CriarContaReceberAsync(
        CriarContaReceberDto dto,
        long? usuarioId = null)
    {
        var conta = dto.Adapt<ContaReceber>();
        conta.Status = StatusContaReceber.Pendente;
        conta.ValorPago = 0;
        conta.CriadoEm = DateTime.UtcNow;

        await _financeiroDomainService.ValidarCriacaoContaReceberAsync(conta);

        var transaction = _unitOfWork.BeginTransaction();

        try
        {
            var id = await _financeiroRepository.CriarContaReceberAsync(conta, transaction);
            conta.Id = id;

            var saldoAtualizado = await _clienteRepository.AdicionarSaldoDevedorAsync(
                conta.ClienteId,
                conta.ValorTotal,
                transaction);

            if (!saldoAtualizado)
            {
                throw new RegraDeNegocioException(
                    "O limite de crédito do cliente foi excedido ou o cliente não está disponível.");
            }

            await FinanceiroMovimentacaoHelper.RegistrarAsync(
                _financeiroRepository,
                TipoContaFinanceira.ContaReceber,
                conta.Id,
                TipoEventoFinanceiro.Criada,
                conta.ValorTotal,
                $"Criação da conta a receber: {conta.Descricao}",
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

        return await ObterContaReceberPorIdAsync(conta.Id);
    }

    public async Task<ContaReceberResponseDto> ObterContaReceberPorIdAsync(long id)
    {
        var conta = await _financeiroRepository.ObterContaReceberPorIdAsync(id);
        if (conta is null)
        {
            throw new NaoEncontradoException(
                $"Conta a receber com ID '{id}' não foi encontrada.");
        }

        var dto = conta.Adapt<ContaReceberResponseDto>();
        var cliente = await _clienteRepository.ObterPorIdAsync(conta.ClienteId);
        dto.NomeCliente = cliente?.Nome;

        return dto;
    }

    public async Task<ListaPaginada<ContaReceberResponseDto>> ObterContasReceberAsync(
        FinanceiroQueryParams queryParams)
    {
        var paginaAtual = queryParams.Pagina <= 0 ? 1 : queryParams.Pagina;
        var limite = queryParams.Limite <= 0 ? 20 : queryParams.Limite;
        limite = Math.Min(limite, 200);

        var resultado = await _financeiroRepository.ObterContasReceberPaginadasAsync(
            new FinanceiroQueryParams
            {
                Pagina = paginaAtual,
                Limite = limite,
                ClienteId = queryParams.ClienteId,
                Status = queryParams.Status,
                DataInicio = queryParams.DataInicio,
                DataFim = queryParams.DataFim,
                Busca = queryParams.Busca
            });

        var itens = resultado.Itens
            .Select(conta =>
            {
                var dto = conta.Adapt<ContaReceberResponseDto>();
                dto.NomeCliente = conta.Cliente?.Nome;
                return dto;
            })
            .ToList();

        return new ListaPaginada<ContaReceberResponseDto>(
            itens,
            resultado.TotalRegistros,
            paginaAtual,
            limite);
    }

    public async Task<IEnumerable<ContaReceberResponseDto>> ObterContasReceberPorClienteAsync(
        long clienteId)
    {
        var cliente = await _clienteRepository.ObterPorIdAsync(clienteId);
        if (cliente is null)
        {
            throw new NaoEncontradoException(
                $"Cliente com ID '{clienteId}' não foi encontrado.");
        }

        var contas = await _financeiroRepository.ObterContasReceberPorClienteAsync(clienteId);
        var dtos = contas.Adapt<List<ContaReceberResponseDto>>();
        foreach (var dto in dtos)
        {
            dto.NomeCliente = cliente.Nome;
        }

        return dtos;
    }

    public async Task<ContaReceberResponseDto> RegistrarPagamentoContaReceberAsync(
        long id,
        RegistrarPagamentoContaReceberDto dto,
        long? usuarioId = null)
    {
        var conta = await _financeiroRepository.ObterContaReceberPorIdAsync(id);
        if (conta is null)
        {
            throw new NaoEncontradoException(
                $"Conta a receber com ID '{id}' não foi encontrada.");
        }

        _financeiroDomainService.ValidarPagamentoContaReceber(conta, dto.ValorPago);

        var novoValorPago = conta.ValorPago + dto.ValorPago;
        var estaQuitada = novoValorPago >= conta.ValorTotal;
        var novoStatus = estaQuitada
            ? StatusContaReceber.Quitado
            : StatusContaReceber.Parcial;
        DateTime? dataQuitacao = estaQuitada ? DateTime.UtcNow : null;

        var transaction = _unitOfWork.BeginTransaction();

        try
        {
            var atualizado = await _financeiroRepository.AtualizarPagamentoContaReceberAsync(
                id,
                novoValorPago,
                novoStatus,
                dataQuitacao,
                transaction);
            if (!atualizado)
            {
                throw new RegraDeNegocioException(
                    $"Não foi possível registrar o pagamento da conta a receber ID '{id}'.");
            }

            await _clienteRepository.SubtrairSaldoDevedorAsync(
                conta.ClienteId,
                dto.ValorPago,
                transaction);

            await FinanceiroMovimentacaoHelper.RegistrarAsync(
                _financeiroRepository,
                TipoContaFinanceira.ContaReceber,
                id,
                TipoEventoFinanceiro.Pagamento,
                dto.ValorPago,
                $"Pagamento registrado na conta a receber. Valor recebido: {dto.ValorPago:C}",
                usuarioId,
                conta.ValorPago,
                novoValorPago,
                (short)conta.Status,
                (short)novoStatus,
                transaction);

            _unitOfWork.Commit();
        }
        catch
        {
            _unitOfWork.Rollback();
            throw;
        }

        return await ObterContaReceberPorIdAsync(id);
    }

    public async Task<IEnumerable<MovimentacaoFinanceiraResponseDto>>
        ObterHistoricoContaReceberAsync(long contaId)
    {
        var conta = await _financeiroRepository.ObterContaReceberPorIdAsync(contaId);
        if (conta is null)
        {
            throw new NaoEncontradoException(
                $"Conta a receber com ID '{contaId}' não foi encontrada.");
        }

        var historico = await _financeiroRepository.ObterHistoricoFinanceiroAsync(
            (short)TipoContaFinanceira.ContaReceber,
            contaId);
        return historico.Adapt<IEnumerable<MovimentacaoFinanceiraResponseDto>>();
    }
}
