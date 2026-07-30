using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class ClienteRepository : IClienteRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ClienteRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<long> CriarAsync(Cliente cliente)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(Queries.Criar, cliente);
    }

    public async Task<Cliente?> ObterPorIdAsync(long id)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<Cliente>(Queries.ObterPorId, new { id });
    }

    public async Task<Cliente?> ObterPorCpfCnpjAsync(string cpfCnpj)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<Cliente>(Queries.ObterPorCpfCnpj, new { cpfCnpj });
    }

    public async Task<IEnumerable<Cliente>> BuscarPorTermoAsync(string termo)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryAsync<Cliente>(Queries.BuscarPorTermo, new { Termo = $"%{termo}%" });
    }

    public async Task AtualizarAsync(Cliente cliente)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Queries.Atualizar, cliente);
    }

    public async Task<bool> AdicionarSaldoDevedorAsync(long id, decimal valor, IDbTransaction? transaction = null)
    {
        const string sql = Queries.AdicionarSaldoDevedor;
        var param = new { Id = id, Valor = valor };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(sql, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CreateConnection();
        var linhasAfetadas = await connection.ExecuteAsync(sql, param);
        return linhasAfetadas > 0;
    }

    public async Task<bool> SubtrairSaldoDevedorAsync(long id, decimal valor, IDbTransaction? transaction = null)
    {
        const string sql = Queries.SubtrairSaldoDevedor;
        var param = new { Id = id, Valor = valor };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(sql, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CreateConnection();
        var linhasAfetadas = await connection.ExecuteAsync(sql, param);
        return linhasAfetadas > 0;
    }

    #region Queries

    private static class Queries
    {
        public const string Criar = @"
            INSERT INTO clientes (
                nome,
                apelido,
                telefone,
                cpf_cnpj,
                limite_credito,
                saldo_devedor
            ) VALUES (
                @Nome,
                @Apelido,
                @Telefone,
                @CpfCnpj,
                @LimiteCredito,
                @SaldoDevedor
            )
            RETURNING id;";

        public const string ObterPorId = @"
            SELECT id, nome, apelido, telefone, cpf_cnpj, limite_credito, saldo_devedor, criado_em
            FROM clientes
            WHERE id = @id;";

        public const string ObterPorCpfCnpj = @"
            SELECT id, nome, apelido, telefone, cpf_cnpj, limite_credito, saldo_devedor, criado_em
            FROM clientes
            WHERE cpf_cnpj = @cpfCnpj;";

        public const string BuscarPorTermo = @"
            SELECT id, nome, apelido, telefone, cpf_cnpj, limite_credito, saldo_devedor, criado_em
            FROM clientes
            WHERE unaccent(nome) ILIKE unaccent(@Termo)
               OR unaccent(COALESCE(apelido, '')) ILIKE unaccent(@Termo)
               OR COALESCE(telefone, '') ILIKE @Termo
               OR COALESCE(cpf_cnpj, '') ILIKE @Termo
            ORDER BY nome ASC;";

        public const string Atualizar = @"
            UPDATE clientes SET
                nome = @Nome,
                apelido = @Apelido,
                telefone = @Telefone,
                cpf_cnpj = @CpfCnpj,
                limite_credito = @LimiteCredito
            WHERE id = @Id;";

        public const string AdicionarSaldoDevedor = @"
            UPDATE clientes 
            SET saldo_devedor = saldo_devedor + @Valor
            WHERE id = @Id;";

        public const string SubtrairSaldoDevedor = @"
            UPDATE clientes 
            SET saldo_devedor = saldo_devedor - @Valor
            WHERE id = @Id;";
    }

    #endregion
}