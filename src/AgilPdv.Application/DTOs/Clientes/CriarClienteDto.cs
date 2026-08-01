namespace AgilPdv.Application.DTOs.Clientes;

public class CriarClienteDto
{
    public string Nome { get; set; } = string.Empty;
    public string? Apelido { get; set; }
    public string? Telefone { get; set; }
    public string? CpfCnpj { get; set; }
    public decimal LimiteCredito { get; set; }
    public decimal SaldoDevedor { get; set; }
}