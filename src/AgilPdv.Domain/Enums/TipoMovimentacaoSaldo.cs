namespace AgilPdv.Application.DTOs.Clientes;

/// <summary>
/// Define o tipo da movimentação financeira no saldo devedor do cliente.
/// </summary>
public enum TipoMovimentacaoSaldo
{
    /// <summary>
    /// Incrementa o saldo devedor (Ex: Nova compra fiado / Débito).
    /// </summary>
    Debito = 1,

    /// <summary>
    /// Subtrai/Abate do saldo devedor (Ex: Pagamento / Quitação / Crédito).
    /// </summary>
    Credito = 2
}