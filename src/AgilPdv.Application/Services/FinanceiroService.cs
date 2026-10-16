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
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;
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

    public async Task<ContaReceberResponseDto> CriarContaReceberAsync(CriarContaReceberDto dto, long? usuarioId = null)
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

            var saldoAtualizado = await _clienteRepository.AdicionarSaldoDevedorAsync(
                conta.ClienteId,
                conta.ValorTotal,
                transaction);

            if (!saldoAtualizado)
            {
                throw new RegraDeNegocioException(
                    "O limite de crédito do cliente foi excedido ou o cliente não está disponível.");
            }

            await RegistrarMovimentacaoFinanceiraAsync(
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

    public async Task<ListaPaginada<ContaReceberResponseDto>> ObterContasReceberAsync(FinanceiroQueryParams queryParams)
    {
        var paginaAtual = queryParams.Pagina <= 0 ? 1 : queryParams.Pagina;
        var limite = queryParams.Limite <= 0 ? 20 : queryParams.Limite;
        limite = Math.Min(limite, 200);

        var resultado = await _financeiroRepository.ObterContasReceberPaginadasAsync(new FinanceiroQueryParams
        {
            Pagina = paginaAtual,
            Limite = limite,
            ClienteId = queryParams.ClienteId,
            Status = queryParams.Status,
            DataInicio = queryParams.DataInicio,
            DataFim = queryParams.DataFim,
            Busca = queryParams.Busca,
        });

        var itens = new List<ContaReceberResponseDto>();

        foreach (var conta in resultado.Itens)
        {
            var dto = conta.Adapt<ContaReceberResponseDto>();
            if (conta.ClienteId > 0)
            {
                var cliente = await _clienteRepository.ObterPorIdAsync(conta.ClienteId);
                dto.NomeCliente = cliente?.Nome;
            }

            itens.Add(dto);
        }

        return new ListaPaginada<ContaReceberResponseDto>(itens, resultado.TotalRegistros, paginaAtual, limite);
    }

    public async Task<IEnumerable<ContaReceberResponseDto>> ObterContasReceberPorClienteAsync(long clienteId)
    {
        var cliente = await _clienteRepository.ObterPorIdAsync(clienteId);
        if (cliente == null)
        {
            throw new NaoEncontradoException($"Cliente com ID '{clienteId}' não foi encontrado.");
        }

        var contas = await _financeiroRepository.ObterContasReceberPorClienteAsync(clienteId);
        var dtos = contas.Adapt<List<ContaReceberResponseDto>>();

        foreach (var dto in dtos)
        {
            dto.NomeCliente = cliente.Nome;
        }

        return dtos;
    }

    public async Task<ContaReceberResponseDto> RegistrarPagamentoContaReceberAsync(long id, RegistrarPagamentoContaReceberDto dto, long? usuarioId = null)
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

            await _clienteRepository.SubtrairSaldoDevedorAsync(conta.ClienteId, dto.ValorPago, transaction);

            await RegistrarMovimentacaoFinanceiraAsync(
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

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterContaReceberPorIdAsync(id);
    }

    public async Task<IEnumerable<MovimentacaoFinanceiraResponseDto>> ObterHistoricoContaReceberAsync(long contaId)
    {
        var conta = await _financeiroRepository.ObterContaReceberPorIdAsync(contaId);
        if (conta == null)
        {
            throw new NaoEncontradoException($"Conta a receber com ID '{contaId}' não foi encontrada.");
        }

        var historico = await _financeiroRepository.ObterHistoricoFinanceiroAsync((short)TipoContaFinanceira.ContaReceber, contaId);
        return historico.Adapt<IEnumerable<MovimentacaoFinanceiraResponseDto>>();
    }

    #endregion

    #region Contas a Pagar

    public async Task<ContaPagarResponseDto> CriarContaPagarAsync(CriarContaPagarDto dto, long? usuarioId = null)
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

            await RegistrarMovimentacaoFinanceiraAsync(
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

    public async Task<ListaPaginada<ContaPagarResponseDto>> ObterContasPagarAsync(FinanceiroQueryParams queryParams)
    {
        var paginaAtual = queryParams.Pagina <= 0 ? 1 : queryParams.Pagina;
        var limite = queryParams.Limite <= 0 ? 20 : queryParams.Limite;
        limite = Math.Min(limite, 200);

        var resultado = await _financeiroRepository.ObterContasPagarPaginadasAsync(new FinanceiroQueryParams
        {
            Pagina = paginaAtual,
            Limite = limite,
            FornecedorId = queryParams.FornecedorId,
            Status = queryParams.Status,
            DataInicio = queryParams.DataInicio,
            DataFim = queryParams.DataFim,
            Busca = queryParams.Busca,
        });

        var itens = new List<ContaPagarResponseDto>();

        foreach (var conta in resultado.Itens)
        {
            var dto = conta.Adapt<ContaPagarResponseDto>();
            dto.NomeFornecedor = conta.Fornecedor?.NomeFantasia;

            if (string.IsNullOrWhiteSpace(dto.NomeFornecedor) && conta.FornecedorId.HasValue)
            {
                var fornecedor = await _fornecedorRepository.ObterPorIdAsync(conta.FornecedorId.Value);
                dto.NomeFornecedor = fornecedor?.NomeFantasia;
            }

            itens.Add(dto);
        }

        return new ListaPaginada<ContaPagarResponseDto>(itens, resultado.TotalRegistros, paginaAtual, limite);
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

    public async Task<ContaPagarResponseDto> BaixarContaPagarAsync(long id, BaixarContaPagarDto dto, long? usuarioId = null)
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

            await RegistrarMovimentacaoFinanceiraAsync(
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

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterContaPagarPorIdAsync(id);
    }

    public async Task<IEnumerable<MovimentacaoFinanceiraResponseDto>> ObterHistoricoContaPagarAsync(long contaId)
    {
        var conta = await _financeiroRepository.ObterContaPagarPorIdAsync(contaId);
        if (conta == null)
        {
            throw new NaoEncontradoException($"Conta a pagar com ID '{contaId}' não foi encontrada.");
        }

        var historico = await _financeiroRepository.ObterHistoricoFinanceiroAsync((short)TipoContaFinanceira.ContaPagar, contaId);
        return historico.Adapt<IEnumerable<MovimentacaoFinanceiraResponseDto>>();
    }

    private async Task RegistrarMovimentacaoFinanceiraAsync(
        TipoContaFinanceira tipoConta,
        long contaId,
        TipoEventoFinanceiro tipoEvento,
        decimal valor,
        string? observacao,
        long? usuarioId,
        decimal? saldoAnterior,
        decimal? saldoPosterior,
        short? statusAnterior,
        short? statusPosterior,
        IDbTransaction? transaction = null)
    {
        await _financeiroRepository.RegistrarMovimentacaoFinanceiraAsync(new MovimentacaoFinanceira
        {
            TipoConta = (short)tipoConta,
            ContaId = contaId,
            TipoEvento = (short)tipoEvento,
            Valor = valor,
            Observacao = observacao,
            UsuarioId = usuarioId,
            SaldoAnterior = saldoAnterior,
            SaldoPosterior = saldoPosterior,
            StatusAnterior = statusAnterior,
            StatusPosterior = statusPosterior,
            DataHora = DateTime.UtcNow,
            Metadata = null
        }, transaction);
    }

    #endregion
}