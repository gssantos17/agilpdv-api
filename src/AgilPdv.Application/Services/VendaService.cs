using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.DTOs.Vouchers;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Helpers;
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
    private readonly IComprovanteVendaPdfService _comprovanteVendaPdfService;
    private readonly IConfiguracaoEmpresaService _configuracaoEmpresaService;
    private readonly IVoucherService _voucherService;
    private readonly IRegraPrecoPagamentoService _regraPrecoPagamentoService;
    private readonly IConfiguracaoRegrasNegocioService _configuracaoRegrasNegocioService;

    public VendaService(
        IVendaRepository vendaRepository,
        IVendaDomainService vendaDomainService,
        IProdutoRepository produtoRepository,
        ICaixaRepository caixaRepository,
        IClienteRepository clienteRepository,
        IEstoqueRepository estoqueRepository,
        IFinanceiroRepository financeiroRepository,
        IDbConnectionFactory connectionFactory,

        IImpressaoService impressaoService,
        IComprovanteVendaPdfService comprovanteVendaPdfService,
        IConfiguracaoEmpresaService configuracaoEmpresaService,
        IVoucherService voucherService,
        IRegraPrecoPagamentoService regraPrecoPagamentoService,
        IConfiguracaoRegrasNegocioService configuracaoRegrasNegocioService)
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
        _comprovanteVendaPdfService =
            comprovanteVendaPdfService;
        _configuracaoEmpresaService = configuracaoEmpresaService;
        _voucherService = voucherService;
        _regraPrecoPagamentoService = regraPrecoPagamentoService;
        _configuracaoRegrasNegocioService = configuracaoRegrasNegocioService;
    }

    public async Task<VendaResponseDto> CriarAsync(
        CriarVendaDto dto)
    {
        long usuarioId =
            dto.UsuarioId
            ?? throw new RegraDeNegocioException(
                "O ID do usuário é obrigatório.");

        var caixa =
            await _caixaRepository.ObterAbertoPorUsuarioAsync(
                usuarioId)
            ?? throw new RegraDeNegocioException(
                "Nenhum caixa aberto encontrado para o operador logado.");

        Cliente? cliente = null;

        if (dto.ClienteId.HasValue)
        {
            cliente =
                await _clienteRepository.ObterPorIdAsync(
                    dto.ClienteId.Value);
        }

        var regrasNegocio = await _configuracaoRegrasNegocioService.ObterConfiguracaoAsync();

        var produtoIds =
            dto.Itens
                .Select(i => i.ProdutoId)
                .Distinct();

        var produtos =
            await _produtoRepository.ObterPorIdsParaVendaAsync(
                produtoIds);

        var produtosDict =
            produtos.ToDictionary(p => p.Id);

        var venda =
            dto.Adapt<Venda>();

        venda.EnderecoEntrega =
            string.IsNullOrWhiteSpace(dto.EnderecoEntrega)
                ? null
                : dto.EnderecoEntrega.Trim();

        venda.CaixaId = caixa.Id;
        venda.UsuarioId = usuarioId;

        venda.Pagamentos =
            dto.Pagamentos
                .Select(p => new PagamentoVenda
                {
                    CodigoFormaPagamento =
                        ((short)p.FormaPagamento)
                        .ToString("D2"),
                    Valor = p.Valor
                })
                .ToList();

        foreach (var item in venda.Itens)
        {
            if (produtosDict.TryGetValue(
                    item.ProdutoId,
                    out var produto))
            {
                item.PrecoUnitario =
                    produto.PrecoVenda;

                item.PrecoUnitarioOriginal = produto.PrecoVendaOriginal ?? produto.PrecoVenda;
                item.PercentualDescontoPromocional = produto.PercentualDescontoPromocional;

                item.SubtotalItem = CalculosVendaHelper.CalcularSubtotalItem(
                    item.Quantidade,
                    item.PrecoUnitario);
            }
        }

        venda.Subtotal =
            venda.Itens.Sum(
                i => i.SubtotalItem);

        // O desconto é sempre calculado no servidor a partir do voucher.
        venda.Desconto = 0;
        venda.Total = venda.Subtotal;

        using var connection =
            _connectionFactory.CriarConexao();

        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }

        using var transaction =
            connection.BeginTransaction();

        try
        {
            VoucherAplicacaoResponseDto? aplicacaoVoucher = null;
            if (!string.IsNullOrWhiteSpace(dto.VoucherCodigo))
            {
                aplicacaoVoucher = await _voucherService.PrepararAplicacaoAsync(
                    dto.VoucherCodigo,
                    venda.Itens,
                    produtosDict,
                    venda.Pagamentos.Select(pagamento => pagamento.FormaPagamento),
                    transaction);
                venda.Desconto = aplicacaoVoucher.ValorDesconto;
                venda.VoucherCodigo = aplicacaoVoucher.Codigo;
                venda.VoucherPercentual = aplicacaoVoucher.Percentual;
                venda.VoucherCategoriaDescricao = aplicacaoVoucher.CategoriaDescricao;
            }

            var totalBase = decimal.Round(venda.Subtotal - venda.Desconto, 2, MidpointRounding.AwayFromZero);
            var pagamentosBase = decimal.Round(venda.Pagamentos.Sum(pagamento => pagamento.Valor), 2, MidpointRounding.AwayFromZero);
            if (pagamentosBase != totalBase)
                throw new RegraDeNegocioException($"A soma dos pagamentos informados (R$ {pagamentosBase:F2}) não corresponde ao valor dos produtos após o desconto (R$ {totalBase:F2}).");

            venda.Acrescimo = await _regraPrecoPagamentoService.AplicarAcrescimosAsync(venda.Pagamentos);
            venda.Total = totalBase + venda.Acrescimo;
            await _vendaDomainService.ValidarCriacaoVendaAsync(
                venda,
                caixa,
                produtosDict,
                cliente);

            venda.NumeroSequencial =
                await _vendaRepository
                    .ObterProximoNumeroSequencialAsync(
                        transaction);

            var vendaId =
                await _vendaRepository
                    .CriarAsync(
                        venda,
                        transaction);

            venda.Id = vendaId;

            foreach (var item in venda.Itens)
            {
                item.VendaId = vendaId;
            }

            foreach (var pagto in venda.Pagamentos)
            {
                pagto.VendaId = vendaId;
            }

            await _vendaRepository
                .InserirItensAsync(
                    venda.Itens,
                    transaction);

            await _vendaRepository
                .InserirPagamentosAsync(
                    venda.Pagamentos,
                    transaction);

            foreach (var item in venda.Itens)
            {
                var estoqueSubtraido =
                    await _produtoRepository
                        .SubtrairEstoqueAsync(
                            item.ProdutoId,
                            item.Quantidade,
                            transaction);

                if (!estoqueSubtraido)
                {
                    throw new RegraDeNegocioException(
                        $"Não foi possível dar saída no estoque do produto ID {item.ProdutoId}.");
                }

                var movimentacao =
                    new MovimentacaoEstoque
                    {
                        ProdutoId =
                            item.ProdutoId,
                        UsuarioId =
                            usuarioId,
                        Tipo =
                            TipoMovimentacaoEstoque
                                .SaidaPorVenda,
                        Quantidade =
                            item.Quantidade,
                        Observacao =
                            $"Venda nº {venda.NumeroSequencial}",
                        DataHora =
                            DateTime.UtcNow
                    };

                await _estoqueRepository
                    .RegistrarMovimentacaoAsync(
                        movimentacao,
                        transaction);
            }

            var codigoCrediario =
                ((short)FormaPagamento.Crediario)
                .ToString("D2");

            var valorFiado =
                venda.Pagamentos
                    .Where(p =>
                        p.CodigoFormaPagamento ==
                        codigoCrediario)
                    .Sum(p => p.Valor);

            if (valorFiado > 0 &&
                dto.ClienteId.HasValue)
            {
                if (regrasNegocio.BloquearCrediarioComAtraso &&
                    await _financeiroRepository.ClientePossuiContaVencidaEmAbertoAsync(dto.ClienteId.Value, transaction))
                    throw new RegraDeNegocioException("O cliente possui parcelas vencidas em aberto. Regularize o crediário antes de realizar nova venda nessa modalidade.");

                var saldoAtualizado = await _clienteRepository
                    .AdicionarSaldoDevedorAsync(
                        dto.ClienteId.Value,
                        valorFiado,
                        transaction);

                if (!saldoAtualizado)
                {
                    throw new RegraDeNegocioException(
                        "O limite de crédito do cliente foi excedido ou o cliente não está disponível.");
                }

                var contaReceber =
                    new ContaReceber
                    {
                        ClienteId =
                            dto.ClienteId.Value,
                        VendaId =
                            venda.Id,
                        Descricao =
                            $"Venda Crediário nº {venda.NumeroSequencial}",
                        ValorTotal =
                            valorFiado,
                        ValorPago = 0,
                        Status =
                            StatusContaReceber.Pendente,
                        DataVencimento =
                            DateTime.UtcNow.AddDays(regrasNegocio.DiasVencimentoCrediario),
                        CriadoEm =
                            DateTime.UtcNow
                    };

                await _financeiroRepository
                    .CriarContaReceberAsync(
                        contaReceber,
                        transaction);
            }

            if (aplicacaoVoucher is not null)
            {
                await _voucherService.RegistrarUsoAsync(
                    aplicacaoVoucher,
                    venda.Id,
                    usuarioId,
                    transaction);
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

    public async Task<VendaResponseDto> ObterPorIdAsync(
        long id)
    {
        var venda =
            await _vendaRepository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException(
                $"Venda com ID '{id}' não foi encontrada.");

        var dto =
            venda.Adapt<VendaResponseDto>();

        if (venda.ClienteId.HasValue)
        {
            var cliente =
                await _clienteRepository
                    .ObterPorIdAsync(
                        venda.ClienteId.Value);

            dto.NomeCliente =
                cliente?.Nome;
        }

        var produtoIds =
            dto.Itens
                .Select(i => i.ProdutoId)
                .Distinct();

        var produtos =
            await _produtoRepository
                .ObterPorIdsAsync(
                    produtoIds);

        var produtosDict =
            produtos.ToDictionary(
                p => p.Id,
                p => p.Nome);

        foreach (var itemDto in dto.Itens)
        {
            if (produtosDict.TryGetValue(
                    itemDto.ProdutoId,
                    out var nomeProduto))
            {
                itemDto.NomeProduto =
                    nomeProduto;
            }
        }

        return dto;
    }

    public async Task<IEnumerable<VendaResponseDto>>
        ObterPorCaixaIdAsync(long caixaId)
    {
        var vendas =
            await _vendaRepository
                .ObterPorCaixaIdAsync(
                    caixaId);

        if (!vendas.Any())
        {
            return Enumerable.Empty<VendaResponseDto>();
        }

        var dtos =
            vendas.Adapt<List<VendaResponseDto>>();

        var clienteIds =
            dtos
                .Where(v => v.ClienteId.HasValue)
                .Select(v => v.ClienteId!.Value)
                .Distinct();

        if (clienteIds.Any())
        {
            var clientes =
                await _clienteRepository
                    .ObterPorIdsAsync(
                        clienteIds);

            var clientesDict =
                clientes.ToDictionary(
                    c => c.Id,
                    c => c.Nome);

            foreach (var dto in
                     dtos.Where(v =>
                         v.ClienteId.HasValue))
            {
                if (clientesDict.TryGetValue(
                        dto.ClienteId!.Value,
                        out var nomeCliente))
                {
                    dto.NomeCliente =
                        nomeCliente;
                }
            }
        }

        var produtoIds =
            dtos
                .SelectMany(v => v.Itens)
                .Select(i => i.ProdutoId)
                .Distinct();

        if (produtoIds.Any())
        {
            var produtos =
                await _produtoRepository
                    .ObterPorIdsAsync(
                        produtoIds);

            var produtosDict =
                produtos.ToDictionary(
                    p => p.Id,
                    p => p.Nome);

            foreach (var itemDto in
                     dtos.SelectMany(v =>
                         v.Itens))
            {
                if (produtosDict.TryGetValue(
                        itemDto.ProdutoId,
                        out var nomeProduto))
                {
                    itemDto.NomeProduto =
                        nomeProduto;
                }
            }
        }

        return dtos;
    }

    public async Task CancelarAsync(
        long id,
        long usuarioId)
    {
        var venda =
            await _vendaRepository
                .ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException(
                $"Venda com ID '{id}' não foi encontrada.");

        using var connection =
            _connectionFactory.CriarConexao();

        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }

        using var transaction =
            connection.BeginTransaction();

        try
        {
            var contasReceber = (await _financeiroRepository
                .ObterContasReceberPorVendaIdAsync(venda.Id, transaction)).ToList();

            _vendaDomainService.ValidarCancelamentoVenda(venda, contasReceber);

            var cancelado =
                await _vendaRepository
                    .CancelarAsync(
                        id,
                        transaction);

            if (!cancelado)
            {
                throw new RegraDeNegocioException(
                    $"Não foi possível cancelar a venda com ID '{id}'.");
            }

            foreach (var item in venda.Itens)
            {
                await _produtoRepository
                    .AdicionarEstoqueAsync(
                        item.ProdutoId,
                        item.Quantidade,
                        transaction: transaction);

                var movimentacao =
                    new MovimentacaoEstoque
                    {
                        ProdutoId =
                            item.ProdutoId,
                        UsuarioId =
                            usuarioId,
                        Tipo =
                            TipoMovimentacaoEstoque
                                .EntradaPorCancelamentoVenda,
                        Quantidade =
                            item.Quantidade,
                        Observacao =
                            $"Devolução de estoque referente ao cancelamento da Venda nº {venda.NumeroSequencial}",
                        DataHora =
                            DateTime.UtcNow
                    };

                await _estoqueRepository
                    .RegistrarMovimentacaoAsync(
                        movimentacao,
                        transaction);
            }

            var codigoCrediario =
                ((short)FormaPagamento.Crediario)
                .ToString("D2");

            var valorFiado =
                venda.Pagamentos
                    .Where(p =>
                        p.CodigoFormaPagamento ==
                            codigoCrediario ||
                        p.FormaPagamento ==
                            FormaPagamento.Crediario)
                    .Sum(p => p.Valor);

            if (valorFiado > 0 &&
                venda.ClienteId.HasValue)
            {
                var saldoCrediarioAberto = contasReceber
                    .Where(conta => conta.Status is StatusContaReceber.Pendente or StatusContaReceber.Parcial)
                    .Sum(conta => Math.Max(0m, conta.ValorTotal - conta.ValorPago));

                if (contasReceber.Count == 0)
                    saldoCrediarioAberto = valorFiado;

                if (saldoCrediarioAberto > 0)
                {
                    await _clienteRepository
                        .SubtrairSaldoDevedorAsync(
                            venda.ClienteId.Value,
                            saldoCrediarioAberto,
                            transaction);
                }

                await _financeiroRepository
                    .CancelarContasReceberPorVendaIdAsync(
                        venda.Id,
                        transaction);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task ImprimirComprovanteAsync(
        long id,
        string impressoraPathOuIp)
    {
        var vendaDto =
            await ObterPorIdAsync(id);
        var configuracao = await _configuracaoEmpresaService.ObterAsync();

        _impressaoService
            .ImprimirComprovanteVenda(
                vendaDto,
                configuracao,
                impressoraPathOuIp);
    }

    public async Task<byte[]> GerarComprovantePdfAsync(
        long id)
    {
        var vendaDto =
            await ObterPorIdAsync(id);
        var configuracao = await _configuracaoEmpresaService.ObterAsync();

        return _comprovanteVendaPdfService
            .Gerar(vendaDto, configuracao);
    }
}
