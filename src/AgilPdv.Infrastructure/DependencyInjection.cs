using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Infrastructure.Repositories;
using AgilPdv.Infrastructure.Security;
using AgilPdv.Infrastructure.Services.Documentos;
using AgilPdv.Infrastructure.Services.Impressao;
using Microsoft.Extensions.DependencyInjection;

namespace AgilPdv.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        // Banco de dados
        services.AddSingleton<
            IDbConnectionFactory,
            DbConnectionFactory>();

        // Seguran�a / Tokens
        services.AddScoped<
            ITokenService,
            TokenService>();

        // Servi�os Externos / Hardware
        services.AddScoped<
            IImpressaoService,
            ImpressaoService>();

        // Documentos
        services.AddScoped<
            IComprovanteVendaPdfService,
            ComprovanteVendaPdfService>();

        // Reposit�rios
        services.AddScoped<
            ICategoriaRepository,
            CategoriaRepository>();

        services.AddScoped<
            IProdutoRepository,
            ProdutoRepository>();

        services.AddScoped<
            IEstoqueRepository,
            EstoqueRepository>();

        services.AddScoped<
            ICaixaRepository,
            CaixaRepository>();

        services.AddScoped<
            IClienteRepository,
            ClienteRepository>();

        services.AddScoped<
            IVendaRepository,
            VendaRepository>();

        services.AddScoped<
            IRelatorioRepository,
            RelatorioRepository>();

        services.AddScoped<
            IRelatorioFinanceiroRepository,
            RelatorioFinanceiroRepository>();

        services.AddScoped<
            IFinanceiroRepository,
            FinanceiroRepository>();

        services.AddScoped<
            IConfiguracaoEmpresaRepository,
            ConfiguracaoEmpresaRepository>();

        services.AddScoped<
            IFornecedorRepository,
            FornecedorRepository>();

        services.AddScoped<
            IUsuarioRepository,
            UsuarioRepository>();

        services.AddScoped<
            IRefreshTokenRepository,
            RefreshTokenRepository>();

        return services;
    }
}