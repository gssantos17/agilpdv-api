using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using AgilPdv.Api.Middlewares;
using AgilPdv.Application;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.Services;
using AgilPdv.Infrastructure;
using AgilPdv.Platform.Abstractions.Results;
using Dapper;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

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

// Swagger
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
});

// Serviços de Domínio
builder.Services.AddScoped<IProdutoDomainService, ProdutoDomainService>();
builder.Services.AddScoped<ICaixaDomainService, CaixaDomainService>();
builder.Services.AddScoped<IFinanceiroDomainService, FinanceiroDomainService>();

// Injeção da Infraestrutura e Aplicação
builder.Services.AddInfrastructure();
builder.Services.AddApplication();

var app = builder.Build();

// Middlewares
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
app.MapControllers();

app.Run();