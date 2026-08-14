using System;
using System.Collections.Generic;
using System.Data;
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
    private readonly IFinanceiroRepository _financeiroRepository;
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly IImpressaoService _impressaoService;

    public VendaService(
        IVendaRepository vendaRepository,
        IVendaDomainService vendaDomainService,
        IProdutoRepository produtoRepository,
        ICaixaRepository caixaRepository,
        IClienteRepository clienteRepository,
        IEstoqueRepository estoqueRepository,
        IFinanceiroRepository financeiroRepository,
        IDbConnectionFactory connectionFactory,
        IImpressaoService impressaoService)
    {
        _vendaRepository = vendaRepository;
        _vendaDomainService = vendaDomainService;
        _produtoRepository = produtoRepository;
        _caixaRepository = caixaRepository;
        _clienteRepository = clienteRepository;
        _estoqueRepository = estoqueRepository;
        _financeiroRepository = financeiroRepository;
        _connectionFactory = connectionFactory;
        _impressaoService = impressaoService;
    }

    public async Task<VendaResponseDto> CriarAsync(CriarVendaDto dto)
    {
        long usuarioId = dto.UsuarioId ?? throw new RegraDeNegocioException("O ID do usuário é obrigatório.");

        var caixa = await _caixaRepository.ObterAbertoPorUsuarioAsync(usuarioId)
            ?? throw new RegraDeNegocioException("Nenhum caixa aberto encontrado para o operador logado.");

        Cliente? cliente = null;
        if (dto.ClienteId.HasValue)
        {
            cliente = await _clienteRepository.ObterPorIdAsync(dto.ClienteId.Value);
        }

        var produtoIds = dto.Itens.Select(i => i.ProdutoId).Distinct();
        var produtos = await _produtoRepository.ObterPorIdsAsync(produtoIds);
        var produtosDict = produtos.ToDictionary(p => p.Id);

        var venda = dto.Adapt<Venda>();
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

            // Processamento do Estoque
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
                    UsuarioId = usuarioId,
                    Tipo = TipoMovimentacaoEstoque.SaidaPorVenda,
                    Quantidade = item.Quantidade,
                    Observacao = $"Venda nº {venda.NumeroSequencial}",
                    DataHora = DateTime.UtcNow
                };

                await _estoqueRepository.RegistrarMovimentacaoAsync(movimentacao, transaction);
            }

            // Processamento de Crediário/Fiado
            var codigoCrediario = ((short)FormaPagamento.Crediario).ToString("D2");
            var valorFiado = venda.Pagamentos
                .Where(p => p.CodigoFormaPagamento == codigoCrediario)
                .Sum(p => p.Valor);

            if (valorFiado > 0 && dto.ClienteId.HasValue)
            {
                // 1. Atualiza o saldo devedor na ficha do cliente
                await _clienteRepository.AdicionarSaldoDevedorAsync(dto.ClienteId.Value, valorFiado, transaction);

                // 2. Registra o Título a Receber no Financeiro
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
        var venda = await _vendaRepository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Venda com ID '{id}' não foi encontrada.");

        var dto = venda.Adapt<VendaResponseDto>();

        if (venda.ClienteId.HasValue)
        {
            var cliente = await _clienteRepository.ObterPorIdAsync(venda.ClienteId.Value);
            dto.NomeCliente = cliente?.Nome;
        }

        // Otimização: Busca os nomes de todos os produtos envolvidos em uma única chamada
        var produtoIds = dto.Itens.Select(i => i.ProdutoId).Distinct();
        var produtos = await _produtoRepository.ObterPorIdsAsync(produtoIds);
        var produtosDict = produtos.ToDictionary(p => p.Id, p => p.Nome);

        foreach (var itemDto in dto.Itens)
        {
            if (produtosDict.TryGetValue(itemDto.ProdutoId, out var nomeProduto))
            {
                itemDto.NomeProduto = nomeProduto;
            }
        }

        return dto;
    }

    public async Task<IEnumerable<VendaResponseDto>> ObterPorCaixaIdAsync(long caixaId)
    {
        var vendas = await _vendaRepository.ObterPorCaixaIdAsync(caixaId);
        if (!vendas.Any()) return Enumerable.Empty<VendaResponseDto>();

        var dtos = vendas.Adapt<List<VendaResponseDto>>();

        // Otimização Lote 1: Resolver nomes dos clientes sem N+1
        var clienteIds = dtos.Where(v => v.ClienteId.HasValue).Select(v => v.ClienteId!.Value).Distinct();
        if (clienteIds.Any())
        {
            var clientes = await _clienteRepository.ObterPorIdsAsync(clienteIds);
            var clientesDict = clientes.ToDictionary(c => c.Id, c => c.Nome);

            foreach (var dto in dtos.Where(v => v.ClienteId.HasValue))
            {
                if (clientesDict.TryGetValue(dto.ClienteId!.Value, out var nomeCliente))
                {
                    dto.NomeCliente = nomeCliente;
                }
            }
        }

        // Otimização Lote 2: Resolver nomes dos produtos dos itens sem N+1
        var produtoIds = dtos.SelectMany(v => v.Itens).Select(i => i.ProdutoId).Distinct();
        if (produtoIds.Any())
        {
            var produtos = await _produtoRepository.ObterPorIdsAsync(produtoIds);
            var produtosDict = produtos.ToDictionary(p => p.Id, p => p.Nome);

            foreach (var itemDto in dtos.SelectMany(v => v.Itens))
            {
                if (produtosDict.TryGetValue(itemDto.ProdutoId, out var nomeProduto))
                {
                    itemDto.NomeProduto = nomeProduto;
                }
            }
        }

        return dtos;
    }

    public async Task CancelarAsync(long id, long usuarioId)
    {
        var venda = await _vendaRepository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Venda com ID '{id}' não foi encontrada.");

        _vendaDomainService.ValidarCancelamentoVenda(venda);

        using var connection = _connectionFactory.CreateConnection();
        if (connection.State != ConnectionState.Open)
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
                    Tipo = TipoMovimentacaoEstoque.EntradaPorCancelamentoVenda, // Idealmente criar 'EntradaPorCancelamentoVenda' no Enum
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
                // 1. Estorna o saldo devedor na ficha do cliente
                await _clienteRepository.SubtrairSaldoDevedorAsync(venda.ClienteId.Value, valorFiado, transaction);

                // 2. Cancela/Inativa as contas a receber (Títulos) vinculadas a esta venda
                await _financeiroRepository.CancelarContasReceberPorVendaIdAsync(venda.Id, transaction);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task ImprimirComprovanteAsync(long id, string impressoraPathOuIp)
    {
        var vendaDto = await ObterPorIdAsync(id);

        _impressaoService.ImprimirComprovanteVenda(vendaDto, impressoraPathOuIp);
    }

    public async Task<byte[]> GerarBytesComprovanteAsync(long id)
    {
        // 1. Busca a venda com todos os dados preenchidos
        var vendaDto = await ObterPorIdAsync(id);

        // 2. Chama o serviço de infraestrutura apenas para gerar os bytes
        return _impressaoService.GerarBytesComprovanteVenda(vendaDto);
    }
}