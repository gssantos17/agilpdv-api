namespace AgilPdv.Application.DTOs.Produtos;

public class ProdutoPdvDto
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? CodigoBarras { get; set; }
    public decimal PrecoVenda { get; set; }
    public string UnidadeMedida { get; set; } = "UN";
    public decimal EstoqueAtual { get; set; }
}