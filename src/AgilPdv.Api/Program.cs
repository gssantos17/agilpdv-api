using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

// Ativa o mapeamento automático do Dapper: snake_case (Postgres) -> PascalCase (C#)
DefaultTypeMap.MatchNamesWithUnderscores = true;

// Cultura padrão pt-BR
var defaultCulture = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
CultureInfo.DefaultThreadCurrentUICulture = defaultCulture;

var builder = WebApplication.CreateBuilder(args);

// Controllers, JSON options e validação de modelo
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var erros = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(err => err.ErrorMessage))
                .ToList();

            var mensagemFormatada = string.Join(" | ", erros);
            var rastreioId = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

            var respostaErro = new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "ERRO_VALIDACAO",
                mensagemFormatada,
                rastreioId
            );

            return new BadRequestObjectResult(respostaErro);
        };
    });

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddEndpointsApiExplorer();

// Configuração da Autenticação JWT Bearer
var secretKey = builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException("Chave JWT não configurada no appsettings.json.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Defina como true em ambiente de produção
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

// Política Global de Autorização: Todos os endpoints exigem JWT por padrão
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Swagger com suporte a Token Bearer
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Ágil PDV - API de Automação Comercial",
        Version = "v1",
        Description = "API RESTful para gestão do sistema Ágil PDV."
    });

    var arquivoXml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var caminhoXml = Path.Combine(AppContext.BaseDirectory, arquivoXml);

    if (File.Exists(caminhoXml))
    {
        c.IncludeXmlComments(caminhoXml);
    }

    // Configuração do botão Authorize no Swagger UI
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Insira o token JWT neste formato: Bearer {seu_token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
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
    });
});

// Serviços de Domínio
builder.Services.AddScoped<IProdutoDomainService, ProdutoDomainService>();
builder.Services.AddScoped<ICaixaDomainService, CaixaDomainService>();
builder.Services.AddScoped<IFinanceiroDomainService, FinanceiroDomainService>();

// Injeção da Infraestrutura e Aplicação
builder.Services.AddInfrastructure();
builder.Services.AddApplication();

var app = builder.Build();

// -----------------------------------------------------------------------------
// PIPELINE DE MIDDLEWARES (A ordem importa!)
// -----------------------------------------------------------------------------

// 1. O tratamento global de exceções deve ser o primeiro para capturar qualquer erro do pipeline
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Ágil PDV API v1");
    });
}

app.UseHttpsRedirection();

// 2. Autenticação e Autorização devem ser executadas ANTES dos Middlewares que leem o usuário
app.UseAuthentication();
app.UseAuthorization();

// 3. O AuditLoggerMiddleware executa DEPOIS da Autenticação (capturando o User ID das Claims)
app.UseMiddleware<AuditLoggerMiddleware>();

app.MapControllers();

app.Run();