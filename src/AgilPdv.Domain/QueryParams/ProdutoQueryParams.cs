namespace AgilPdv.Domain.QueryParams;

public class ProdutoQueryParams : BaseQueryParam
{
    public string? Nome { get; set; }
    public long? CategoriaId { get; set; }
    public bool? Ativo { get; set; }
}
