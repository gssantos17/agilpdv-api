using System;

namespace AgilPdv.Application.DTOs.Financeiro;

public class CriarContaReceberDto
{
    public long ClienteId { get; set; }
    public long? VendaId { get; set; }
    public decimal ValorTotal { get; set; }
    public DateTime DataVencimento { get; set; }
}