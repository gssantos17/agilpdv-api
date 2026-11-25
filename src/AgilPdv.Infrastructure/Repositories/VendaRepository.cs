using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class VendaRepository : IVendaRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public VendaRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<long> ObterProximoNumeroSequencialAsync(ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        const string sql = Queries.ObterProximoNumeroSequencial;

        if (transaction != null)
            return await transaction.Connection!.ExecuteScalarAsync<long>(sql, transaction: transaction);

        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(sql);
    }

    public async Task<long> CriarAsync(Venda venda, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        const string sql = Queries.Criar;

        if (transaction != null)
            return await transaction.Connection!.ExecuteScalarAsync<long>(sql, venda, transaction);

        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(sql, venda);
    }

    public async Task InserirItensAsync(IEnumerable<ItemVenda> itens, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        const string sql = Queries.InserirItem;

        if (transaction != null)
        {
            await transaction.Connection!.ExecuteAsync(sql, itens, transaction);
            return;
        }

        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(sql, itens);
    }

    public async Task InserirPagamentosAsync(IEnumerable<PagamentoVenda> pagamentos, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        const string sql = Queries.InserirPagamento;

        if (transaction != null)
        {
            await transaction.Connection!.ExecuteAsync(sql, pagamentos, transaction);
            return;
        }

        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(sql, pagamentos);
    }

    public async Task<Venda?> ObterPorIdAsync(long id)
    {
        using var connection = _connectionFactory.CriarConexao();

        using var multi = await connection.QueryMultipleAsync(Queries.ObterPorId, new { id });

        var venda = await multi.ReadFirstOrDefaultAsync<Venda>();
        if (venda == null)
            return null;

        venda.Itens = (await multi.ReadAsync<ItemVenda>()).ToList();
        venda.Pagamentos = (await multi.ReadAsync<PagamentoVenda>()).ToList();

        return venda;
    }

    public async Task<IEnumerable<Venda>> ObterPorCaixaIdAsync(long caixaId)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<Venda>(Queries.ObterPorCaixaId, new { caixaId });
    }

    public async Task<bool> CancelarAsync(long id, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        const string sql = Queries.Cancelar;
        var param = new { id };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(sql, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(sql, param);
        return linhasAfetadas > 0;
    }

    public async Task<decimal> ObterTotalVendasEmDinheiroPorCaixaIdAsync(long caixaId, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        const string sql = Queries.ObterTotalVendasEmDinheiroPorCaixaId;
        var param = new { caixaId };

        if (transaction != null)
            return await transaction.Connection!.ExecuteScalarAsync<decimal>(sql, param, transaction);

        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<decimal>(sql, param);
    }

    #region Queries

    private static class Queries
    {
        public const string ObterProximoNumeroSequencial = @"
            SELECT nextval('vendas_numero_sequencial_seq');";

        public const string Criar = @"
            INSERT INTO vendas (
                numero_sequencial,
                caixa_id,
                usuario_id,
                cliente_id,
                endereco_entrega,
                subtotal,
                desconto,
                acrescimo,
                total,
                status,
                data_hora
            ) VALUES (
                @NumeroSequencial,
                @CaixaId,
                @UsuarioId,
                @ClienteId,
                @EnderecoEntrega,
                @Subtotal,
                @Desconto,
                @Acrescimo,
                @Total,
                @Status,
                @DataHora
            )
            RETURNING id;";

        public const string InserirItem = @"
            INSERT INTO itens_venda (
                venda_id,
                produto_id,
                quantidade,
                preco_unitario,
                preco_unitario_original,
                percentual_desconto_promocional,
                subtotal_item
            ) VALUES (
                @VendaId,
                @ProdutoId,
                @Quantidade,
                @PrecoUnitario,
                @PrecoUnitarioOriginal,
                @PercentualDescontoPromocional,
                @SubtotalItem
            );";

        public const string InserirPagamento = @"
            INSERT INTO pagamentos_venda (
                venda_id,
                codigo_forma_pagamento,
                valor,
                valor_base,
                percentual_acrescimo,
                valor_acrescimo
            ) VALUES (
                @VendaId,
                @CodigoFormaPagamento,
                @Valor,
                @ValorBase,
                @PercentualAcrescimo,
                @ValorAcrescimo
            );";

        public const string ObterPorId = @"
            SELECT 
                v.id, v.numero_sequencial, v.caixa_id, v.usuario_id, v.cliente_id,
                v.endereco_entrega, vu.codigo_aplicado AS voucher_codigo,
                vu.percentual_aplicado AS voucher_percentual,
                vu.categoria_descricao AS voucher_categoria_descricao,
                v.subtotal, v.desconto, v.acrescimo, v.total, v.status, v.data_hora
            FROM vendas v
            LEFT JOIN voucher_usos vu ON vu.venda_id = v.id
            WHERE v.id = @id;

            SELECT 
                id, venda_id, produto_id, quantidade, preco_unitario, preco_unitario_original,
                percentual_desconto_promocional, subtotal_item
            FROM itens_venda 
            WHERE venda_id = @id;

            SELECT 
                id, venda_id, codigo_forma_pagamento, valor,
                valor_base, percentual_acrescimo, valor_acrescimo
            FROM pagamentos_venda 
            WHERE venda_id = @id;";

        public const string ObterPorCaixaId = @"
            SELECT 
                v.id, v.numero_sequencial, v.caixa_id, v.usuario_id, v.cliente_id,
                v.endereco_entrega, vu.codigo_aplicado AS voucher_codigo,
                vu.percentual_aplicado AS voucher_percentual,
                vu.categoria_descricao AS voucher_categoria_descricao,
                v.subtotal, v.desconto, v.acrescimo, v.total, v.status, v.data_hora
            FROM vendas v
            LEFT JOIN voucher_usos vu ON vu.venda_id = v.id
            WHERE v.caixa_id = @caixaId
            ORDER BY v.id DESC;";

        public const string Cancelar = @"
            UPDATE vendas 
            SET status = 2 
            WHERE id = @id AND status = 1;";

        public const string ObterTotalVendasEmDinheiroPorCaixaId = @"
            SELECT COALESCE(SUM(pv.valor), 0.00)
            FROM vendas v
            INNER JOIN pagamentos_venda pv ON pv.venda_id = v.id
            WHERE v.caixa_id = @caixaId 
              AND v.status = 1 
              AND pv.codigo_forma_pagamento = '01';";
    }

    #endregion
}
