using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Clientes;




public class MovimentarSaldoClienteDto
{
    public decimal Valor { get; set; }
    public TipoMovimentacaoSaldo Tipo { get; set; }
    public string? Observacao { get; set; }
}
