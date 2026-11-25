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
        ConfiguracaoMapster.RegistrarMapeamentos();


        services.AddValidatorsFromAssemblyContaining<CriarProdutoDtoValidator>();


        services.AddScoped<IProdutoDomainService, ProdutoDomainService>();
        services.AddScoped<IVendaDomainService, VendaDomainService>();
        services.AddScoped<IFinanceiroDomainService, FinanceiroDomainService>();
        services.AddScoped<IClienteDomainService, ClienteDomainService>();
        services.AddScoped<ICategoriaDomainService, CategoriaDomainService>();
        services.AddScoped<IFornecedorDomainService, FornecedorDomainService>();
        services.AddScoped<IUsuarioDomainService, UsuarioDomainService>();
        services.AddScoped<IVoucherDomainService, VoucherDomainService>();
        services.AddScoped<IRegraPrecoPagamentoDomainService, RegraPrecoPagamentoDomainService>();
        services.AddScoped<IConfiguracaoRegrasNegocioDomainService, ConfiguracaoRegrasNegocioDomainService>();
        services.AddScoped<IRegraDescontoProdutoDomainService, RegraDescontoProdutoDomainService>();


        services.AddScoped<IProdutoService, ProdutoService>();
        services.AddScoped<ICategoriaService, CategoriaService>();
        services.AddScoped<ICaixaService, CaixaService>();
        services.AddScoped<IVendaService, VendaService>();
        services.AddScoped<IVendaConsultaService, VendaConsultaService>();
        services.AddScoped<IRelatorioService, RelatorioService>();
        services.AddScoped<IRelatorioExportacaoService, RelatorioExportacaoService>();
        services.AddScoped<IRelatorioFinanceiroService, RelatorioFinanceiroService>();
        services.AddScoped<IRelatorioFinanceiroExportacaoService, RelatorioFinanceiroExportacaoService>();
        services.AddScoped<IConfiguracaoEmpresaService, ConfiguracaoEmpresaService>();
        services.AddScoped<IContasReceberService, ContasReceberService>();
        services.AddScoped<IContasPagarService, ContasPagarService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IFornecedorService, FornecedorService>();
        services.AddScoped<IVoucherService, VoucherService>();
        services.AddScoped<IRegraPrecoPagamentoService, RegraPrecoPagamentoService>();
        services.AddScoped<IConfiguracaoRegrasNegocioService, ConfiguracaoRegrasNegocioService>();
        services.AddScoped<IRegraDescontoProdutoService, RegraDescontoProdutoService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClienteService, ClienteService>();
        services.AddScoped<IBackupService, BackupService>();

        return services;
    }
}
