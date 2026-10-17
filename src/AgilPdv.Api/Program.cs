using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using AgilPdv.Api;
using AgilPdv.Api.Filters;
using AgilPdv.Api.Middlewares;
using AgilPdv.Application;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.Services;
using AgilPdv.Infrastructure;
using AgilPdv.Platform.Abstractions.Results;
using Dapper;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

// Ativa o mapeamento autom�tico do Dapper:
// snake_case (PostgreSQL) -> PascalCase (C#)
DefaultTypeMap.MatchNamesWithUnderscores = true;

// Cultura padr�o pt-BR
var defaultCulture = new CultureInfo("pt-BR");

CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
CultureInfo.DefaultThreadCurrentUICulture = defaultCulture;

var builder = WebApplication.CreateBuilder(args);

const string PoliticaCorsFrontend = "PoliticaCorsFrontend";
var cookieSameSiteSetting = builder.Configuration["Cookies:SameSite"] ?? "Lax";
if (!Enum.TryParse<SameSiteMode>(cookieSameSiteSetting, true, out var cookieSameSite) ||
    cookieSameSite == SameSiteMode.Unspecified)
{
    throw new InvalidOperationException(
        "Cookies:SameSite deve ser Strict, Lax ou None.");
}

var origensCorsPermitidas =
    builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

// Configura��o do CORS
if (origensCorsPermitidas.Length == 0)
{
    throw new InvalidOperationException(
        "Configure ao menos uma origem em Cors:AllowedOrigins.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(PoliticaCorsFrontend, policy =>
    {
        policy
            .WithOrigins(origensCorsPermitidas)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Controllers e valida��o autom�tica de modelo
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "AgilPdv.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = cookieSameSite;
    options.Cookie.SecurePolicy =
        builder.Environment.IsProduction() || cookieSameSite == SameSiteMode.None
            ? CookieSecurePolicy.Always
            : CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddScoped<AntiforgeryValidationFilter>();

builder.Services
    .AddControllers(options =>
    {
        options.Filters.AddService<AntiforgeryValidationFilter>();
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var erros = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .SelectMany(entry =>
                    entry.Value!.Errors.Select(error => error.ErrorMessage))
                .ToList();

            var mensagemFormatada = string.Join(" | ", erros);

            var rastreioId =
                Activity.Current?.Id
                ?? context.HttpContext.TraceIdentifier;

            var respostaErro = new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "ERRO_VALIDACAO",
                mensagemFormatada,
                rastreioId
            );

            return new BadRequestObjectResult(respostaErro);
        };
    });

// Configura��o do Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode =
            StatusCodes.Status429TooManyRequests;

        context.HttpContext.Response.ContentType =
            "application/json";

        var rastreioId =
            Activity.Current?.Id
            ?? context.HttpContext.TraceIdentifier;

        var resposta = new ApiErrorResponse(
            StatusCodes.Status429TooManyRequests,
            "MUITAS_REQUISICOES",
            "Voc� realizou muitas requisi��es em um curto per�odo. Aguarde alguns segundos e tente novamente.",
            rastreioId
        );

        await context.HttpContext.Response.WriteAsJsonAsync(
            resposta,
            cancellationToken: cancellationToken
        );
    };

    // Pol�tica geral utilizada no ApiController base
    options.AddPolicy(
        "PoliticaGeralRateLimit",
        httpContext =>
        {
            var usuarioId = httpContext.User
                .FindFirst(ClaimTypes.NameIdentifier)
                ?.Value;

            var enderecoIp =
                httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "desconhecido";

            var chaveParticao = !string.IsNullOrWhiteSpace(usuarioId)
                ? $"user_{usuarioId}"
                : $"ip_{enderecoIp}";

            return RateLimitPartition.GetTokenBucketLimiter(
                partitionKey: chaveParticao,
                factory: _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = 30,
                    TokensPerPeriod = 10,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                    AutoReplenishment = true,
                    QueueLimit = 0
                }
            );
        }
    );

    // Pol�tica espec�fica para prote��o do login contra for�a bruta
    options.AddPolicy(
        "PoliticaLoginBruteForce",
        httpContext =>
        {
            var enderecoIp =
                httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "desconhecido";

            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: $"login_ip_{enderecoIp}",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }
            );
        }
    );
});

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(
    TimeZoneInfo.FindSystemTimeZoneById(
        builder.Configuration["Reports:TimeZoneId"] ?? "America/Sao_Paulo"));

// Configura��o da autentica��o JWT Bearer
var secretKey = builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException(
        "Chave JWT n�o configurada no appsettings.json."
    );

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (!context.Request.Headers.ContainsKey("Authorization"))
                {
                    context.Token = context.Request.Cookies[AuthenticationCookies.AccessToken];
                }

                return Task.CompletedTask;
            }
        };

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,

                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(secretKey)
                ),

                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],

                ValidateAudience = true,
                ValidAudience = builder.Configuration["Jwt:Audience"],

                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
    });

// Pol�tica global de autoriza��o
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Swagger com suporte ao token Bearer
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "�gil PDV - API de Automa��o Comercial",
            Version = "v1",
            Description = "API RESTful para gest�o do sistema �gil PDV."
        }
    );

    var arquivoXml =
        $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";

    var caminhoXml =
        Path.Combine(AppContext.BaseDirectory, arquivoXml);

    if (File.Exists(caminhoXml))
    {
        options.IncludeXmlComments(caminhoXml);
    }

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description =
                "Insira o token JWT neste formato: Bearer {seu_token}"
        }
    );

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        }
    );
});

// Servi�os de dom�nio
builder.Services.AddScoped<
    IProdutoDomainService,
    ProdutoDomainService
>();

builder.Services.AddScoped<
    ICaixaDomainService,
    CaixaDomainService
>();

builder.Services.AddScoped<
    IFinanceiroDomainService,
    FinanceiroDomainService
>();

// Inje��o da infraestrutura e aplica��o
builder.Services.AddInfrastructure();
builder.Services.AddApplication();

var app = builder.Build();

// -----------------------------------------------------------------------------
// PIPELINE DE MIDDLEWARES
// -----------------------------------------------------------------------------

// Tratamento global de exce��es
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "�gil PDV API v1"
        );
    });
}

app.UseHttpsRedirection();

// Libera o frontend local antes da autentica��o e autoriza��o
app.UseCors(PoliticaCorsFrontend);

// Autentica��o e autoriza��o
app.UseAuthentication();
app.UseAuthorization();

// Executa depois da autentica��o para permitir rate limit por usu�rio
app.UseRateLimiter();

// Auditoria de requisi��es que passaram pelo rate limit
app.UseMiddleware<AuditLoggerMiddleware>();

app.MapControllers();

app.Run();