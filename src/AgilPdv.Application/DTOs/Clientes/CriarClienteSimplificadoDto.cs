namespace AgilPdv.Application.DTOs.Clientes;

public class CriarClienteSimplificadoDto
{
    public string Nome { get; set; } = string.Empty;
    public string? Apelido { get; set; }
    public decimal LimiteCredito { get; set; }
}
