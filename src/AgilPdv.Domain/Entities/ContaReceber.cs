namespace AgilPdv.Domain.Entities;

using System;
using AgilPdv.Domain.Enums;

public class ContaReceber
{
    public long Id { get; set; }


    public long ClienteId { get; set; }
    public long? VendaId { get; set; }


    public string Descricao { get; set; } = string.Empty;


    public decimal ValorTotal { get; set; }
    public decimal ValorPago { get; set; } = 0.00m;
    public StatusContaReceber Status { get; set; } = StatusContaReceber.Pendente;


    public DateTime DataVencimento { get; set; }
    public DateTime? DataQuitacao { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;


    public Cliente? Cliente { get; set; }
    public Venda? Venda { get; set; }
}
