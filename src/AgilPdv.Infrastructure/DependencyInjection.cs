using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Infrastructure.Repositories;
using AgilPdv.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;

namespace AgilPdv.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Alterado de AddScoped para AddSingleton
        services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();

        // Segurança / Tokens
        services.AddScoped<ITokenService, TokenService>();

        // Repositórios
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<IProdutoRepository, ProdutoRepository>();
        services.AddScoped<IEstoqueRepository, EstoqueRepository>();
        services.AddScoped<ICaixaRepository, CaixaRepository>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IVendaRepository, VendaRepository>();
        services.AddScoped<IFinanceiroRepository, FinanceiroRepository>();
        services.AddScoped<IFornecedorRepository, FornecedorRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IClienteRepository, ClienteRepository>();

        return services;
    }
}