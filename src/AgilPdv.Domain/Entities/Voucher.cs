namespace AgilPdv.Domain.Entities;

public sealed class Voucher
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public long? CategoriaId { get; set; }
    public string? CategoriaDescricao { get; set; }
    public decimal Percentual { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime? ValidoDe { get; set; }
    public DateTime? ValidoAte { get; set; }
    public int? LimiteUsos { get; set; }
    public int[] FormasPagamento { get; set; } = Array.Empty<int>();
    public int QuantidadeUsos { get; set; }
    public long? CriadoPorUsuarioId { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime? AtualizadoEm { get; set; }
}
