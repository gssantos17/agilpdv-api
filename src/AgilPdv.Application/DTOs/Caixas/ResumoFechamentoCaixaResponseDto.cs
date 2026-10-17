using System;
using System.Collections.Generic;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Caixas;

public class ResumoFechamentoCaixaResponseDto
{
    public long CaixaId { get; set; }
    public long UsuarioId { get; set; }
    public string NomeUsuario { get; set; } = string.Empty;
    public StatusCaixa Status { get; set; }
    public DateTime DataAbertura { get; set; }
    public DateTime? DataFechamento { get; set; }
    public decimal ValorAbertura { get; set; }
    public long QuantidadeVendas { get; set; }
    public long QuantidadeVendasConcluidas { get; set; }
    public long QuantidadeVendasCanceladas { get; set; }
    public decimal TotalVendas { get; set; }
    public long QuantidadePagamentos { get; set; }
    public decimal TotalPagamentos { get; set; }
    public long QuantidadeMovimentacoes { get; set; }
    public decimal TotalSangrias { get; set; }
    public decimal TotalSuprimentos { get; set; }
    public decimal TotalRecebimentosFiado { get; set; }
    public decimal TotalPagamentosDespesa { get; set; }
    public decimal ValorCalculado { get; set; }
    public List<VendaFechamentoCaixaResponseDto> Vendas { get; set; } = [];
    public List<MovimentacaoFechamentoCaixaResponseDto> Movimentacoes { get; set; } = [];
}

public class VendaFechamentoCaixaResponseDto
{
    public long Id { get; set; }
    public long CaixaId { get; set; }
    public long NumeroSequencial { get; set; }
    public long UsuarioId { get; set; }
    public long? ClienteId { get; set; }
    public string? EnderecoEntrega { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Desconto { get; set; }
    public decimal Total { get; set; }
    public StatusVenda Status { get; set; }
    public DateTime DataHora { get; set; }
    public List<PagamentoFechamentoCaixaResponseDto> Pagamentos { get; set; } = [];
}

public class PagamentoFechamentoCaixaResponseDto
{
    public long Id { get; set; }
    public long VendaId { get; set; }
    public string CodigoFormaPagamento { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}

public class MovimentacaoFechamentoCaixaResponseDto
{
    public long Id { get; set; }
    public long CaixaId { get; set; }
    public long UsuarioId { get; set; }
    public long? ClienteId { get; set; }
    public TipoMovimentacaoCaixa Tipo { get; set; }
    public decimal Valor { get; set; }
    public string FormaPagamento { get; set; } = string.Empty;
    public string? Observacao { get; set; }
    public DateTime DataHora { get; set; }
}
