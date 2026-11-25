using System.Data;

namespace AgilPdv.Infrastructure.Database;

public interface IDbConnectionFactory
{
    IDbConnection CriarConexao();
}
