using System.ComponentModel;

namespace AgilPdv.Domain.Enums;

/// <summary>
/// Formas de pagamento padronizadas conforme a tabela de Meios de Pagamento da SEFAZ (tPag).
/// </summary>
public enum FormaPagamento : short
{
    [Description("01 - Dinheiro")]
    Dinheiro = 1,

    [Description("02 - Cheque")]
    Cheque = 2,

    [Description("03 - Cartão de Crédito")]
    CartaoCredito = 3,

    [Description("04 - Cartão de Débito")]
    CartaoDebito = 4,

    [Description("05 - Crédito Loja")]
    Crediario = 5,

    [Description("10 - Vale Alimentação")]
    ValeAlimentacao = 10,

    [Description("11 - Vale Refeição")]
    ValeRefeicao = 11,

    [Description("12 - Vale Presente")]
    ValePresente = 12,

    [Description("13 - Vale Combustível")]
    ValeCombustivel = 13,

    [Description("15 - Boleto Bancário")]
    BoletoBancario = 15,

    [Description("17 - Pagamento Instantâneo (PIX)")]
    Pix = 17,

    [Description("99 - Outros")]
    Outros = 99
}