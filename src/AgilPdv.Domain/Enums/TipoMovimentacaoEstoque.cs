namespace AgilPdv.Domain.Enums;

/// <summary>
/// Tipos de movimentação física do estoque.
/// </summary>
public enum TipoMovimentacaoEstoque : short
{
    SaidaPorVenda = 1,
    EntradaPorCompra = 2,
    AjustePorPerdaAvaria = 3,
    AjustePorSobraContagem = 4
}