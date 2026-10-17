using System.ComponentModel.DataAnnotations;

namespace AgilPdv.Application.DTOs.ConfiguracaoEmpresa;

public sealed class AtualizarConfiguracaoEmpresaDto
{
    [Required, StringLength(80)]
    public string NomeAplicacao { get; set; } = "Ágil PDV";

    [StringLength(150)]
    public string RazaoSocial { get; set; } = string.Empty;

    [StringLength(150)]
    public string NomeFantasia { get; set; } = string.Empty;

    [StringLength(18)]
    public string Cnpj { get; set; } = string.Empty;

    [StringLength(20)]
    public string Telefone { get; set; } = string.Empty;

    [StringLength(150), EmailAddressOpcional]
    public string Email { get; set; } = string.Empty;

    [StringLength(9)]
    public string Cep { get; set; } = string.Empty;

    [StringLength(150)]
    public string Logradouro { get; set; } = string.Empty;

    [StringLength(20)]
    public string Numero { get; set; } = string.Empty;

    [StringLength(100)]
    public string Complemento { get; set; } = string.Empty;

    [StringLength(100)]
    public string Bairro { get; set; } = string.Empty;

    [StringLength(100)]
    public string Cidade { get; set; } = string.Empty;

    [StringLength(2)]
    public string Uf { get; set; } = string.Empty;

    [StringLength(160)]
    public string MensagemRodape { get; set; } = "Obrigado e volte sempre!";
}

public sealed class EmailAddressOpcionalAttribute : ValidationAttribute
{
    private static readonly EmailAddressAttribute ValidadorEmail = new();

    public EmailAddressOpcionalAttribute()
    {
        ErrorMessage = "O e-mail informado é inválido.";
    }

    public override bool IsValid(object? value) =>
        value is null ||
        value is string email &&
        (string.IsNullOrWhiteSpace(email) || ValidadorEmail.IsValid(email.Trim()));
}
