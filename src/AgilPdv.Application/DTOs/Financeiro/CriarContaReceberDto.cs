using System;

namespace AgilPdv.Application.DTOs.Financeiro;

public class CriarContaReceberDto
{
    public long ClienteId { get; set; }
    public long? VendaId { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public decimal ValorTotal { get; set; }
    public DateTime DataVencimento { get; set; }
}
