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

        // Somente este registro (sem usar usando FluentValidation.AspNetCore aqui)
        services.AddValidatorsFromAssemblyContaining<CriarProdutoDtoValidator>();

        services.AddScoped<IProdutoService, ProdutoService>();

        return services;
    }
}