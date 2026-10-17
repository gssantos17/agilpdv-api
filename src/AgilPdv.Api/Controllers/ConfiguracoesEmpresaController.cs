using System;
using System.IO;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Errors;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

[Authorize(Roles = "Administrador")]
[Route("api/v1/configuracoes/empresa")]
public sealed class ConfiguracoesEmpresaController : ApiController
{
    private const long TamanhoMaximoLogo = 2 * 1024 * 1024;
    private readonly IConfiguracaoEmpresaService _service;
    private readonly IWebHostEnvironment _environment;

    public ConfiguracoesEmpresaController(
        IConfiguracaoEmpresaService service,
        IWebHostEnvironment environment)
    {
        _service = service;
        _environment = environment;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ConfiguracaoEmpresaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Obter()
    {
        var configuracao = await _service.ObterAsync();
        return TratarResultado(Result.Success(configuracao));
    }

    [AllowAnonymous]
    [HttpGet("publica")]
    [ProducesResponseType(typeof(ApiResponse<ConfiguracaoEmpresaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterPublica()
    {
        var configuracao = await _service.ObterAsync();
        return TratarResultado(Result.Success(configuracao));
    }

    [AllowAnonymous]
    [HttpGet("logo/{nomeArquivo}")]
    public IActionResult ObterLogo(string nomeArquivo)
    {
        var extensao = Path.GetExtension(nomeArquivo).ToLowerInvariant();
        var contentType = extensao switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => null
        };
        if (contentType is null || Path.GetFileName(nomeArquivo) != nomeArquivo)
        {
            return NotFound();
        }

        var caminho = Path.Combine(
            _environment.ContentRootPath,
            "wwwroot",
            "assets",
            "empresa",
            nomeArquivo);
        return System.IO.File.Exists(caminho)
            ? PhysicalFile(caminho, contentType)
            : NotFound();
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<ConfiguracaoEmpresaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Atualizar(
        [FromBody] AtualizarConfiguracaoEmpresaDto dto)
    {
        var configuracao = await _service.AtualizarAsync(dto);
        return TratarResultado(Result.Success(configuracao));
    }

    [HttpPost("logo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TamanhoMaximoLogo)]
    [ProducesResponseType(typeof(ApiResponse<ConfiguracaoEmpresaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AtualizarLogo(IFormFile arquivo)
    {
        if (arquivo.Length is <= 0 or > TamanhoMaximoLogo)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "LOGO_TAMANHO_INVALIDO",
                "A logo deve ter até 2 MB.",
                HttpContext.TraceIdentifier));
        }

        var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
        if (extensao is not (".png" or ".jpg" or ".jpeg" or ".webp"))
        {
            return ErroFormatoLogo();
        }

        await using var buffer = new MemoryStream();
        await arquivo.CopyToAsync(buffer);
        var conteudo = buffer.ToArray();
        if (!AssinaturaValida(conteudo, extensao))
        {
            return ErroFormatoLogo();
        }

        var configuracaoAtual = await _service.ObterAsync();
        var logoAnterior = configuracaoAtual.LogoUrl;
        var diretorio = Path.Combine(
            _environment.ContentRootPath,
            "wwwroot",
            "assets",
            "empresa");
        Directory.CreateDirectory(diretorio);

        var nomeArquivo = $"{Guid.NewGuid():N}{extensao}";
        var caminhoArquivo = Path.Combine(diretorio, nomeArquivo);
        ConfiguracaoEmpresaDto configuracao;
        try
        {
            await System.IO.File.WriteAllBytesAsync(caminhoArquivo, conteudo);
            configuracao = await _service.AtualizarLogoAsync(
                $"/api/v1/configuracoes/empresa/logo/{nomeArquivo}");
        }
        catch
        {
            System.IO.File.Delete(caminhoArquivo);
            throw;
        }

        ExcluirLogoAnterior(logoAnterior, diretorio);
        return TratarResultado(Result.Success(configuracao));
    }

    [HttpDelete("logo")]
    [ProducesResponseType(typeof(ApiResponse<ConfiguracaoEmpresaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoverLogo()
    {
        var configuracaoAtual = await _service.ObterAsync();
        var configuracao = await _service.AtualizarLogoAsync(null);
        ExcluirLogoAnterior(
            configuracaoAtual.LogoUrl,
            Path.Combine(_environment.ContentRootPath, "wwwroot", "assets", "empresa"));
        return TratarResultado(Result.Success(configuracao));
    }

    private IActionResult ErroFormatoLogo() =>
        BadRequest(new ApiErrorResponse(
            StatusCodes.Status400BadRequest,
            "LOGO_FORMATO_INVALIDO",
            "Envie uma imagem PNG, JPEG ou WEBP válida.",
            HttpContext.TraceIdentifier));

    private static bool AssinaturaValida(byte[] conteudo, string extensao) =>
        extensao switch
        {
            ".png" => conteudo.Length >= 8
                && conteudo[0] == 0x89
                && conteudo[1] == 0x50
                && conteudo[2] == 0x4E
                && conteudo[3] == 0x47,
            ".jpg" or ".jpeg" => conteudo.Length >= 3
                && conteudo[0] == 0xFF
                && conteudo[1] == 0xD8
                && conteudo[2] == 0xFF,
            ".webp" => conteudo.Length >= 12
                && conteudo[0] == 0x52
                && conteudo[1] == 0x49
                && conteudo[2] == 0x46
                && conteudo[3] == 0x46
                && conteudo[8] == 0x57
                && conteudo[9] == 0x45
                && conteudo[10] == 0x42
                && conteudo[11] == 0x50,
            _ => false
        };

    private static void ExcluirLogoAnterior(string? logoUrl, string diretorio)
    {
        const string prefixo = "/api/v1/configuracoes/empresa/logo/";
        if (logoUrl?.StartsWith(prefixo, StringComparison.Ordinal) != true)
        {
            return;
        }

        var nomeArquivo = Path.GetFileName(logoUrl[prefixo.Length..]);
        if (!string.IsNullOrWhiteSpace(nomeArquivo))
        {
            var caminho = Path.Combine(diretorio, nomeArquivo);
            if (System.IO.File.Exists(caminho))
            {
                System.IO.File.Delete(caminho);
            }
        }
    }
}
