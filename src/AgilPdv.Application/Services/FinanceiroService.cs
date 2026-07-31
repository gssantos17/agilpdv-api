using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using Mapster;

namespace AgilPdv.Application.Services;

public class FinanceiroService : IFinanceiroService
{
    private readonly IFinanceiroRepository _financeiroRepository;
    private readonly IFinanceiroDomainService _financeiroDomainService;
    private readonly IClienteRepository _clienteRepository;
    private readonly IFornecedorRepository _fornecedorRepository;
    private readonly ICaixaRepository _caixaRepository;
    private readonly IDbConnectionFactory _connectionFactory;

    public FinanceiroService(
        IFinanceiroRepository financeiroRepository,
        IFinanceiroDomainService financeiroDomainService,
        IClienteRepository clienteRepository,
        IFornecedorRepository fornecedorRepository,
        ICaixaRepository caixaRepository,
        IDbConnectionFactory connectionFactory)
    {
        _financeiroRepository = financeiroRepository;
        _financeiroDomainService = financeiroDomainService;
        _clienteRepository = clienteRepository;
        _fornecedorRepository = fornecedorRepository;
        _caixaRepository = caixaRepository;
        _connectionFactory = connectionFactory;
    }

    #region Contas a Receber

    public async Task<ContaReceberResponseDto> CriarContaReceberAsync(CriarContaReceberDto dto)
    {
        var conta = dto.Adapt<ContaReceber>();
        conta.Status = StatusContaReceber.Pendente;
        conta.ValorPago = 0;
        conta.CriadoEm = DateTime.UtcNow;

        await _financeiroDomainService.ValidarCriacaoContaReceberAsync(conta);

        using var connection = _connectionFactory.CreateConnection();
        if (connection.State != ConnectionState.Open)
            connection.Open();

        using var transaction = connection.BeginTransaction();

        try
        {
            var id = await _financeiroRepository.CriarContaReceberAsync(conta, transaction);
            conta.Id = id;

            // Incrementa o saldo devedor do cliente no lançamento da conta
            await _clienteRepository.AdicionarSaldoDevedorAsync(conta.ClienteId, conta.ValorTotal, transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterContaReceberPorIdAsync(conta.Id);
    }

    public async Task<ContaReceberResponseDto> ObterContaReceberPorIdAsync(long id)
    {
        var conta = await _financeiroRepository.ObterContaReceberPorIdAsync(id);
        if (conta == null)
        {
            throw new NaoEncontradoException($"Conta a receber com ID '{id}' não foi encontrada.");
        }

        var dto = conta.Adapt<ContaReceberResponseDto>();

        var cliente = await _clienteRepository.ObterPorIdAsync(conta.ClienteId);
        dto.NomeCliente = cliente?.Nome;

        return dto;
    }

    public async Task<IEnumerable<ContaReceberResponseDto>> ObterContasReceberPorClienteAsync(long clienteId)
    {
        var cliente = await _clienteRepository.ObterPorIdAsync(clienteId);
        if (cliente == null)
        {
            throw new NaoEncontradoException($"Cliente com ID '{clienteId}' não foi encontrado.");
        }

        var contas = await _financeiroRepository.ObterContasReceberPorClienteAsync(clienteId);
        var dtos = contas.Adapt<IEnumerable<ContaReceberResponseDto>>();

        foreach (var dto in dtos)
        {
            dto.NomeCliente = cliente.Nome;
        }

        return dtos;
    }

    public async Task<ContaReceberResponseDto> RegistrarPagamentoContaReceberAsync(long id, RegistrarPagamentoContaReceberDto dto)
    {
        var conta = await _financeiroRepository.ObterContaReceberPorIdAsync(id);
        if (conta == null)
        {
            throw new NaoEncontradoException($"Conta a receber com ID '{id}' não foi encontrada.");
        }

        _financeiroDomainService.ValidarPagamentoContaReceber(conta, dto.ValorPago);

        var novoValorPago = conta.ValorPago + dto.ValorPago;
        var estaQuitada = novoValorPago >= conta.ValorTotal;

        var novoStatus = estaQuitada ? StatusContaReceber.Quitado : StatusContaReceber.Parcial;
        DateTime? dataQuitacao = estaQuitada ? DateTime.UtcNow : null;

        using var connection = _connectionFactory.CreateConnection();
        if (connection.State != ConnectionState.Open)
            connection.Open();

        using var transaction = connection.BeginTransaction();

        try
        {
            var atualizado = await _financeiroRepository.AtualizarPagamentoContaReceberAsync(id, novoValorPago, novoStatus, dataQuitacao, transaction);
            if (!atualizado)
            {
                throw new RegraDeNegocioException($"Não foi possível registrar o pagamento da conta a receber ID '{id}'.");
            }

            // Abate o valor pago do saldo devedor do cliente
            await _clienteRepository.SubtrairSaldoDevedorAsync(conta.ClienteId, dto.ValorPago, transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterContaReceberPorIdAsync(id);
    }

    #endregion

    #region Contas a Pagar

    public async Task<ContaPagarResponseDto> CriarContaPagarAsync(CriarContaPagarDto dto)
    {
        var conta = dto.Adapt<ContaPagar>();
        conta.Status = StatusContaPagar.Pendente;
        conta.CriadoEm = DateTime.UtcNow;

        await _financeiroDomainService.ValidarCriacaoContaPagarAsync(conta);

        using var connection = _connectionFactory.CreateConnection();
        if (connection.State != ConnectionState.Open)
            connection.Open();

        using var transaction = connection.BeginTransaction();

        try
        {
            var id = await _financeiroRepository.CriarContaPagarAsync(conta, transaction);
            conta.Id = id;

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterContaPagarPorIdAsync(conta.Id);
    }

    public async Task<ContaPagarResponseDto> ObterContaPagarPorIdAsync(long id)
    {
        var conta = await _financeiroRepository.ObterContaPagarPorIdAsync(id);
        if (conta == null)
        {
            throw new NaoEncontradoException($"Conta a pagar com ID '{id}' não foi encontrada.");
        }

        var dto = conta.Adapt<ContaPagarResponseDto>();

        if (conta.Fornecedor != null)
        {
            dto.NomeFornecedor = conta.Fornecedor.NomeFantasia;
        }
        else if (conta.FornecedorId.HasValue)
        {
            var fornecedor = await _fornecedorRepository.ObterPorIdAsync(conta.FornecedorId.Value);
            dto.NomeFornecedor = fornecedor?.NomeFantasia;
        }

        return dto;
    }

    public async Task<IEnumerable<ContaPagarResponseDto>> ObterContasPagarPendentesAsync()
    {
        var contas = await _financeiroRepository.ObterContasPagarPendentesAsync();
        var dtos = contas.Adapt<List<ContaPagarResponseDto>>();

        foreach (var conta in contas)
        {
            if (conta.Fornecedor != null)
            {
                var dto = dtos.Find(d => d.Id == conta.Id);
                if (dto != null)
                {
                    dto.NomeFornecedor = conta.Fornecedor.NomeFantasia;
                }
            }
        }

        return dtos;
    }

    public async Task<ContaPagarResponseDto> BaixarContaPagarAsync(long id, BaixarContaPagarDto dto)
    {
        var conta = await _financeiroRepository.ObterContaPagarPorIdAsync(id);
        if (conta == null)
        {
            throw new NaoEncontradoException($"Conta a pagar com ID '{id}' não foi encontrada.");
        }

        Caixa? caixaAberto = null;
        if (conta.OrigemPagamento == OrigemPagamento.Caixa)
        {
            if (!dto.CaixaId.HasValue)
            {
                throw new RegraDeNegocioException("O ID do Caixa deve ser informado para pagamentos originados do caixa.");
            }

            caixaAberto = await _caixaRepository.ObterPorIdAsync(dto.CaixaId.Value);
        }

        _financeiroDomainService.ValidarBaixaContaPagar(conta, caixaAberto);

        var dataPagamento = DateTime.UtcNow;

        using var connection = _connectionFactory.CreateConnection();
        if (connection.State != ConnectionState.Open)
            connection.Open();

        using var transaction = connection.BeginTransaction();

        try
        {
            var baixado = await _financeiroRepository.BaixarContaPagarAsync(id, StatusContaPagar.Quitado, dataPagamento, transaction);
            if (!baixado)
            {
                throw new RegraDeNegocioException($"Não foi possível dar baixa na conta a pagar ID '{id}'.");
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterContaPagarPorIdAsync(id);
    }

    #endregion
}