using System;
using System.Data;
using AgilPdv.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AgilPdv.Infrastructure.Database;

public class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionString 'DefaultConnection' não foi encontrada no appsettings.json.");
    }

    public IDbConnection CriarConexao()
    {
        return new NpgsqlConnection(_connectionString);
    }
}
