using AgilPdv.Domain.Entities;
namespace AgilPdv.Domain.QueryResults;

public class ProdutoListaResultado
{
    public IEnumerable<Produto> Itens { get; set; } = [];
    public int TotalRegistros { get; set; }
    public ProdutoResumo Resumo { get; set; } = new();
}
