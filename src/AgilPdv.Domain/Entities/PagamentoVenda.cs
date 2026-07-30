using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Entities;

/// <summary>
/// Representa a forma de pagamento e valor lançados para quitar uma venda.
/// </summary>
public class PagamentoVenda
{
    public long Id { get; set; }
    public long VendaId { get; set; }

    /// <summary>
    /// Código no formato string gravado no banco de dados (ex: "01", "17").
    /// </summary>
    public string CodigoFormaPagamento { get; set; } = string.Empty;

    public decimal Valor { get; set; }

    /// <summary>
    /// Mapeamento utilitário entre a string SEFAZ ("01", "03", "17") e o Enum do C#.
    /// </summary>
    public FormaPagamento FormaPagamento
    {
        get => int.TryParse(CodigoFormaPagamento, out var val) ? (FormaPagamento)val : FormaPagamento.Outros;
        set => CodigoFormaPagamento = ((short)value).ToString("D2");
    }
}