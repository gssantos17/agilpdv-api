using System.Data;

namespace AgilPdv.Domain.Interfaces;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}