using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class CategoriaRepository : ICategoriaRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CategoriaRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<Categoria>> ObterTodasAsync()
    {
        using var connection = _connectionFactory.CriarConexao();

        const string sql = @"
            SELECT 
                id,
                descricao
            FROM categorias
            ORDER BY descricao ASC;";

        return await connection.QueryAsync<Categoria>(sql);
    }

    public async Task<Categoria?> ObterPorIdAsync(long id)
    {
        const string sql = "SELECT id, descricao FROM categorias WHERE id = @Id;";
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QuerySingleOrDefaultAsync<Categoria>(sql, new { Id = id });
    }

    public async Task<bool> ExisteDescricaoAsync(string descricao, long? ignorarId = null)
    {
        const string sql = @"SELECT EXISTS (
            SELECT 1 FROM categorias
            WHERE UPPER(BTRIM(descricao)) = UPPER(BTRIM(@Descricao))
              AND (@IgnorarId IS NULL OR id <> @IgnorarId)
        );";
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<bool>(sql, new { Descricao = descricao, IgnorarId = ignorarId });
    }

    public async Task<bool> EstaEmUsoAsync(long id)
    {
        const string sql = @"SELECT
            EXISTS (SELECT 1 FROM produtos WHERE categoria_id = @Id)
            OR EXISTS (SELECT 1 FROM vouchers WHERE categoria_id = @Id)
            OR EXISTS (SELECT 1 FROM voucher_usos WHERE categoria_id = @Id);";
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
    }

    public async Task<long> CriarAsync(Categoria categoria)
    {
        const string sql = @"INSERT INTO categorias (descricao) VALUES (@Descricao) RETURNING id;";
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(sql, categoria);
    }

    public async Task AtualizarAsync(Categoria categoria)
    {
        const string sql = "UPDATE categorias SET descricao = @Descricao WHERE id = @Id;";
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(sql, categoria);
    }

    public async Task ExcluirAsync(long id)
    {
        const string sql = "DELETE FROM categorias WHERE id = @Id;";
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(sql, new { Id = id });
    }

    public async Task<bool> ExisteAsync(long id)
    {
        const string sql = "SELECT EXISTS(SELECT 1 FROM categorias WHERE id = @Id);";
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
    }
}
