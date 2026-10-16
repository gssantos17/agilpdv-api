namespace AgilPdv.Domain.Entities;

using System;

public class MovimentacaoFinanceira
{
    public long Id { get; set; }
    public short TipoConta { get; set; }
    public long ContaId { get; set; }
    public short TipoEvento { get; set; }
    public decimal Valor { get; set; }
    public string? Observacao { get; set; }
    public long? UsuarioId { get; set; }
    public decimal? SaldoAnterior { get; set; }
    public decimal? SaldoPosterior { get; set; }
    public short? StatusAnterior { get; set; }
    public short? StatusPosterior { get; set; }
    public DateTime DataHora { get; set; } = DateTime.UtcNow;
    public string? Metadata { get; set; }
}
