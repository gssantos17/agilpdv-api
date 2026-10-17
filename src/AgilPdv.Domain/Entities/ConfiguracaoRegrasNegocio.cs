namespace AgilPdv.Domain.Entities;

public sealed class ConfiguracaoRegrasNegocio
{
    public int DiasVencimentoCrediario { get; set; } = 30;
    public bool BloquearCrediarioComAtraso { get; set; }
    public int DiasAvisoVencimento { get; set; } = 3;
    public bool AlertarEstoqueMinimo { get; set; } = true;
    public decimal TaxaEntregaPadrao { get; set; }
    public decimal PercentualMaximoVoucher { get; set; } = 100;
    public DateTime? AtualizadoEm { get; set; }
}
