using System.Data;
using Microsoft.Extensions.Configuration;
using Npgsql;
using AgilPdv.Infrastructure.Interfaces;
using System;

namespace AgilPdv.Infrastructure.Database;

public class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionString 'DefaultConnection' não foi encontrada no appsettings.json.");
    }

    public IDbConnection CreateConnection()
    {
        return new NpgsqlConnection(_connectionString);
    }
}