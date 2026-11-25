namespace AgilPdv.Domain.Helpers;

public static class CalculosVendaHelper
{
    public static decimal CalcularSubtotalItem(decimal quantidade, decimal precoUnitario)
    {
        return decimal.Round(
            quantidade * precoUnitario,
            2,
            MidpointRounding.ToEven);
    }
}
