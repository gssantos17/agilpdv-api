namespace AgilPdv.Domain.Entities;

/// <summary>
/// Representa um produto/item pertencente a uma venda.
/// </summary>
public class ItemVenda
{
    public long Id { get; set; }
    public long VendaId { get; set; }
    public long ProdutoId { get; set; }
    public decimal Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal SubtotalItem { get; set; }
}