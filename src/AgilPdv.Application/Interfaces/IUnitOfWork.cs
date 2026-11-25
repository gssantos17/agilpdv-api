using System.Data;

namespace AgilPdv.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IDbTransaction BeginTransaction();
    void Commit();
    void Rollback();
}
