namespace AgilPdv.Domain.QueryParams;

public class ClienteQueryParams : BaseQueryParam
{
    public string? Nome { get; set; }
    public string? CpfCnpj { get; set; }
    public string? Telefone { get; set; }
}
