using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public sealed class ConfiguracaoRegrasNegocioRepository : IConfiguracaoRegrasNegocioRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    public ConfiguracaoRegrasNegocioRepository(IDbConnectionFactory connectionFactory) => _connectionFactory = connectionFactory;

    public async Task<ConfiguracaoRegrasNegocio> ObterAsync()
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QuerySingleAsync<ConfiguracaoRegrasNegocio>("""
            SELECT dias_vencimento_crediario AS DiasVencimentoCrediario,
                   bloquear_crediario_com_atraso AS BloquearCrediarioComAtraso,
                   dias_aviso_vencimento AS DiasAvisoVencimento,
                   alertar_estoque_minimo AS AlertarEstoqueMinimo,
                   taxa_entrega_padrao AS TaxaEntregaPadrao,
                   percentual_maximo_voucher AS PercentualMaximoVoucher,
                   atualizado_em AS AtualizadoEm
            FROM configuracoes_regras_negocio WHERE id = 1;
            """);
    }

    public async Task AtualizarAsync(ConfiguracaoRegrasNegocio c)
    {
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync("""
            UPDATE configuracoes_regras_negocio
            SET dias_vencimento_crediario = @DiasVencimentoCrediario,
                bloquear_crediario_com_atraso = @BloquearCrediarioComAtraso,
                dias_aviso_vencimento = @DiasAvisoVencimento,
                alertar_estoque_minimo = @AlertarEstoqueMinimo,
                taxa_entrega_padrao = @TaxaEntregaPadrao,
                percentual_maximo_voucher = @PercentualMaximoVoucher,
                atualizado_em = CURRENT_TIMESTAMP
            WHERE id = 1;
            """, c);
    }
}
