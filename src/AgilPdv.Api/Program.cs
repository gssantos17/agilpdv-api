using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using AgilPdv.Api.Middlewares;
using AgilPdv.Application;
using AgilPdv.Application.Validators.Caixas;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.Services;
using AgilPdv.Infrastructure;
using AgilPdv.Platform.Abstractions.Results;
using Dapper;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

// Ativa o mapeamento automático do Dapper: snake_case (Postgres) -> PascalCase (C#)
DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

// Configuração dos controllers, JSON options e interceptação de erros do ModelState (FluentValidation)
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

// Habilita a execução automática e o registro dos validadores do FluentValidation
builder.Services.AddFluentValidationAutoValidation();

builder.Services.AddEndpointsApiExplorer();

// Configuração do Swagger com suporte a documentação XML
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Ágil PDV - API de Automação Comercial",
        Version = "v1",
        Description = "API RESTful para gestão de vendas, produtos e categorias do sistema Ágil PDV."
    });

    var arquivoXml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var caminhoXml = Path.Combine(AppContext.BaseDirectory, arquivoXml);

    if (File.Exists(caminhoXml))
    {
        c.IncludeXmlComments(caminhoXml);
    }
});

// Registros de Serviços de Domínio
builder.Services.AddScoped<IProdutoDomainService, ProdutoDomainService>();
builder.Services.AddScoped<ICaixaDomainService, CaixaDomainService>();

// Injeção de Dependência da Infraestrutura e Aplicação
builder.Services.AddInfrastructure();
builder.Services.AddApplication();

var app = builder.Build();

// Middleware Global de Exceções (deve ser registrado antes dos endpoints)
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