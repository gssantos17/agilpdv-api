using System.Data;

namespace AgilPdv.Infrastructure.Interfaces;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}