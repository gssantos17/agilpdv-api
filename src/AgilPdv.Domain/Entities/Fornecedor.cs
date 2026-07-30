using System;
using System.Collections.Generic;

namespace AgilPdv.Domain.Entities;

public class Fornecedor
{
    public long Id { get; set; }
    public string NomeFantasia { get; set; } = string.Empty;
    public string RazaoSocial { get; set; } = string.Empty;
    public string? ContatoVendedor { get; set; }
    public string? Telefone { get; set; }
    public string Cnpj { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    // Propriedades de Navegação
    public ICollection<ContaPagar> ContasPagar { get; set; } = new List<ContaPagar>();
}