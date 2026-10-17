namespace AgilPdv.Domain.QueryParams;

public class BaseQueryParam
{
    public int Pagina { get; set; } = 1;
    public int Limite { get; set; } = 20;
    public string? OrdenarPor { get; set; }
    public bool Ascendente { get; set; } = true;
}
