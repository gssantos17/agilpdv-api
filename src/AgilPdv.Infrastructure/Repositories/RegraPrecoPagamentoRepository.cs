using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public sealed class RegraPrecoPagamentoRepository : IRegraPrecoPagamentoRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RegraPrecoPagamentoRepository(IDbConnectionFactory connectionFactory) => _connectionFactory = connectionFactory;

    public async Task<IReadOnlyList<RegraPrecoPagamento>> ObterTodosAsync()
    {
        using var connection = _connectionFactory.CriarConexao();
        return (await connection.QueryAsync<RegraPrecoPagamento>(Sql.Select + " ORDER BY forma_pagamento;" )).ToList();
    }

    public async Task<IReadOnlyList<RegraPrecoPagamento>> ObterAtivosAsync()
    {
        using var connection = _connectionFactory.CriarConexao();
        return (await connection.QueryAsync<RegraPrecoPagamento>(Sql.Select + " WHERE ativo = TRUE ORDER BY forma_pagamento;" )).ToList();
    }

    public async Task<RegraPrecoPagamento?> ObterPorIdAsync(long id)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<RegraPrecoPagamento>(Sql.Select + " WHERE id = @id;", new { id });
    }

    public async Task<RegraPrecoPagamento?> ObterPorFormaPagamentoAsync(int formaPagamento, long? idIgnorado = null)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<RegraPrecoPagamento>(
            Sql.Select + " WHERE forma_pagamento = @formaPagamento AND (@idIgnorado IS NULL OR id <> @idIgnorado);",
            new { formaPagamento, idIgnorado });
    }

    public async Task<long> CriarAsync(RegraPrecoPagamento regra)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>("""
            INSERT INTO regras_preco_pagamento (forma_pagamento, percentual_acrescimo, ativo, criado_por_usuario_id, criado_em)
            VALUES (@FormaPagamento, @PercentualAcrescimo, @Ativo, @CriadoPorUsuarioId, @CriadoEm)
            RETURNING id;
            """, regra);
    }

    public async Task AtualizarAsync(RegraPrecoPagamento regra)
    {
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync("""
            UPDATE regras_preco_pagamento
            SET forma_pagamento = @FormaPagamento,
                percentual_acrescimo = @PercentualAcrescimo,
                ativo = @Ativo,
                atualizado_em = @AtualizadoEm
            WHERE id = @Id;
            """, regra);
    }

    private static class Sql
    {
        public const string Select = """
            SELECT id, forma_pagamento, percentual_acrescimo, ativo, criado_por_usuario_id, criado_em, atualizado_em
            FROM regras_preco_pagamento
            """;
    }
}
