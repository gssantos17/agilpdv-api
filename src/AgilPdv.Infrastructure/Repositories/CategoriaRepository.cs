using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using System.Data;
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
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            SELECT 
                id,
                descricao
            FROM categorias
            ORDER BY descricao ASC;";

        return await connection.QueryAsync<Categoria>(sql);
    }

    public async Task<bool> ExisteAsync(long id)
    {
        const string sql = "SELECT EXISTS(SELECT 1 FROM categorias WHERE id = @Id);";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
    }
}