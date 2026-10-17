using System;
using System.Collections.Generic;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Vouchers;

public class CriarVoucherDto
{
    public string Codigo { get; set; } = string.Empty;
    public long? CategoriaId { get; set; }
    public decimal Percentual { get; set; }
    public DateTime? ValidoDe { get; set; }
    public DateTime? ValidoAte { get; set; }
    public int? LimiteUsos { get; set; }
    public List<FormaPagamento> FormasPagamento { get; set; } = new();
}

public sealed class AtualizarVoucherDto : CriarVoucherDto
{
    public bool Ativo { get; set; }
}

public sealed class VoucherResponseDto
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public long? CategoriaId { get; set; }
    public string? CategoriaDescricao { get; set; }
    public decimal Percentual { get; set; }
    public bool Ativo { get; set; }
    public DateTime? ValidoDe { get; set; }
    public DateTime? ValidoAte { get; set; }
    public int? LimiteUsos { get; set; }
    public int QuantidadeUsos { get; set; }
    public List<FormaPagamento> FormasPagamento { get; set; } = new();
    public DateTime CriadoEm { get; set; }
}

public sealed class ItemValidacaoVoucherDto
{
    public long ProdutoId { get; set; }
    public decimal Quantidade { get; set; }
}

public sealed class ValidarVoucherDto
{
    public string Codigo { get; set; } = string.Empty;
    public List<ItemValidacaoVoucherDto> Itens { get; set; } = new();
}

public sealed class VoucherAplicacaoResponseDto
{
    public long VoucherId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public long? CategoriaId { get; set; }
    public string CategoriaDescricao { get; set; } = string.Empty;
    public decimal Percentual { get; set; }
    public decimal SubtotalElegivel { get; set; }
    public decimal ValorDesconto { get; set; }
    public List<FormaPagamento> FormasPagamento { get; set; } = new();
}
