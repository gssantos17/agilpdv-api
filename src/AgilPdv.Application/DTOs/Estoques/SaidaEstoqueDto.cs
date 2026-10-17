using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Estoques;

public class SaidaEstoqueDto
{
    public decimal Quantidade { get; set; }
    public TipoMovimentacaoEstoque Tipo { get; set; }
    public string? Observacao { get; set; }
}
