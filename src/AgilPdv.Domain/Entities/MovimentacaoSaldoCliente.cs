using System;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Entities;

public class MovimentacaoSaldoCliente
{
    public long Id { get; set; }
    public long ClienteId { get; set; }
    public long UsuarioId { get; set; }
    public TipoMovimentacaoSaldo Tipo { get; set; }
    public decimal Valor { get; set; }
    public string? Observacao { get; set; }
    public decimal SaldoAnterior { get; set; }
    public decimal SaldoPosterior { get; set; }
    public DateTime DataHora { get; set; } = DateTime.UtcNow;
}
