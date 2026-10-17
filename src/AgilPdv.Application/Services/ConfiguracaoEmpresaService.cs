using System.Threading.Tasks;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Services;

public sealed class ConfiguracaoEmpresaService : IConfiguracaoEmpresaService
{
    private readonly IConfiguracaoEmpresaRepository _repository;

    public ConfiguracaoEmpresaService(IConfiguracaoEmpresaRepository repository)
    {
        _repository = repository;
    }

    public async Task<ConfiguracaoEmpresaDto> ObterAsync() =>
        Mapear(await _repository.ObterAsync());

    public async Task<ConfiguracaoEmpresaDto> AtualizarAsync(
        AtualizarConfiguracaoEmpresaDto dto)
    {
        var atual = await _repository.ObterAsync();
        atual.NomeAplicacao = Normalizar(dto.NomeAplicacao);
        atual.RazaoSocial = Normalizar(dto.RazaoSocial);
        atual.NomeFantasia = Normalizar(dto.NomeFantasia);
        atual.Cnpj = Normalizar(dto.Cnpj);
        atual.Telefone = Normalizar(dto.Telefone);
        atual.Email = Normalizar(dto.Email);
        atual.Cep = Normalizar(dto.Cep);
        atual.Logradouro = Normalizar(dto.Logradouro);
        atual.Numero = Normalizar(dto.Numero);
        atual.Complemento = Normalizar(dto.Complemento);
        atual.Bairro = Normalizar(dto.Bairro);
        atual.Cidade = Normalizar(dto.Cidade);
        atual.Uf = Normalizar(dto.Uf).ToUpperInvariant();
        atual.MensagemRodape = Normalizar(dto.MensagemRodape);

        await _repository.AtualizarDadosAsync(atual);
        return await ObterAsync();
    }

    public async Task<ConfiguracaoEmpresaDto> AtualizarLogoAsync(string? logoUrl)
    {
        await _repository.AtualizarLogoAsync(logoUrl);
        return await ObterAsync();
    }

    private static ConfiguracaoEmpresaDto Mapear(ConfiguracaoEmpresa configuracao) =>
        new(
            configuracao.NomeAplicacao,
            configuracao.RazaoSocial,
            configuracao.NomeFantasia,
            configuracao.Cnpj,
            configuracao.Telefone,
            configuracao.Email,
            configuracao.Cep,
            configuracao.Logradouro,
            configuracao.Numero,
            configuracao.Complemento,
            configuracao.Bairro,
            configuracao.Cidade,
            configuracao.Uf,
            configuracao.MensagemRodape,
            configuracao.LogoUrl,
            configuracao.AtualizadoEm);

    private static string Normalizar(string? valor) => valor?.Trim() ?? string.Empty;
}
