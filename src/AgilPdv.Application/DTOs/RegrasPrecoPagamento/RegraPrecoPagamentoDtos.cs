using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.RegrasPrecoPagamento;

public class CriarRegraPrecoPagamentoDto
{
    public FormaPagamento FormaPagamento { get; set; }
    public decimal PercentualAcrescimo { get; set; }
}

public sealed class AtualizarRegraPrecoPagamentoDto : CriarRegraPrecoPagamentoDto
{
    public bool Ativo { get; set; }
}

public sealed class RegraPrecoPagamentoResponseDto
{
    public long Id { get; set; }
    public FormaPagamento FormaPagamento { get; set; }
    public decimal PercentualAcrescimo { get; set; }
    public bool Ativo { get; set; }
    public long? CriadoPorUsuarioId { get; set; }
    public System.DateTime CriadoEm { get; set; }
    public System.DateTime? AtualizadoEm { get; set; }
}
