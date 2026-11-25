using System.Data;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Infrastructure.Database;

internal sealed class DbTransactionContext : ITransactionContext
{
    public DbTransactionContext(IDbTransaction transaction)
    {
        Transaction = transaction;
    }

    public IDbTransaction Transaction { get; }

    public static IDbTransaction? Unwrap(ITransactionContext? transactionContext)
    {
        if (transactionContext is null)
        {
            return null;
        }

        if (transactionContext is DbTransactionContext dbTransactionContext)
        {
            return dbTransactionContext.Transaction;
        }

        throw new InvalidOperationException(
            "A transação recebida não foi criada pela infraestrutura de persistência.");
    }

    public static IDbTransaction UnwrapRequired(ITransactionContext transactionContext)
    {
        return Unwrap(transactionContext)
            ?? throw new InvalidOperationException("O contexto de transação é obrigatório.");
    }
}
