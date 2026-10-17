namespace AgilPdv.Domain.Entities;

public class Produto
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? CodigoBarras { get; set; }
    public long CategoriaId { get; set; }
    public decimal PrecoCusto { get; set; }
    public decimal PrecoVenda { get; set; }
    public decimal? PrecoVendaOriginal { get; set; }
    public decimal? PercentualDescontoPromocional { get; set; }
    public string UnidadeMedida { get; set; } = "UN";
    public decimal EstoqueAtual { get; set; }
    public decimal EstoqueMinimo { get; set; }
    public string? Ncm { get; set; }
    public string? Cest { get; set; }
    public string? CfopPadrao { get; set; }
    public string? Origem { get; set; }
    public string? CategoriaDescricao { get; set; }
    public bool Ativo { get; set; } = true;
}
