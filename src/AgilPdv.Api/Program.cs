using System.IO;
using System.Reflection;
using System.Text.Json.Serialization;
using AgilPdv.Api.Endpoints;
using AgilPdv.Application;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Api.Middlewares;
using AgilPdv.Domain.Services;
using AgilPdv.Infrastructure;
using Dapper;
using Microsoft.OpenApi;

// Ativa o mapeamento automático do Dapper: snake_case (Postgres) -> PascalCase (C#)
DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

// Configuração dos serviços do ecossistema com conversão de Enum para String no JSON
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();

// Configuração do Swagger com suporte a documentação XML e informações em Português
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Ágil PDV - API de Automação Comercial",
        Version = "v1",
        Description = "API RESTful para gestão de vendas, produtos e categorias do sistema Ágil PDV."
    });

    // Registra os comentários XML do C# no Swagger UI
    var arquivoXml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var caminhoXml = Path.Combine(AppContext.BaseDirectory, arquivoXml);

    if (File.Exists(caminhoXml))
    {
        c.IncludeXmlComments(caminhoXml);
    }
});

// Registros de Serviços de Domínio
builder.Services.AddScoped<IProdutoDomainService, ProdutoDomainService>();

// Injeção de Dependência da Infraestrutura e Aplicação
builder.Services.AddInfrastructure();
builder.Services.AddApplication();

var app = builder.Build();
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

// Configuração do pipeline de requisições HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Ágil PDV API v1");
    });
}

app.UseHttpsRedirection();

// Mapeia os endpoints da API
app.MapHealthEndpoints();
app.MapControllers();

app.Run();