namespace AgilPdv.Application.DTOs.Vendas;

public class CriarItemVendaDto
{
    public long ProdutoId { get; set; }
    public decimal Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
}