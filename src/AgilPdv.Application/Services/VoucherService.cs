using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vouchers;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Services;

public sealed class VoucherService : IVoucherService
{
    private readonly IVoucherRepository _voucherRepository;
    private readonly IProdutoRepository _produtoRepository;
    private readonly IVoucherDomainService _voucherDomainService;
    private readonly IConfiguracaoRegrasNegocioService _configuracaoRegrasNegocioService;

    public VoucherService(
        IVoucherRepository voucherRepository,
        IProdutoRepository produtoRepository,
        IVoucherDomainService voucherDomainService,
        IConfiguracaoRegrasNegocioService configuracaoRegrasNegocioService)
    {
        _voucherRepository = voucherRepository;
        _produtoRepository = produtoRepository;
        _voucherDomainService = voucherDomainService;
        _configuracaoRegrasNegocioService = configuracaoRegrasNegocioService;
    }

    public async Task<IReadOnlyList<VoucherResponseDto>> ObterTodosAsync() =>
        (await _voucherRepository.ObterTodosAsync()).Select(Mapear).ToList();

    public async Task<VoucherResponseDto> ObterPorIdAsync(long id)
    {
        var voucher = await _voucherRepository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Voucher com ID '{id}' não foi encontrado.");
        return Mapear(voucher);
    }

    public async Task<VoucherResponseDto> CriarAsync(CriarVoucherDto dto, long usuarioId)
    {
        var voucher = new Voucher
        {
            Codigo = dto.Codigo,
            CategoriaId = dto.CategoriaId,
            Percentual = dto.Percentual,
            Ativo = true,
            ValidoDe = dto.ValidoDe,
            ValidoAte = dto.ValidoAte,
            LimiteUsos = dto.LimiteUsos,
            FormasPagamento = dto.FormasPagamento.Select(forma => (int)forma).Distinct().ToArray(),
            CriadoPorUsuarioId = usuarioId,
            CriadoEm = DateTime.UtcNow
        };

        await _voucherDomainService.ValidarConfiguracaoAsync(voucher);
        _voucherDomainService.ValidarPercentualMaximo(voucher, (await _configuracaoRegrasNegocioService.ObterConfiguracaoAsync()).PercentualMaximoVoucher);
        voucher.Id = await _voucherRepository.CriarAsync(voucher);
        return await ObterPorIdAsync(voucher.Id);
    }

    public async Task AtualizarAsync(long id, AtualizarVoucherDto dto)
    {
        var voucher = await _voucherRepository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Voucher com ID '{id}' não foi encontrado.");

        voucher.Codigo = dto.Codigo;
        voucher.CategoriaId = dto.CategoriaId;
        voucher.Percentual = dto.Percentual;
        voucher.Ativo = dto.Ativo;
        voucher.ValidoDe = dto.ValidoDe;
        voucher.ValidoAte = dto.ValidoAte;
        voucher.LimiteUsos = dto.LimiteUsos;
        voucher.FormasPagamento = dto.FormasPagamento.Select(forma => (int)forma).Distinct().ToArray();
        voucher.AtualizadoEm = DateTime.UtcNow;

        await _voucherDomainService.ValidarConfiguracaoAsync(voucher, id);
        _voucherDomainService.ValidarPercentualMaximo(voucher, (await _configuracaoRegrasNegocioService.ObterConfiguracaoAsync()).PercentualMaximoVoucher);
        await _voucherDomainService.ValidarLimiteUsosAsync(id, voucher.LimiteUsos);
        await _voucherRepository.AtualizarAsync(voucher);
    }

    public async Task<VoucherAplicacaoResponseDto> ValidarAsync(ValidarVoucherDto dto)
    {
        var itens = dto.Itens.Select(item => new ItemVoucher(item.ProdutoId, item.Quantidade)).ToList();
        _voucherDomainService.ValidarItens(itens);

        var produtos = (await _produtoRepository.ObterPorIdsParaVendaAsync(itens.Select(item => item.ProdutoId).Distinct()))
            .ToDictionary(produto => produto.Id);

        var voucher = await _voucherDomainService.ObterVoucherValidoAsync(dto.Codigo);
        _voucherDomainService.ValidarPercentualMaximo(voucher, (await _configuracaoRegrasNegocioService.ObterConfiguracaoAsync()).PercentualMaximoVoucher);
        return MapearAplicacao(_voucherDomainService.CalcularAplicacao(voucher, itens, produtos));
    }

    public async Task<VoucherAplicacaoResponseDto> PrepararAplicacaoAsync(
        string codigo,
        IEnumerable<ItemVenda> itens,
        IDictionary<long, Produto> produtos,
        IEnumerable<FormaPagamento> formasPagamento,
        IDbTransaction transaction)
    {
        var itensVoucher = itens.Select(item => new ItemVoucher(item.ProdutoId, item.Quantidade)).ToList();
        _voucherDomainService.ValidarItens(itensVoucher);
        var voucher = await _voucherDomainService.ObterVoucherValidoAsync(codigo, transaction);
        _voucherDomainService.ValidarPercentualMaximo(voucher, (await _configuracaoRegrasNegocioService.ObterConfiguracaoAsync()).PercentualMaximoVoucher);
        _voucherDomainService.ValidarFormasPagamento(voucher, formasPagamento);
        return MapearAplicacao(_voucherDomainService.CalcularAplicacao(voucher, itensVoucher, produtos));
    }

    public Task RegistrarUsoAsync(
        VoucherAplicacaoResponseDto aplicacao,
        long vendaId,
        long usuarioId,
        IDbTransaction transaction) =>
        _voucherRepository.RegistrarUsoAsync(
            aplicacao.VoucherId,
            vendaId,
            aplicacao.Codigo,
            aplicacao.CategoriaId,
            aplicacao.CategoriaDescricao,
            aplicacao.Percentual,
            aplicacao.SubtotalElegivel,
            aplicacao.ValorDesconto,
            usuarioId,
            transaction);

    private static VoucherAplicacaoResponseDto MapearAplicacao(ResultadoCalculoVoucher resultado) => new()
    {
        VoucherId = resultado.Voucher.Id,
        Codigo = resultado.Voucher.Codigo,
        CategoriaId = resultado.Voucher.CategoriaId,
        CategoriaDescricao = resultado.Voucher.CategoriaDescricao ?? "Todas as categorias",
        Percentual = resultado.Voucher.Percentual,
        SubtotalElegivel = resultado.SubtotalElegivel,
        ValorDesconto = resultado.ValorDesconto,
        FormasPagamento = resultado.Voucher.FormasPagamento.Select(forma => (FormaPagamento)forma).ToList()
    };

    private static VoucherResponseDto Mapear(Voucher voucher) => new()
    {
        Id = voucher.Id,
        Codigo = voucher.Codigo,
        CategoriaId = voucher.CategoriaId,
        CategoriaDescricao = voucher.CategoriaDescricao ?? "Todas as categorias",
        Percentual = voucher.Percentual,
        Ativo = voucher.Ativo,
        ValidoDe = voucher.ValidoDe,
        ValidoAte = voucher.ValidoAte,
        LimiteUsos = voucher.LimiteUsos,
        QuantidadeUsos = voucher.QuantidadeUsos,
        FormasPagamento = voucher.FormasPagamento.Select(value => (FormaPagamento)value).ToList(),
        CriadoEm = voucher.CriadoEm
    };
}
