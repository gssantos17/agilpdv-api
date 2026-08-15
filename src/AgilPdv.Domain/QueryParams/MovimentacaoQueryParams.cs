namespace AgilPdv.Domain.QueryParams;

using System;

public class MovimentacaoQueryParams : BaseQueryParam
{
    public long? UsuarioId { get; set; }
    public long? ClienteId { get; set; }
    public short? Tipo { get; set; }
    public DateTime? DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
}
