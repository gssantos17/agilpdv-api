namespace AgilPdv.Domain.Enums;




public enum TipoMovimentacaoEstoque : short
{
    SaidaPorVenda = 1,
    EntradaPorCompra = 2,
    AjustePorPerdaAvaria = 3,
    EntradaPorCancelamentoVenda = 4,
    AjusteManualEntrada = 5,
    AjusteManualSaida = 6
}
