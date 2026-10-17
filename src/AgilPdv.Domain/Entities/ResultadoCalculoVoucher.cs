namespace AgilPdv.Domain.Entities;

public sealed record ResultadoCalculoVoucher(
    Voucher Voucher,
    decimal SubtotalElegivel,
    decimal ValorDesconto);
