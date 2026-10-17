using System;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Entities;

public class MovimentacaoEstoque
{
    public long Id { get; set; }
    public long ProdutoId { get; set; }
    public long UsuarioId { get; set; }
    public TipoMovimentacaoEstoque Tipo { get; set; }
    public decimal Quantidade { get; set; }
    public decimal? NovoPrecoCusto { get; set; }
    public decimal? NovoPrecoVenda { get; set; }
    public string? Observacao { get; set; }
    public DateTime DataHora { get; set; }
}
