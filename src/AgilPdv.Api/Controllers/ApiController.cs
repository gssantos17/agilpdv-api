using System.Diagnostics;
using AgilPdv.Api.Extensions;
using AgilPdv.Platform.Abstractions.Errors;
using AgilPdv.Platform.Abstractions.Paginacao;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AgilPdv.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/[controller]")]
[EnableRateLimiting("PoliticaGeralRateLimit")]
public abstract class ApiController : ControllerBase
{



    protected long UsuarioId => User.ObterUsuarioId();

    protected IActionResult TratarResultado<T>(Result<T> resultado, string mensagem = "Operação realizada com sucesso.")
    {
        if (resultado.IsSuccess)
        {
            var resposta = ApiResponse<T>.Ok(resultado.Value, mensagem);
            return Ok(resposta);
        }

        return TratarErro(resultado.Error);
    }

    protected IActionResult TratarCriado<T>(
        Result<T> resultado,
        string nomeAcao,
        object valoresRota,
        string mensagem = "Recurso criado com sucesso.")
    {
        if (resultado.IsSuccess)
        {
            var resposta = ApiResponse<T>.Criado(resultado.Value, mensagem);
            return CreatedAtAction(nomeAcao, valoresRota, resposta);
        }

        return TratarErro(resultado.Error);
    }

    protected IActionResult TratarResultadoPaginado<T>(
        Result<ListaPaginada<T>> resultado,
        string mensagem = "Dados obtidos com sucesso.")
    {
        if (resultado.IsSuccess)
        {
            var resposta = new RespostaPaginada<T>(resultado.Value, StatusCodes.Status200OK, mensagem);
            return Ok(resposta);
        }

        return TratarErro(resultado.Error);
    }

    private IActionResult TratarErro(Error erro)
    {
        var codigoStatus = erro.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            ErrorType.Timeout => StatusCodes.Status504GatewayTimeout,
            _ => StatusCodes.Status500InternalServerError
        };

        var rastreioId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        var respostaErro = new ApiErrorResponse(
            codigoStatus,
            erro.Code,
            erro.Description,
            rastreioId
        );

        return StatusCode(codigoStatus, respostaErro);
    }
}
