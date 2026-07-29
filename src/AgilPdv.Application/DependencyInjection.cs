using AgilPdv.Application.Interfaces;
using AgilPdv.Application.Mappings;
using AgilPdv.Application.Services;
using AgilPdv.Application.Validators.Produtos;
using FluentValidation;
using Mapster;
using Microsoft.Extensions.DependencyInjection;

namespace AgilPdv.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMapster();
        MapsterConfig.RegistrarMapeamentos();

        // Registra TODOS os validadores do projeto Application de uma vez só
        services.AddValidatorsFromAssemblyContaining<CriarProdutoDtoValidator>();

        // Registros dos Serviços de Aplicação
        services.AddScoped<IProdutoService, ProdutoService>();
        services.AddScoped<ICaixaService, CaixaService>(); // <-- Adicionar este registro

        return services;
    }
}