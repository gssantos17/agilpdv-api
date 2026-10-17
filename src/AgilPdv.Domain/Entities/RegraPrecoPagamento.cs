using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Entities;

public sealed class RegraPrecoPagamento
{
    public long Id { get; set; }
    public FormaPagamento FormaPagamento { get; set; }
    public decimal PercentualAcrescimo { get; set; }
    public bool Ativo { get; set; } = true;
    public long? CriadoPorUsuarioId { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime? AtualizadoEm { get; set; }
}
