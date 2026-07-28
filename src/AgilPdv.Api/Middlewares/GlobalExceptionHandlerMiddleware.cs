using System;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using AgilPdv.Platform.Abstractions.Controllers;
using AgilPdv.Platform.Abstractions.Results;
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
        catch (InvalidOperationException ex)
        {
            // Erros de Regra de Negócio (ex: código de barras duplicado, categoria inexistente)
            _logger.LogWarning(ex, "Violação de regra de negócio: {Message}", ex.Message);
            await TratarExcecaoAsync(context, HttpStatusCode.BadRequest, "REGRA_NEGOCIO_VIOLADA", ex.Message);
        }
        catch (ArgumentException ex)
        {
            // Erros de Parâmetros/Validação
            _logger.LogWarning(ex, "Erro de validação: {Message}", ex.Message);
            await TratarExcecaoAsync(context, HttpStatusCode.BadRequest, "DADOS_INVALIDOS", ex.Message);
        }
        catch (Exception ex)
        {
            // Erros Inesperados (Erro 500)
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