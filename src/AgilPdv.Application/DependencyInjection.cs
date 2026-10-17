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

        // Registra TODOS os validadores do projeto Application de uma vez s�
        services.AddValidatorsFromAssemblyContaining<CriarProdutoDtoValidator>();

        // Servi�os de Dom�nio
        services.AddScoped<IProdutoDomainService, ProdutoDomainService>();
        services.AddScoped<IVendaDomainService, VendaDomainService>();
        services.AddScoped<IFinanceiroDomainService, FinanceiroDomainService>();
        services.AddScoped<IClienteDomainService, ClienteDomainService>();

        // Servi�os de Aplica��o
        services.AddScoped<IProdutoService, ProdutoService>();
        services.AddScoped<ICaixaService, CaixaService>();
        services.AddScoped<IVendaService, VendaService>();
        services.AddScoped<IRelatorioService, RelatorioService>();
        services.AddScoped<IRelatorioExportacaoService, RelatorioExportacaoService>();
        services.AddScoped<IRelatorioFinanceiroService, RelatorioFinanceiroService>();
        services.AddScoped<IRelatorioFinanceiroExportacaoService, RelatorioFinanceiroExportacaoService>();
        services.AddScoped<IConfiguracaoEmpresaService, ConfiguracaoEmpresaService>();
        services.AddScoped<IFinanceiroService, FinanceiroService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IFornecedorService, FornecedorService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClienteService, ClienteService>();

        return services;
    }
}