using System.ComponentModel.DataAnnotations;

namespace AgilPdv.Application.DTOs.Fornecedores;

public class AtualizarFornecedorDto
{
    [Required(ErrorMessage = "O nome fantasia é obrigatório.")]
    [StringLength(150, ErrorMessage = "O nome fantasia não pode exceder 150 caracteres.")]
    public string NomeFantasia { get; set; } = string.Empty;

    [Required(ErrorMessage = "A razão social é obrigatória.")]
    [StringLength(150, ErrorMessage = "A razão social não pode exceder 150 caracteres.")]
    public string RazaoSocial { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "O contato do vendedor não pode exceder 100 caracteres.")]
    public string? ContatoVendedor { get; set; }

    [StringLength(20, ErrorMessage = "O telefone não pode exceder 20 caracteres.")]
    public string? Telefone { get; set; }

    [StringLength(14, MinimumLength = 14, ErrorMessage = "O CNPJ deve conter exatamente 14 dígitos.")]
    public string? Cnpj { get; set; }
}
