using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class FornecedorRepository : IFornecedorRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public FornecedorRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<long> CriarAsync(Fornecedor fornecedor, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            return await transaction.Connection!.ExecuteScalarAsync<long>(Queries.Criar, fornecedor, transaction);
        }

        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(Queries.Criar, fornecedor);
    }

    public async Task<Fornecedor?> ObterPorIdAsync(long id, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            return await transaction.Connection!.QueryFirstOrDefaultAsync<Fornecedor>(Queries.ObterPorId, new { id }, transaction);
        }

        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Fornecedor>(Queries.ObterPorId, new { id });
    }

    public async Task<Fornecedor?> ObterPorCnpjAsync(string cnpj)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Fornecedor>(Queries.ObterPorCnpj, new { cnpj });
    }

    public async Task<IEnumerable<Fornecedor>> ObterTodosAsync()
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<Fornecedor>(Queries.ObterTodos);
    }

    public async Task AtualizarAsync(Fornecedor fornecedor, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            await transaction.Connection!.ExecuteAsync(Queries.Atualizar, fornecedor, transaction);
            return;
        }

        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(Queries.Atualizar, fornecedor);
    }

    #region Queries

    private static class Queries
    {
        public const string Criar = @"
            INSERT INTO fornecedores (
                nome_fantasia,
                razao_social,
                contato_vendedor,
                telefone,
                cnpj,
                criado_em
            ) VALUES (
                @NomeFantasia,
                @RazaoSocial,
                @ContatoVendedor,
                @Telefone,
                @Cnpj,
                @CriadoEm
            )
            RETURNING id;";

        public const string ObterPorId = @"
            SELECT 
                id,
                nome_fantasia AS NomeFantasia,
                razao_social AS RazaoSocial,
                contato_vendedor AS ContatoVendedor,
                telefone,
                cnpj,
                criado_em AS CriadoEm
            FROM fornecedores
            WHERE id = @id;";

        public const string ObterPorCnpj = @"
            SELECT 
                id,
                nome_fantasia AS NomeFantasia,
                razao_social AS RazaoSocial,
                contato_vendedor AS ContatoVendedor,
                telefone,
                cnpj,
                criado_em AS CriadoEm
            FROM fornecedores
            WHERE cnpj = @cnpj;";

        public const string ObterTodos = @"
            SELECT 
                id,
                nome_fantasia AS NomeFantasia,
                razao_social AS RazaoSocial,
                contato_vendedor AS ContatoVendedor,
                telefone,
                cnpj,
                criado_em AS CriadoEm
            FROM fornecedores
            ORDER BY nome_fantasia ASC;";

        public const string Atualizar = @"
            UPDATE fornecedores SET
                nome_fantasia = @NomeFantasia,
                razao_social = @RazaoSocial,
                contato_vendedor = @ContatoVendedor,
                telefone = @Telefone,
                cnpj = @Cnpj
            WHERE id = @Id;";
    }

    #endregion
}
