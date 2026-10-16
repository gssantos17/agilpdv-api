using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AgilPdv.Domain.Interfaces;
using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AgilPdv.Api.Middlewares;

public class AuditLoggerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<AuditLoggerMiddleware> _logger;

    private static readonly HashSet<string> CamposSensiveis =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "senha",
            "password",
            "senhahash",
            "senha_hash",
            "token",
            "accesstoken",
            "access_token",
            "refreshtoken",
            "refresh_token",
            "authorization"
        };

    public AuditLoggerMiddleware(
        RequestDelegate next,
        IDbConnectionFactory connectionFactory,
        ILogger<AuditLoggerMiddleware> logger)
    {
        _next = next;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Audita apenas operações de alteração de dados
        if (HttpMethods.IsGet(context.Request.Method) ||
            HttpMethods.IsOptions(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();

        // 1. Buffering da Requisição
        context.Request.EnableBuffering();
        var requestBody = await LerEMascararRequestBodyAsync(context.Request);

        // 2. Intercepta a Stream da Resposta para conseguir ler o retorno da API
        var originalResponseBodyStream = context.Response.Body;
        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        Exception? excecaoCapturada = null;

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            excecaoCapturada = ex;
            throw; // Re-lança para o GlobalExceptionHandlerMiddleware
        }
        finally
        {
            stopwatch.Stop();

            // 3. Lê o corpo da resposta gerado pela API
            responseBodyStream.Position = 0;
            var responseBody = await new StreamReader(responseBodyStream, Encoding.UTF8).ReadToEndAsync();
            var responseBodyForLog = MascararJsonOuOmitirTexto(responseBody);

            // 4. Devolve a resposta para a stream original (envia de fato ao cliente)
            responseBodyStream.Position = 0;
            await responseBodyStream.CopyToAsync(originalResponseBodyStream);
            context.Response.Body = originalResponseBodyStream;

            // Identificação do Usuário e Status
            var usuarioIdStr = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            long? usuarioId = long.TryParse(usuarioIdStr, out var id) ? id : null;

            var statusCode = excecaoCapturada != null
                ? StatusCodes.Status500InternalServerError
                : context.Response.StatusCode;

            var tipoLog = (excecaoCapturada != null || statusCode >= 400) ? "ERRO" : "AUDITORIA";
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

            // 5. Trata a Mensagem de Erro
            string? mensagemErro = null;
            if (excecaoCapturada != null)
            {
                mensagemErro = excecaoCapturada.Message;
            }
            else if (statusCode >= 400)
            {
                mensagemErro = ExtrairMensagemErroDoResponseBody(responseBodyForLog);
            }

            // 6. Monta o Payload com Request e Response
            var payload = new
            {
                request = ParseJsonOuTexto(requestBody),
                response = ParseJsonOuTexto(responseBodyForLog)
            };

            await SalvarLogAsync(
                usuarioId,
                tipoLog,
                context.Request.Method,
                context.Request.Path,
                statusCode,
                stopwatch.ElapsedMilliseconds,
                context.Connection.RemoteIpAddress?.ToString() ?? "Desconhecido",
                traceId,
                mensagemErro,
                JsonSerializer.Serialize(payload)
            );
        }
    }

    private async Task SalvarLogAsync(
        long? usuarioId,
        string tipoLog,
        string metodoHttp,
        string rotaEndpoint,
        int statusCode,
        long tempoExecucaoMs,
        string ipOrigem,
        string traceId,
        string? mensagemErro,
        string payloadJson)
    {
        try
        {
            using var conn = _connectionFactory.CreateConnection();

            const string sql = """
            INSERT INTO public.logs_sistema
                (usuario_id, tipo_log, metodo_http, rota_endpoint, status_code, tempo_execucao_ms, ip_origem, trace_id, mensagem_erro, payload_json)
            VALUES
                (@UsuarioId, @TipoLog, @MetodoHttp, @RotaEndpoint, @StatusCode, @TempoExecucaoMs, @IpOrigem, @TraceId, @MensagemErro, CAST(@PayloadJson AS jsonb));
            """;

            await conn.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new
                    {
                        UsuarioId = usuarioId,
                        TipoLog = tipoLog,
                        MetodoHttp = metodoHttp,
                        RotaEndpoint = rotaEndpoint,
                        StatusCode = statusCode,
                        TempoExecucaoMs = tempoExecucaoMs,
                        IpOrigem = ipOrigem,
                        TraceId = traceId,
                        MensagemErro = mensagemErro,
                        PayloadJson = payloadJson
                    },
                    cancellationToken: CancellationToken.None));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao gravar log no banco de dados.");
        }
    }

    private static async Task<string> LerEMascararRequestBodyAsync(HttpRequest request)
    {
        if (request.Body == null) return "{}";

        request.Body.Position = 0;

        using var reader = new StreamReader(
            request.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            leaveOpen: true);

        var body = await reader.ReadToEndAsync();
        request.Body.Position = 0;

        return MascararJsonOuOmitirTexto(body);
    }

    private static string MascararJsonOuOmitirTexto(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return "{}";

        try
        {
            var node = JsonNode.Parse(body);
            MascararCampos(node);
            return node?.ToJsonString() ?? "{}";
        }
        catch (JsonException)
        {
            return "[non-JSON body omitted]";
        }
    }

    private static string ExtrairMensagemErroDoResponseBody(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return "Requisição rejeitada sem mensagem no corpo da resposta.";

        try
        {
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            // Busca os padrões mais comuns de resposta de erro (ApiErrorResponse / ProblemDetails)
            if (root.TryGetProperty("mensagem", out var msg)) return msg.GetString() ?? responseBody;
            if (root.TryGetProperty("detail", out var detail)) return detail.GetString() ?? responseBody;
            if (root.TryGetProperty("message", out var message)) return message.GetString() ?? responseBody;
            if (root.TryGetProperty("title", out var title)) return title.GetString() ?? responseBody;

            return responseBody;
        }
        catch
        {
            return responseBody;
        }
    }

    private static void MascararCampos(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var propriedade in obj.ToList())
                {
                    if (CamposSensiveis.Contains(propriedade.Key))
                    {
                        obj[propriedade.Key] = "******";
                    }
                    else
                    {
                        MascararCampos(propriedade.Value);
                    }
                }
                break;

            case JsonArray array:
                foreach (var item in array)
                {
                    MascararCampos(item);
                }
                break;
        }
    }

    private static object ParseJsonOuTexto(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<JsonElement>(json);
        }
        catch
        {
            return json;
        }
    }
}