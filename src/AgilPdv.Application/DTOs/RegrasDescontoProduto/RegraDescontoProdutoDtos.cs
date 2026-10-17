namespace AgilPdv.Application.DTOs.RegrasDescontoProduto;

public sealed class SalvarRegraDescontoProdutoDto
{
    public string Nome { get; set; } = string.Empty;
    public decimal PercentualDesconto { get; set; }
    public bool Ativo { get; set; } = true;
    public List<long> ProdutoIds { get; set; } = new();
}

public sealed class RegraDescontoProdutoResponseDto
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal PercentualDesconto { get; set; }
    public bool Ativo { get; set; }
    public IReadOnlyList<long> ProdutoIds { get; set; } = Array.Empty<long>();
    public IReadOnlyList<string> ProdutosNomes { get; set; } = Array.Empty<string>();
    public DateTime CriadoEm { get; set; }
    public DateTime? AtualizadoEm { get; set; }
}
