namespace AgilPdv.Application.DTOs.Clientes;

/// <summary>
/// DTO para atualizar o limite de crédito aprovado para o cliente.
/// </summary>
public record AtualizarLimiteCreditoDto(
    decimal NovoLimite
);