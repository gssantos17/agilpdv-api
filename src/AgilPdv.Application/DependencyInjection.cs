using AgilPdv.Application.Interfaces;
using AgilPdv.Application.Mappings;
using AgilPdv.Application.Services;
using Mapster; // <-- Adicionar este usando
using Microsoft.Extensions.DependencyInjection;

namespace AgilPdv.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Registra os serviços do Mapster na Injeção de Dependência
        services.AddMapster();

        // Inicializa as regras customizadas de mapeamento
        MapsterConfig.RegistrarMapeamentos();

        // Registra os serviços da aplicação
        services.AddScoped<IProdutoService, ProdutoService>();

        return services;
    }
}