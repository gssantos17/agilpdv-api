using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Infrastructure.Repositories;
using AgilPdv.Infrastructure.Security;
using AgilPdv.Infrastructure.Services.Documentos;
using AgilPdv.Infrastructure.Services.Backup;
using AgilPdv.Infrastructure.Services.Impressao;
using Microsoft.Extensions.DependencyInjection;

namespace AgilPdv.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {

        services.AddSingleton<
            IDbConnectionFactory,
            DbConnectionFactory>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();


        services.AddScoped<
            ITokenService,
            TokenService>();


        services.AddScoped<
            IImpressaoService,
            ImpressaoService>();


        services.AddScoped<
            IComprovanteVendaPdfService,
            ComprovanteVendaPdfService>();

        services.AddScoped<IDatabaseBackupExecutor, PostgresBackupExecutor>();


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

        services.AddScoped<IVoucherRepository, VoucherRepository>();
        services.AddScoped<IRegraPrecoPagamentoRepository, RegraPrecoPagamentoRepository>();
        services.AddScoped<IConfiguracaoRegrasNegocioRepository, ConfiguracaoRegrasNegocioRepository>();
        services.AddScoped<IRegraDescontoProdutoRepository, RegraDescontoProdutoRepository>();

        services.AddScoped<
            IUsuarioRepository,
            UsuarioRepository>();

        services.AddScoped<
            IRefreshTokenRepository,
            RefreshTokenRepository>();

        return services;
    }
}
