using AgilPdv.Api.Endpoints;
using AgilPdv.Application;
using AgilPdv.Infrastructure;
using Dapper;

// Ativa o mapeamento automático do Dapper: snake_case (Postgres) -> PascalCase (C#)
DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

// Configuração dos serviços do ecossistema
builder.Services.AddControllers(); // <-- Adicionado para habilitar o uso de Controllers
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Injeção de Dependência da Infraestrutura e Aplicação
builder.Services.AddInfrastructure();
builder.Services.AddApplication();

var app = builder.Build();

// Configuração do pipeline de requisições HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Mapeia os endpoints da API
app.MapHealthEndpoints();
app.MapControllers(); 

app.Run();