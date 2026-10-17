namespace AgilPdv.Application.DTOs.ConfiguracaoRegrasNegocio;

public sealed record ConfiguracaoRegrasNegocioDto(
    int DiasVencimentoCrediario,
    bool BloquearCrediarioComAtraso,
    int DiasAvisoVencimento,
    bool AlertarEstoqueMinimo,
    decimal TaxaEntregaPadrao,
    decimal PercentualMaximoVoucher,
    DateTime? AtualizadoEm);

public sealed class AtualizarConfiguracaoRegrasNegocioDto
{
    public int DiasVencimentoCrediario { get; set; }
    public bool BloquearCrediarioComAtraso { get; set; }
    public int DiasAvisoVencimento { get; set; }
    public bool AlertarEstoqueMinimo { get; set; }
    public decimal TaxaEntregaPadrao { get; set; }
    public decimal PercentualMaximoVoucher { get; set; }
}
