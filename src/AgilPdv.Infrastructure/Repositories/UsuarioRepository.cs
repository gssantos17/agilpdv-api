using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public UsuarioRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<long> CriarAsync(Usuario usuario)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(Queries.Criar, usuario);
    }

    public async Task<Usuario?> ObterPorIdAsync(long id)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Usuario>(Queries.ObterPorId, new { id });
    }

    public async Task<Usuario?> ObterPorLoginAsync(string login)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Usuario>(Queries.ObterPorLogin, new { login });
    }

    public async Task<IEnumerable<Usuario>> ObterTodosAsync()
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<Usuario>(Queries.ObterTodos);
    }

    public async Task AtualizarAsync(Usuario usuario)
    {
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(Queries.Atualizar, usuario);
    }

    public async Task<bool> AlterarSenhaAsync(long id, string novaSenhaHash)
    {
        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.AlterarSenha, new
        {
            Id = id,
            SenhaHash = novaSenhaHash,
            AtualizadoEm = DateTime.UtcNow
        });

        return linhasAfetadas > 0;
    }

    public async Task<bool> AlterarStatusAsync(long id, bool ativo)
    {
        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.AlterarStatus, new
        {
            Id = id,
            Ativo = ativo,
            AtualizadoEm = DateTime.UtcNow
        });

        return linhasAfetadas > 0;
    }

    #region Queries

    private static class Queries
    {
        public const string Criar = @"
            INSERT INTO usuarios (
                nome,
                login,
                senha_hash,
                perfil,
                ativo,
                criado_em
            ) VALUES (
                @Nome,
                @Login,
                @SenhaHash,
                @Perfil,
                @Ativo,
                @CriadoEm
            )
            RETURNING id;";

        public const string ObterPorId = @"
            SELECT 
                id,
                nome,
                login,
                senha_hash AS SenhaHash,
                perfil,
                ativo,
                criado_em AS CriadoEm,
                atualizado_em AS AtualizadoEm
            FROM usuarios
            WHERE id = @id;";

        public const string ObterPorLogin = @"
            SELECT 
                id,
                nome,
                login,
                senha_hash AS SenhaHash,
                perfil,
                ativo,
                criado_em AS CriadoEm,
                atualizado_em AS AtualizadoEm
            FROM usuarios
            WHERE LOWER(login) = LOWER(@login);";

        public const string ObterTodos = @"
            SELECT 
                id,
                nome,
                login,
                perfil,
                ativo,
                criado_em AS CriadoEm,
                atualizado_em AS AtualizadoEm
            FROM usuarios
            ORDER BY nome ASC;";

        public const string Atualizar = @"
            UPDATE usuarios SET
                nome = @Nome,
                login = @Login,
                perfil = @Perfil,
                atualizado_em = @AtualizadoEm
            WHERE id = @Id;";

        public const string AlterarSenha = @"
            UPDATE usuarios SET
                senha_hash = @SenhaHash,
                atualizado_em = @AtualizadoEm
            WHERE id = @Id;";

        public const string AlterarStatus = @"
            UPDATE usuarios SET
                ativo = @Ativo,
                atualizado_em = @AtualizadoEm
            WHERE id = @Id;";
    }

    #endregion
}
