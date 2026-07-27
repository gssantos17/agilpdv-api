using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Infrastructure.Interfaces;
using AgilPdv.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace AgilPdv.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IDbConnectionFactory, DbConnectionFactory>();

        // Registra os repositórios
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        // services.AddScoped<IProdutoRepository, ProdutoRepository>(); // Adicione aqui também quando finalizar o de produtos

        return services;
    }
}