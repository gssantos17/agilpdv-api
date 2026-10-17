using AgilPdv.Domain.Enums;
namespace AgilPdv.Application.DTOs.Produtos;

public class ProdutoPdvDto
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? CodigoBarras { get; set; }
    public long CategoriaId { get; set; }
    public decimal PrecoVenda { get; set; }
    public decimal? PrecoVendaOriginal { get; set; }
    public decimal? PercentualDescontoPromocional { get; set; }
    public UnidadeMedida UnidadeMedida { get; set; } = UnidadeMedida.UN;
    public decimal EstoqueAtual { get; set; }
}
