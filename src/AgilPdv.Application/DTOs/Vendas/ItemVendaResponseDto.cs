namespace AgilPdv.Application.DTOs.Vendas;

public class ItemVendaResponseDto
{
    public long Id { get; set; }
    public long ProdutoId { get; set; }
    public string? NomeProduto { get; set; }
    public decimal Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal PrecoUnitarioOriginal { get; set; }
    public decimal? PercentualDescontoPromocional { get; set; }
    public decimal SubtotalItem { get; set; }
}
