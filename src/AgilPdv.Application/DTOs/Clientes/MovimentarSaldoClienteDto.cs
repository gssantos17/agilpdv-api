using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Clientes;

/// <summary>
/// DTO para registrar movimentações (débitos ou créditos) no saldo devedor do cliente.
/// </summary>
public class MovimentarSaldoClienteDto
{
    public decimal Valor { get; set; }
    public TipoMovimentacaoSaldo Tipo { get; set; }
    public string? Observacao { get; set; }
}