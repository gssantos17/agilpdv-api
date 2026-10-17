using System;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Entities;

public class MovimentacaoCaixa
{
    public long Id { get; set; }
    public long CaixaId { get; set; }
    public long UsuarioId { get; set; }
    public long? ClienteId { get; set; }
    public TipoMovimentacaoCaixa Tipo { get; set; }
    public decimal Valor { get; set; }
    public FormaPagamento FormaPagamento { get; set; }
    public string? Observacao { get; set; }
    public DateTime DataHora { get; set; }
}
