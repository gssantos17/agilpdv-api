using AgilPdv.Domain.Enums;
using System;

namespace AgilPdv.Application.DTOs.Estoques;

public class MovimentacaoEstoqueResponseDto
{
    public long Id { get; set; }
    public long ProdutoId { get; set; }
    public long UsuarioId { get; set; }
    public string? NomeUsuario { get; set; }           
    public TipoMovimentacaoEstoque Tipo { get; set; }
    public string TipoDescricao => Tipo.ToString();    
    public decimal Quantidade { get; set; }
    public string? Observacao { get; set; }
    public DateTime DataHora { get; set; }
}