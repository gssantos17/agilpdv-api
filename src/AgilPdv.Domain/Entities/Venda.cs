using System;
using System.Collections.Generic;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Entities;




public class Venda
{
    public long Id { get; set; }
    public long NumeroSequencial { get; set; }
    public long CaixaId { get; set; }
    public long UsuarioId { get; set; }
    public long? ClienteId { get; set; }
    public string? EnderecoEntrega { get; set; }
    public string? VoucherCodigo { get; set; }
    public decimal? VoucherPercentual { get; set; }
    public string? VoucherCategoriaDescricao { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Desconto { get; set; }
    public decimal Acrescimo { get; set; }
    public decimal Total { get; set; }
    public StatusVenda Status { get; set; } = StatusVenda.Concluida;
    public DateTime DataHora { get; set; } = DateTime.UtcNow;


    public ICollection<ItemVenda> Itens { get; set; } = new List<ItemVenda>();
    public ICollection<PagamentoVenda> Pagamentos { get; set; } = new List<PagamentoVenda>();
}
