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
    private readonly IDbConnectionFactory _connectionFactory;

    public VendaService(
        IVendaRepository vendaRepository,
        IVendaDomainService vendaDomainService,
        IProdutoRepository produtoRepository,
        ICaixaRepository caixaRepository,
        IClienteRepository clienteRepository,
        IEstoqueRepository estoqueRepository,
        IDbConnectionFactory connectionFactory)
    {
        _vendaRepository = vendaRepository;
        _vendaDomainService = vendaDomainService;
        _produtoRepository = produtoRepository;
        _caixaRepository = caixaRepository;
        _clienteRepository = clienteRepository;
        _estoqueRepository = estoqueRepository;
        _connectionFactory = connectionFactory;
    }

    public async Task<VendaResponseDto> CriarAsync(CriarVendaDto dto)
    {
        var caixa = await _caixaRepository.ObterPorIdAsync(dto.CaixaId);

        Cliente? cliente = null;
        if (dto.ClienteId.HasValue)
        {
            cliente = await _clienteRepository.ObterPorIdAsync(dto.ClienteId.Value);
        }

        var produtoIds = dto.Itens.Select(i => i.ProdutoId).Distinct();
        var produtos = await _produtoRepository.ObterPorIdsAsync(produtoIds);
        var produtosDict = produtos.ToDictionary(p => p.Id);

        var venda = dto.Adapt<Venda>();

        // 1. Mapeamento dos pagamentos no padrão 2 dígitos da SEFAZ
        venda.Pagamentos = dto.Pagamentos.Select(p => new PagamentoVenda
        {
            CodigoFormaPagamento = ((short)p.FormaPagamento).ToString("D2"),
            Valor = p.Valor
        }).ToList();

        // 2. REGRA DE SEGURANÇA: Preço unitário e subtotais derivados exclusivamente do banco de dados
        foreach (var item in venda.Itens)
        {
            if (produtosDict.TryGetValue(item.ProdutoId, out var produto))
            {
                item.PrecoUnitario = produto.PrecoVenda; 
                item.SubtotalItem = item.Quantidade * item.PrecoUnitario;
            }
        }

        // 3. Recalcula os totais do cabeçalho da venda com os valores oficiais do banco
        venda.Subtotal = venda.Itens.Sum(i => i.SubtotalItem);
        venda.Total = venda.Subtotal - venda.Desconto;

        // 4. Validação de regras de negócio de domínio (estoque, status do caixa, pagamentos)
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
                    UsuarioId = dto.UsuarioId,
                    Tipo = TipoMovimentacaoEstoque.SaidaPorVenda,
                    Quantidade = item.Quantidade,
                    Observacao = $"Venda nº {venda.NumeroSequencial}",
                    DataHora = DateTime.UtcNow
                };

                await _estoqueRepository.RegistrarMovimentacaoAsync(movimentacao, transaction);
            }

            var codigoCrediario = ((short)FormaPagamento.Crediario).ToString("D2");

            var valorFiado = venda.Pagamentos
                .Where(p => p.CodigoFormaPagamento == codigoCrediario)
                .Sum(p => p.Valor);

            if (valorFiado > 0 && dto.ClienteId.HasValue)
            {
                await _clienteRepository.AdicionarSaldoDevedorAsync(dto.ClienteId.Value, valorFiado, transaction);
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

        // Preenche o nome do cliente caso exista
        if (venda.ClienteId.HasValue)
        {
            var cliente = await _clienteRepository.ObterPorIdAsync(venda.ClienteId.Value);
            dto.NomeCliente = cliente?.Nome;
        }

        // Preenche o nome dos produtos nos itens da resposta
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

            // Devolve os itens ao estoque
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

            // Se houve Crediário/Fiado, estorna o saldo devedor do cliente
            var valorFiado = venda.Pagamentos
                .Where(p => p.FormaPagamento == FormaPagamento.Crediario)
                .Sum(p => p.Valor);

            if (valorFiado > 0 && venda.ClienteId.HasValue)
            {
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