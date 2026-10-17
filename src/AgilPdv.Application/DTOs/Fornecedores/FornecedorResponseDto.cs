using System;

namespace AgilPdv.Application.DTOs.Fornecedores;

public class FornecedorResponseDto
{
    public long Id { get; set; }
    public string NomeFantasia { get; set; } = string.Empty;
    public string RazaoSocial { get; set; } = string.Empty;
    public string? ContatoVendedor { get; set; }
    public string? Telefone { get; set; }
    public string? Cnpj { get; set; }
    public DateTime CriadoEm { get; set; }
}
