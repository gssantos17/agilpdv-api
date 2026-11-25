using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    ITransactionContext BeginTransaction();
    void Commit();
    void Rollback();
}
