using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Entities;




public class PagamentoVenda
{
    public long Id { get; set; }
    public long VendaId { get; set; }




    public string CodigoFormaPagamento { get; set; } = string.Empty;

    public decimal Valor { get; set; }

    public decimal ValorBase { get; set; }
    public decimal PercentualAcrescimo { get; set; }
    public decimal ValorAcrescimo { get; set; }




    public FormaPagamento FormaPagamento
    {
        get => int.TryParse(CodigoFormaPagamento, out var val) ? (FormaPagamento)val : FormaPagamento.Outros;
        set => CodigoFormaPagamento = ((short)value).ToString("D2");
    }
}
