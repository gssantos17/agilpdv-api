using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class EstoqueRepository : IEstoqueRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public EstoqueRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task RegistrarMovimentacaoAsync(MovimentacaoEstoque movimentacao, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var connection = transaction?.Connection ?? _connectionFactory.CriarConexao();

        const string sql = @"
            INSERT INTO movimentacoes_estoque 
            (produto_id, usuario_id, tipo, quantidade, novo_preco_custo, novo_preco_venda, observacao, data_hora)
            VALUES 
            (@ProdutoId, @UsuarioId, @Tipo, @Quantidade, @NovoPrecoCusto, @NovoPrecoVenda, @Observacao, @DataHora);";

        await connection.ExecuteAsync(sql, new
        {
            movimentacao.ProdutoId,
            movimentacao.UsuarioId,
            Tipo = (short)movimentacao.Tipo,
            movimentacao.Quantidade,
            movimentacao.NovoPrecoCusto,
            movimentacao.NovoPrecoVenda,
            movimentacao.Observacao,
            DataHora = movimentacao.DataHora == default ? DateTime.UtcNow : movimentacao.DataHora
        }, transaction);
    }

    public async Task<IEnumerable<MovimentacaoEstoque>> ObterPorProdutoIdAsync(long produtoId)
    {
        using var connection = _connectionFactory.CriarConexao();

        const string sql = @"
            SELECT id, produto_id, usuario_id, tipo, quantidade, novo_preco_custo, novo_preco_venda, observacao, data_hora
            FROM movimentacoes_estoque
            WHERE produto_id = @ProdutoId
            ORDER BY data_hora DESC;";

        return await connection.QueryAsync<MovimentacaoEstoque>(sql, new { ProdutoId = produtoId });
    }
}
