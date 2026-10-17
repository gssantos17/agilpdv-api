using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Platform.Abstractions.Results;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AgilPdv.Api.Middlewares;

public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

    public GlobalExceptionHandlerMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlerMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (RegraDeNegocioException ex)
        {

            _logger.LogWarning(ex, "Violação de regra de negócio: {Message}", ex.Message);
            await TratarExcecaoAsync(context, HttpStatusCode.BadRequest, "REGRA_NEGOCIO_VIOLADA", ex.Message);
        }
        catch (NaoEncontradoException ex)
        {

            _logger.LogWarning(ex, "Recurso não encontrado: {Message}", ex.Message);
            await TratarExcecaoAsync(context, HttpStatusCode.NotFound, "NAO_ENCONTRADO", ex.Message);
        }
        catch (ValidationException ex)
        {

            var mensagens = string.Join(" | ", ex.Errors.Select(e => e.ErrorMessage));
            _logger.LogWarning(ex, "Falha de validação FluentValidation: {Message}", mensagens);
            await TratarExcecaoAsync(context, HttpStatusCode.BadRequest, "ERRO_VALIDACAO", mensagens);
        }
        catch (DomainException ex)
        {

            _logger.LogWarning(ex, "Erro de domínio: {Message}", ex.Message);
            await TratarExcecaoAsync(context, HttpStatusCode.BadRequest, "ERRO_DOMINIO", ex.Message);
        }
        catch (Exception ex)
        {

            _logger.LogError(ex, "Erro não tratado na aplicação");
            await TratarExcecaoAsync(context, HttpStatusCode.InternalServerError, "ERRO_INTERNO", "Ocorreu um erro interno no servidor.");
        }
    }

    private static Task TratarExcecaoAsync(HttpContext context, HttpStatusCode statusCode, string codigoErro, string descricao)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var rastreioId = Activity.Current?.Id ?? context.TraceIdentifier;

        var respostaErro = new ApiErrorResponse(
            (int)statusCode,
            codigoErro,
            descricao,
            rastreioId
        );

        var json = JsonSerializer.Serialize(respostaErro, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return context.Response.WriteAsync(json);
    }
}
