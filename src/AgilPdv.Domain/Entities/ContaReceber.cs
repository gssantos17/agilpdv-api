namespace AgilPdv.Domain.Entities;

using AgilPdv.Domain.Enums;
using System;

public class ContaReceber
{
    public long Id { get; set; }

    // Chaves Estrangeiras (FK)
    public long ClienteId { get; set; }
    public long? VendaId { get; set; } 

    // Detalhes e Descrição
    public string Descricao { get; set; } = string.Empty;

    // Valores e Status
    public decimal ValorTotal { get; set; }
    public decimal ValorPago { get; set; } = 0.00m;
    public StatusContaReceber Status { get; set; } = StatusContaReceber.Pendente;

    // Datas
    public DateTime DataVencimento { get; set; }
    public DateTime? DataQuitacao { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    // Propriedades de Navegação
    public Cliente? Cliente { get; set; }
    public Venda? Venda { get; set; }
}