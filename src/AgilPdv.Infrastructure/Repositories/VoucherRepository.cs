using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public sealed class VoucherRepository : IVoucherRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public VoucherRepository(IDbConnectionFactory connectionFactory) => _connectionFactory = connectionFactory;

    public async Task<IReadOnlyList<Voucher>> ObterTodosAsync()
    {
        using var connection = _connectionFactory.CriarConexao();
        var vouchers = await connection.QueryAsync<Voucher>(Queries.ObterTodos);
        return vouchers.ToList();
    }

    public async Task<Voucher?> ObterPorIdAsync(long id)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Voucher>(Queries.ObterPorId, new { id });
    }

    public async Task<Voucher?> ObterPorCodigoAsync(string codigo, ITransactionContext? transactionContext = null, bool bloquear = false)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var sql = bloquear ? Queries.ObterPorCodigoParaAtualizacao : Queries.ObterPorCodigo;
        if (transaction is not null)
            return await transaction.Connection!.QueryFirstOrDefaultAsync<Voucher>(sql, new { codigo }, transaction);

        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Voucher>(sql, new { codigo });
    }

    public async Task<int> ContarUsosAsync(long voucherId, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction is not null)
            return await transaction.Connection!.ExecuteScalarAsync<int>(Queries.ContarUsos, new { voucherId }, transaction);

        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<int>(Queries.ContarUsos, new { voucherId });
    }

    public async Task<long> CriarAsync(Voucher voucher)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(Queries.Criar, voucher);
    }

    public async Task AtualizarAsync(Voucher voucher)
    {
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(Queries.Atualizar, voucher);
    }

    public async Task RegistrarUsoAsync(
        long voucherId,
        long vendaId,
        string codigo,
        long? categoriaId,
        string categoriaDescricao,
        decimal percentual,
        decimal subtotalElegivel,
        decimal valorDesconto,
        long usuarioId,
        ITransactionContext transactionContext)
    {
        var transaction = DbTransactionContext.UnwrapRequired(transactionContext);
        await transaction.Connection!.ExecuteAsync(
            Queries.RegistrarUso,
            new
            {
                VoucherId = voucherId,
                VendaId = vendaId,
                Codigo = codigo,
                CategoriaId = categoriaId,
                CategoriaDescricao = categoriaDescricao,
                Percentual = percentual,
                SubtotalElegivel = subtotalElegivel,
                ValorDesconto = valorDesconto,
                UsuarioId = usuarioId
            },
            transaction);
    }

    private static class Queries
    {
        private const string SelectVoucher = """
            SELECT v.id,
                   v.codigo,
                   v.categoria_id,
                   COALESCE(c.descricao, 'Todas as categorias') AS categoria_descricao,
                   v.percentual,
                   v.ativo,
                   v.valido_de,
                   v.valido_ate,
                   v.limite_usos,
                   v.formas_pagamento,
                   usos.quantidade_usos,
                   v.criado_por_usuario_id,
                   v.criado_em,
                   v.atualizado_em
            FROM vouchers v
            LEFT JOIN categorias c ON c.id = v.categoria_id
            LEFT JOIN LATERAL (
                SELECT COUNT(*)::int AS quantidade_usos
                FROM voucher_usos vu
                INNER JOIN vendas ven ON ven.id = vu.venda_id AND ven.status = 1
                WHERE vu.voucher_id = v.id
            ) usos ON TRUE
            """;

        public const string ObterTodos = SelectVoucher + "\n" + """
            ORDER BY v.criado_em DESC, v.id DESC;
            """;

        public const string ObterPorId = SelectVoucher + "\n" + """
            WHERE v.id = @id;
            """;

        public const string ObterPorCodigo = SelectVoucher + "\n" + """
            WHERE UPPER(BTRIM(v.codigo)) = @codigo;
            """;

        public const string ObterPorCodigoParaAtualizacao = SelectVoucher + "\n" + """
            WHERE UPPER(BTRIM(v.codigo)) = @codigo
            FOR UPDATE OF v;
            """;

        public const string ContarUsos = """
            SELECT COUNT(*)::int
            FROM voucher_usos vu
            INNER JOIN vendas v ON v.id = vu.venda_id AND v.status = 1
            WHERE vu.voucher_id = @voucherId;
            """;

        public const string Criar = """
            INSERT INTO vouchers (
                codigo, categoria_id, percentual, ativo, valido_de, valido_ate,
                limite_usos, formas_pagamento, criado_por_usuario_id, criado_em
            ) VALUES (
                @Codigo, @CategoriaId, @Percentual, @Ativo, @ValidoDe, @ValidoAte,
                @LimiteUsos, @FormasPagamento, @CriadoPorUsuarioId, @CriadoEm
            )
            RETURNING id;
            """;

        public const string Atualizar = """
            UPDATE vouchers
            SET codigo = @Codigo,
                categoria_id = @CategoriaId,
                percentual = @Percentual,
                ativo = @Ativo,
                valido_de = @ValidoDe,
                valido_ate = @ValidoAte,
                limite_usos = @LimiteUsos,
                formas_pagamento = @FormasPagamento,
                atualizado_em = @AtualizadoEm
            WHERE id = @Id;
            """;

        public const string RegistrarUso = """
            INSERT INTO voucher_usos (
                voucher_id, venda_id, codigo_aplicado, categoria_id,
                categoria_descricao, percentual_aplicado, subtotal_elegivel,
                valor_desconto, usuario_id, utilizado_em
            ) VALUES (
                @VoucherId, @VendaId, @Codigo, @CategoriaId,
                @CategoriaDescricao, @Percentual, @SubtotalElegivel,
                @ValorDesconto, @UsuarioId, CURRENT_TIMESTAMP
            );
            """;
    }
}
