namespace AgilPdv.Domain.Entities;

using System;
using AgilPdv.Domain.Enums;

public class ContaPagar
{
    public long Id { get; set; }


    public long? FornecedorId { get; set; }
    public long? CaixaId { get; set; }


    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public StatusContaPagar Status { get; set; } = StatusContaPagar.Pendente;
    public OrigemPagamento? OrigemPagamento { get; set; }


    public DateTime DataVencimento { get; set; }
    public DateTime? DataPagamento { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;


    public Fornecedor? Fornecedor { get; set; }
    public Caixa? Caixa { get; set; }
}
