namespace AgilPdv.Domain.Entities;

using AgilPdv.Domain.Enums;
using System;

public class ContaPagar
{
	public long Id { get; set; }

	// Chaves Estrangeiras Opcionais (FK)
	public long? FornecedorId { get; set; }
	public long? CaixaId { get; set; }

	// Dados da Conta
	public string Descricao { get; set; } = string.Empty;
	public decimal Valor { get; set; }
	public StatusContaPagar Status { get; set; } = StatusContaPagar.Pendente;
	public OrigemPagamento? OrigemPagamento { get; set; }

	// Datas
	public DateTime DataVencimento { get; set; }
	public DateTime? DataPagamento { get; set; }
	public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

	// Propriedades de Navegação
	public Fornecedor? Fornecedor { get; set; }
	public Caixa? Caixa { get; set; }
}