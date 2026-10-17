namespace AgilPdv.Application.DTOs.ConfiguracaoEmpresa;

public sealed record ConfiguracaoEmpresaDto(
    string NomeAplicacao,
    string RazaoSocial,
    string NomeFantasia,
    string Cnpj,
    string Telefone,
    string Email,
    string Cep,
    string Logradouro,
    string Numero,
    string Complemento,
    string Bairro,
    string Cidade,
    string Uf,
    string MensagemRodape,
    string? LogoUrl,
    DateTime? AtualizadoEm);
