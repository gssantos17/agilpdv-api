using AgilPdv.Infrastructure.Interfaces;
using Dapper;

namespace AgilPdv.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health/db-check", (IDbConnectionFactory connectionFactory) =>
        {
            try
            {
                using var connection = connectionFactory.CreateConnection();
                var result = connection.QueryFirstOrDefault<int>("SELECT 1;");

                return Results.Ok(new
                {
                    Status = "Healthy",
                    Database = "PostgreSQL",
                    Message = "Conexão com o banco de dados realizada com sucesso!",
                    QueryResult = result
                });
            }
            catch (Exception ex)
            {
                return Results.Json(new
                {
                    Status = "Unhealthy",
                    Database = "PostgreSQL",
                    Error = ex.Message
                }, statusCode: 500);
            }
        })
        .WithTags("Health")
        .WithName("CheckDatabase");
    }
}