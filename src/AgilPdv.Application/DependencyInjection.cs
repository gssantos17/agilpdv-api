using AgilPdv.Application.Interfaces;
using AgilPdv.Application.Mappings;
using AgilPdv.Application.Services;
using AgilPdv.Application.Validators.Produtos;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.Services;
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

        // Serviços de Domínio
        services.AddScoped<IProdutoDomainService, ProdutoDomainService>();
        services.AddScoped<IVendaDomainService, VendaDomainService>();
        services.AddScoped<IFinanceiroDomainService, FinanceiroDomainService>();
        services.AddScoped<IClienteDomainService, ClienteDomainService>();

        // Serviços de Aplicação
        services.AddScoped<IProdutoService, ProdutoService>();
        services.AddScoped<ICaixaService, CaixaService>();
        services.AddScoped<IVendaService, VendaService>();
        services.AddScoped<IFinanceiroService, FinanceiroService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IFornecedorService, FornecedorService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClienteService, ClienteService>();

        return services;
    }
}