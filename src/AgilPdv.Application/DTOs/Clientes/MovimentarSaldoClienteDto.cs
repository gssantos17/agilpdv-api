using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Clientes;

/// <summary>
/// DTO para registrar movimentações (débitos ou créditos) no saldo devedor do cliente.
/// </summary>
public record MovimentarSaldoClienteDto(
    decimal Valor,
    TipoMovimentacaoSaldo Tipo
);