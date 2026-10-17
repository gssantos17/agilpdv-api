using System;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Entities;

public class Caixa
{
    public long Id { get; set; }
    public long UsuarioId { get; set; }
    public DateTime DataAbertura { get; set; }
    public DateTime? DataFechamento { get; set; }
    public decimal ValorAbertura { get; set; }
    public decimal? ValorFechamentoCalculado { get; set; }
    public decimal? ValorFechamentoInformado { get; set; }
    public decimal? Diferenca { get; set; }
    public StatusCaixa Status { get; set; }
}
