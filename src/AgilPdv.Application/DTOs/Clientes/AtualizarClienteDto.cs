namespace AgilPdv.Application.DTOs.Clientes;

public class AtualizarClienteDto
{
    public string Nome { get; set; } = string.Empty;
    public string? Apelido { get; set; }
    public string? Telefone { get; set; }
    public string? CpfCnpj { get; set; }
    public decimal LimiteCredito { get; set; }
}