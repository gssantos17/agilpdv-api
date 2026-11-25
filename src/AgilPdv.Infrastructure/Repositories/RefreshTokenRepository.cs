namespace AgilPdv.Infrastructure.Repositories;

using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RefreshTokenRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task CriarAsync(RefreshToken token)
    {
        const string sql = @"
            INSERT INTO refresh_tokens (usuario_id, token, data_expiracao, revogado, criado_em)
            VALUES (@UsuarioId, @Token, @DataExpiracao, @Revogado, @CriadoEm);";

        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(sql, token);
    }

    public async Task<RefreshToken?> ObterPorTokenAsync(string token)
    {
        const string sql = @"
            SELECT id AS Id, 
                   usuario_id AS UsuarioId, 
                   token AS Token, 
                   data_expiracao AS DataExpiracao, 
                   revogado AS Revogado, 
                   criado_em AS CriadoEm
            FROM refresh_tokens 
            WHERE token = @Token;";

        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<RefreshToken>(sql, new { Token = token });
    }

    public async Task AtualizarAsync(RefreshToken token)
    {
        const string sql = @"
            UPDATE refresh_tokens 
            SET revogado = @Revogado, 
                data_expiracao = @DataExpiracao 
            WHERE token = @Token;";

        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(sql, token);
    }
}
