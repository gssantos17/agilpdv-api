using System.Data;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Infrastructure.Database;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly IDbConnectionFactory _connectionFactory;
    private IDbConnection? _connection;
    private IDbTransaction? _transaction;

    public UnitOfWork(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public ITransactionContext BeginTransaction()
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("Uma transação já foi iniciada para esta unidade de trabalho.");
        }

        _connection = _connectionFactory.CriarConexao();

        try
        {
            if (_connection.State != ConnectionState.Open)
            {
                _connection.Open();
            }

            _transaction = _connection.BeginTransaction();
            return new DbTransactionContext(_transaction);
        }
        catch
        {
            _connection.Dispose();
            _connection = null;
            throw;
        }
    }

    public void Commit()
    {
        ObterTransacaoAtiva().Commit();
    }

    public void Rollback()
    {
        ObterTransacaoAtiva().Rollback();
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _connection?.Dispose();
    }

    private IDbTransaction ObterTransacaoAtiva()
    {
        return _transaction
            ?? throw new InvalidOperationException("Nenhuma transação foi iniciada para esta unidade de trabalho.");
    }
}
