using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Estoques;

public class EntradaEstoqueDto
{
    public decimal Quantidade { get; set; }
    public TipoMovimentacaoEstoque Tipo { get; set; }
    public decimal? NovoPrecoCusto { get; set; }
    public decimal? NovoPrecoVenda { get; set; }
    public string? Observacao { get; set; }
}
