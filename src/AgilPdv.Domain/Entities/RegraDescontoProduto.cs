namespace AgilPdv.Domain.Entities;

public sealed class RegraDescontoProduto
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal PercentualDesconto { get; set; }
    public bool Ativo { get; set; } = true;
    public long CriadoPorUsuarioId { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime? AtualizadoEm { get; set; }
    public IReadOnlyList<long> ProdutoIds { get; set; } = Array.Empty<long>();
    public IReadOnlyList<string> ProdutosNomes { get; set; } = Array.Empty<string>();
}
