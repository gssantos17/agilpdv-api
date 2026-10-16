using System;

namespace AgilPdv.Domain.QueryParams;

public class FinanceiroQueryParams : BaseQueryParam
{
    public long? ClienteId { get; set; }
    public long? FornecedorId { get; set; }
    public short? Status { get; set; }
    public DateTime? DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
    public string? Busca { get; set; }
}
