using System;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using Mapster;

namespace AgilPdv.Application.Services;

public class VendaService : IVendaService
{
    private readonly IVendaRepository _vendaRepository;
    private readonly IVendaDomainService _vendaDomainService;
    private readonly IProdutoRepository _produtoRepository;
    private readonly ICaixaRepository _caixaRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IEstoqueRepository _estoqueRepository;
    private readonly IFinanceiroRepository _financeiroRepository; // <--- INJETADO
    private readonly IDbConnectionFactory _connectionFactory;

    public VendaService(
        IVendaRepository vendaRepository,
        IVendaDomainService vendaDomainService,
        IProdutoRepository produtoRepository,
        ICaixaRepository caixaRepository,
        IClienteRepository clienteRepository,
        IEstoqueRepository estoqueRepository,
        IFinanceiroRepository financeiroRepository, // <--- INJETADO
        IDbConnectionFactory connectionFactory)
    {
        _vendaRepository = vendaRepository;
        _vendaDomainService = vendaDomainService;
        _produtoRepository = produtoRepository;
        _caixaRepository = caixaRepository;
        _clienteRepository = clienteRepository;
        _estoqueRepository = estoqueRepository;
        _financeiroRepository = financeiroRepository; // <--- INJETADO
        _connectionFactory = connectionFactory;
    }

    public async Task<VendaResponseDto> CriarAsync(CriarVendaDto dto)
    {
        // 1. Valida e converte o UsuarioId para long (não-nulo)
        long usuarioId = dto.UsuarioId ?? throw new RegraDeNegocioException("O ID do usuário é obrigatório.");

        // 2. Busca o caixa aberto utilizando o usuarioId já convertido (long)
        var caixa = await _caixaRepository.ObterAbertoPorUsuarioAsync(usuarioId);

        if (caixa is null)
        {
            throw new RegraDeNegocioException("Nenhum caixa aberto encontrado para o operador logado.");
        }

        Cliente? cliente = null;
        if (dto.ClienteId.HasValue)
        {
            cliente = await _clienteRepository.ObterPorIdAsync(dto.ClienteId.Value);
        }

        var produtoIds = dto.Itens.Select(i => i.ProdutoId).Distinct();
        var produtos = await _produtoRepository.ObterPorIdsAsync(produtoIds);
        var produtosDict = produtos.ToDictionary(p => p.Id);

        var venda = dto.Adapt<Venda>();

        // 3. Garante que os IDs corretos (obtidos do Token/Contexto) sejam vinculados à Venda
        venda.CaixaId = caixa.Id;
        venda.UsuarioId = usuarioId;

        venda.Pagamentos = dto.Pagamentos.Select(p => new PagamentoVenda
        {
            CodigoFormaPagamento = ((short)p.FormaPagamento).ToString("D2"),
            Valor = p.Valor
        }).ToList();

        foreach (var item in venda.Itens)
        {
            if (produtosDict.TryGetValue(item.ProdutoId, out var produto))
            {
                item.PrecoUnitario = produto.PrecoVenda;
                item.SubtotalItem = item.Quantidade * item.PrecoUnitario;
            }
        }

        venda.Subtotal = venda.Itens.Sum(i => i.SubtotalItem);
        venda.Total = venda.Subtotal - venda.Desconto;

        await _vendaDomainService.ValidarCriacaoVendaAsync(venda, caixa, produtosDict, cliente);

        using var connection = _connectionFactory.CreateConnection();
        if (connection.State != ConnectionState.Open)
            connection.Open();

        using var transaction = connection.BeginTransaction();

        try
        {
            venda.NumeroSequencial = await _vendaRepository.ObterProximoNumeroSequencialAsync(transaction);

            var vendaId = await _vendaRepository.CriarAsync(venda, transaction);
            venda.Id = vendaId;

            foreach (var item in venda.Itens) item.VendaId = vendaId;
            foreach (var pagto in venda.Pagamentos) pagto.VendaId = vendaId;

            await _vendaRepository.InserirItensAsync(venda.Itens, transaction);
            await _vendaRepository.InserirPagamentosAsync(venda.Pagamentos, transaction);

            // Subtrai estoque
            foreach (var item in venda.Itens)
            {
                var estoqueSubtraido = await _produtoRepository.SubtrairEstoqueAsync(item.ProdutoId, item.Quantidade, transaction);
                if (!estoqueSubtraido)
                {
                    throw new RegraDeNegocioException($"Não foi possível dar saída no estoque do produto ID {item.ProdutoId}.");
                }

                var movimentacao = new MovimentacaoEstoque
                {
                    ProdutoId = item.ProdutoId,
                    UsuarioId = usuarioId, // Corrigido: usa o 'usuarioId' do tipo long
                    Tipo = TipoMovimentacaoEstoque.SaidaPorVenda,
                    Quantidade = item.Quantidade,
                    Observacao = $"Venda nº {venda.NumeroSequencial}",
                    DataHora = DateTime.UtcNow
                };

                await _estoqueRepository.RegistrarMovimentacaoAsync(movimentacao, transaction);
            }

            // PROCESSAMENTO DE VENDA FIADO / CREDIÁRIO
            var codigoCrediario = ((short)FormaPagamento.Crediario).ToString("D2");

            var valorFiado = venda.Pagamentos
                .Where(p => p.CodigoFormaPagamento == codigoCrediario)
                .Sum(p => p.Valor);

            if (valorFiado > 0 && dto.ClienteId.HasValue)
            {
                // 1. Atualiza o saldo devedor na ficha do cliente
                await _clienteRepository.AdicionarSaldoDevedorAsync(dto.ClienteId.Value, valorFiado, transaction);

                // 2. Registra automaticamente o Título a Receber no Financeiro
                var contaReceber = new ContaReceber
                {
                    ClienteId = dto.ClienteId.Value,
                    VendaId = venda.Id,
                    Descricao = $"Venda Crediário nº {venda.NumeroSequencial}",
                    ValorTotal = valorFiado,
                    ValorPago = 0,
                    Status = StatusContaReceber.Pendente,
                    DataVencimento = DateTime.UtcNow.AddDays(30),
                    CriadoEm = DateTime.UtcNow
                };

                await _financeiroRepository.CriarContaReceberAsync(contaReceber, transaction);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return await ObterPorIdAsync(venda.Id);
    }

    public async Task<VendaResponseDto> ObterPorIdAsync(long id)
    {
        var venda = await _vendaRepository.ObterPorIdAsync(id);
        if (venda == null)
        {
            throw new NaoEncontradoException($"Venda com ID '{id}' não foi encontrada.");
        }

        var dto = venda.Adapt<VendaResponseDto>();

        if (venda.ClienteId.HasValue)
        {
            var cliente = await _clienteRepository.ObterPorIdAsync(venda.ClienteId.Value);
            dto.NomeCliente = cliente?.Nome;
        }

        foreach (var itemDto in dto.Itens)
        {
            var produto = await _produtoRepository.ObterPorIdAsync(itemDto.ProdutoId);
            itemDto.NomeProduto = produto?.Nome;
        }

        return dto;
    }

    public async Task<IEnumerable<VendaResponseDto>> ObterPorCaixaIdAsync(long caixaId)
    {
        var vendas = await _vendaRepository.ObterPorCaixaIdAsync(caixaId);
        var dtos = vendas.Adapt<IEnumerable<VendaResponseDto>>().ToList();

        foreach (var dto in dtos)
        {
            if (dto.ClienteId.HasValue)
            {
                var cliente = await _clienteRepository.ObterPorIdAsync(dto.ClienteId.Value);
                dto.NomeCliente = cliente?.Nome;
            }
        }

        return dtos;
    }

    public async Task CancelarAsync(long id, long usuarioId)
    {
        var venda = await _vendaRepository.ObterPorIdAsync(id);
        if (venda == null)
        {
            throw new NaoEncontradoException($"Venda com ID '{id}' não foi encontrada.");
        }

        _vendaDomainService.ValidarCancelamentoVenda(venda);

        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var cancelado = await _vendaRepository.CancelarAsync(id, transaction);
            if (!cancelado)
            {
                throw new RegraDeNegocioException($"Não foi possível cancelar a venda com ID '{id}'.");
            }

            foreach (var item in venda.Itens)
            {
                await _produtoRepository.AdicionarEstoqueAsync(item.ProdutoId, item.Quantidade, transaction: transaction);

                var movimentacao = new MovimentacaoEstoque
                {
                    ProdutoId = item.ProdutoId,
                    UsuarioId = usuarioId,
                    Tipo = TipoMovimentacaoEstoque.AjustePorSobraContagem,
                    Quantidade = item.Quantidade,
                    Observacao = $"Devolução de estoque referente ao cancelamento da Venda nº {venda.NumeroSequencial}",
                    DataHora = DateTime.UtcNow
                };

                await _estoqueRepository.RegistrarMovimentacaoAsync(movimentacao, transaction);
            }

            var codigoCrediario = ((short)FormaPagamento.Crediario).ToString("D2");

            var valorFiado = venda.Pagamentos
                .Where(p => p.CodigoFormaPagamento == codigoCrediario || p.FormaPagamento == FormaPagamento.Crediario)
                .Sum(p => p.Valor);

            if (valorFiado > 0 && venda.ClienteId.HasValue)
            {
                // Estorna o saldo devedor do cliente
                await _clienteRepository.SubtrairSaldoDevedorAsync(venda.ClienteId.Value, valorFiado, transaction);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}