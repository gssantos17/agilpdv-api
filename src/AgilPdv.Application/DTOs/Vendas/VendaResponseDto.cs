using System;
using System.Collections.Generic;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Vendas;

public class VendaResponseDto
{
    public long Id { get; set; }
    public long NumeroSequencial { get; set; }
    public long CaixaId { get; set; }
    public long UsuarioId { get; set; }
    public long? ClienteId { get; set; }
    public string? NomeCliente { get; set; }
    public string? EnderecoEntrega { get; set; }
    public string? VoucherCodigo { get; set; }
    public decimal? VoucherPercentual { get; set; }
    public string? VoucherCategoriaDescricao { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Desconto { get; set; }
    public decimal Acrescimo { get; set; }
    public decimal Total { get; set; }
    public StatusVenda Status { get; set; }
    public DateTime DataHora { get; set; }

    public List<ItemVendaResponseDto> Itens { get; set; } = new();
    public List<PagamentoVendaResponseDto> Pagamentos { get; set; } = new();
}
