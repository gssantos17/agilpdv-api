using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Domain.QueryParams;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class ClienteRepository : IClienteRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ClienteRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<long> CriarAsync(Cliente cliente, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            return await transaction.Connection!.ExecuteScalarAsync<long>(Queries.Criar, cliente, transaction);
        }

        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(Queries.Criar, cliente);
    }

    public async Task<Cliente?> ObterPorIdAsync(long id, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            return await transaction.Connection!.QueryFirstOrDefaultAsync<Cliente>(Queries.ObterPorId, new { id }, transaction);
        }

        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Cliente>(Queries.ObterPorId, new { id });
    }

    public async Task<Cliente?> ObterPorCpfCnpjAsync(string cpfCnpj, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            return await transaction.Connection!.QueryFirstOrDefaultAsync<Cliente>(Queries.ObterPorCpfCnpj, new { CpfCnpj = cpfCnpj }, transaction);
        }

        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Cliente>(Queries.ObterPorCpfCnpj, new { CpfCnpj = cpfCnpj });
    }

    public async Task<IEnumerable<Cliente>> ObterPorIdsAsync(IEnumerable<long> ids, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (ids == null || !ids.Any())
            return Enumerable.Empty<Cliente>();

        var connection = transaction?.Connection ?? _connectionFactory.CriarConexao();
        var disposeConnection = transaction == null;

        try
        {
            return await connection.QueryAsync<Cliente>(
                Queries.ObterPorIds,
                new { ids = ids.ToArray() },
                transaction: transaction
            );
        }
        finally
        {
            if (disposeConnection) connection.Dispose();
        }
    }

    public async Task<IEnumerable<Cliente>> ObterTodosAsync()
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<Cliente>(Queries.ObterTodos);
    }

    public async Task<(IEnumerable<Cliente> Itens, int TotalRegistros)> ObterTodosAsync(ClienteQueryParams queryParams)
    {
        using var connection = _connectionFactory.CriarConexao();
        var offset = (queryParams.Pagina - 1) * queryParams.Limite;

        using var multi = await connection.QueryMultipleAsync(Queries.ObterTodosPaginado, new
        {
            TamanhoPagina = queryParams.Limite,
            Offset = offset,
            Nome = string.IsNullOrWhiteSpace(queryParams.Nome) ? null : $"%{queryParams.Nome}%",
            CpfCnpj = string.IsNullOrWhiteSpace(queryParams.CpfCnpj) ? null : $"%{queryParams.CpfCnpj}%",
            Telefone = string.IsNullOrWhiteSpace(queryParams.Telefone) ? null : $"%{queryParams.Telefone}%"
        });

        var itens = await multi.ReadAsync<Cliente>();
        var totalRegistros = await multi.ReadFirstAsync<int>();

        return (itens, totalRegistros);
    }

    public async Task<IEnumerable<Cliente>> BuscarPorTermoAsync(string termo)
    {
        using var connection = _connectionFactory.CriarConexao();
        var termoBusca = $"%{termo}%";
        return await connection.QueryAsync<Cliente>(Queries.BuscarPorTermo, new { Termo = termoBusca });
    }

    public async Task<(IEnumerable<MovimentacaoSaldoCliente> Itens, int TotalRegistros)> ObterMovimentacoesSaldoAsync(long clienteId, int pagina = 1, int limite = 20)
    {
        using var connection = _connectionFactory.CriarConexao();
        var offset = (pagina - 1) * limite;

        using var multi = await connection.QueryMultipleAsync(Queries.ObterMovimentacoesSaldoPaginado, new
        {
            ClienteId = clienteId,
            TamanhoPagina = limite,
            Offset = offset
        });

        var itens = await multi.ReadAsync<MovimentacaoSaldoCliente>();
        var totalRegistros = await multi.ReadFirstAsync<int>();

        return (itens, totalRegistros);
    }

    public async Task<(IEnumerable<MovimentacaoSaldoCliente> Itens, int TotalRegistros)> ObterMovimentacoesAsync(AgilPdv.Domain.QueryParams.MovimentacaoQueryParams queryParams)
    {
        using var connection = _connectionFactory.CriarConexao();
        var offset = (queryParams.Pagina - 1) * queryParams.Limite;

        using var multi = await connection.QueryMultipleAsync(Queries.ObterMovimentacoesPaginado, new
        {
            ClienteId = queryParams.ClienteId,
            UsuarioId = queryParams.UsuarioId,
            Tipo = queryParams.Tipo,
            DataInicio = queryParams.DataInicio,
            DataFim = queryParams.DataFim,
            TamanhoPagina = queryParams.Limite,
            Offset = offset
        });

        var itens = await multi.ReadAsync<MovimentacaoSaldoCliente>();
        var totalRegistros = await multi.ReadFirstAsync<int>();

        return (itens, totalRegistros);
    }

    public async Task<bool> AtualizarAsync(Cliente cliente, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(Queries.Atualizar, cliente, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.Atualizar, cliente);
        return linhasAfetadas > 0;
    }

    public async Task<bool> AtualizarSaldoDevedorAsync(long clienteId, decimal novoSaldo, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var param = new { Id = clienteId, Saldo = novoSaldo };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(Queries.AtualizarSaldoDevedor, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.AtualizarSaldoDevedor, param);
        return linhasAfetadas > 0;
    }

    public async Task RegistrarMovimentacaoSaldoAsync(
        long clienteId,
        long usuarioId,
        decimal valor,
        TipoMovimentacaoSaldo tipo,
        string? observacao,
        decimal saldoAnterior,
        decimal saldoPosterior,
        ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var connection = transaction?.Connection ?? _connectionFactory.CriarConexao();
        var disposeConnection = transaction == null;

        try
        {
            await connection.ExecuteAsync(Queries.RegistrarMovimentacaoSaldo, new
            {
                ClienteId = clienteId,
                UsuarioId = usuarioId,
                Tipo = (short)tipo,
                Valor = valor,
                Observacao = observacao,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoPosterior,
                DataHora = DateTime.UtcNow
            }, transaction);
        }
        finally
        {
            if (disposeConnection) connection.Dispose();
        }
    }

    public async Task<bool> AdicionarSaldoDevedorAsync(long clienteId, decimal valor, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var param = new { Id = clienteId, Valor = valor };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(Queries.AdicionarSaldoDevedor, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.AdicionarSaldoDevedor, param);
        return linhasAfetadas > 0;
    }

    public async Task<bool> SubtrairSaldoDevedorAsync(long clienteId, decimal valor, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var param = new { Id = clienteId, Valor = valor };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(Queries.SubtrairSaldoDevedor, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.SubtrairSaldoDevedor, param);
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
            SELECT 
                id, 
                nome, 
                apelido, 
                telefone, 
                cpf_cnpj AS CpfCnpj, 
                limite_credito AS LimiteCredito, 
                saldo_devedor AS SaldoDevedor, 
                criado_em AS CriadoEm
            FROM clientes
            WHERE id = @id;";

        public const string ObterPorCpfCnpj = @"
            SELECT 
                id, 
                nome, 
                apelido, 
                telefone, 
                cpf_cnpj AS CpfCnpj, 
                limite_credito AS LimiteCredito, 
                saldo_devedor AS SaldoDevedor, 
                criado_em AS CriadoEm
            FROM clientes
            WHERE cpf_cnpj = @CpfCnpj;";

        public const string ObterPorIds = @"
            SELECT 
                id,
                nome,
                apelido,
                telefone,
                cpf_cnpj AS CpfCnpj,
                limite_credito AS LimiteCredito,
                saldo_devedor AS SaldoDevedor,
                criado_em AS CriadoEm
            FROM clientes
            WHERE id = ANY(@ids);";

        public const string ObterTodos = @"
            SELECT 
                id, 
                nome, 
                apelido, 
                telefone, 
                cpf_cnpj AS CpfCnpj, 
                limite_credito AS LimiteCredito, 
                saldo_devedor AS SaldoDevedor, 
                criado_em AS CriadoEm
            FROM clientes
            ORDER BY nome ASC;";

        public const string ObterTodosPaginado = @"
            SELECT 
                id,
                nome,
                apelido,
                telefone,
                cpf_cnpj AS CpfCnpj,
                limite_credito AS LimiteCredito,
                saldo_devedor AS SaldoDevedor,
                criado_em AS CriadoEm
            FROM clientes
            WHERE (@Nome IS NULL OR nome ILIKE @Nome)
              AND (@CpfCnpj IS NULL OR cpf_cnpj ILIKE @CpfCnpj)
              AND (@Telefone IS NULL OR telefone ILIKE @Telefone)
            ORDER BY nome ASC
            LIMIT @TamanhoPagina OFFSET @Offset;

            SELECT COUNT(*)
            FROM clientes
            WHERE (@Nome IS NULL OR nome ILIKE @Nome)
              AND (@CpfCnpj IS NULL OR cpf_cnpj ILIKE @CpfCnpj)
              AND (@Telefone IS NULL OR telefone ILIKE @Telefone);";

        public const string BuscarPorTermo = @"
            SELECT 
                id, 
                nome, 
                apelido, 
                telefone, 
                cpf_cnpj AS CpfCnpj, 
                limite_credito AS LimiteCredito, 
                saldo_devedor AS SaldoDevedor, 
                criado_em AS CriadoEm
            FROM clientes
            WHERE unaccent(nome) ILIKE unaccent(@Termo)
               OR unaccent(COALESCE(apelido, '')) ILIKE unaccent(@Termo)
               OR COALESCE(telefone, '') ILIKE @Termo
               OR COALESCE(cpf_cnpj, '') ILIKE @Termo
            ORDER BY nome ASC;";

        public const string ObterMovimentacoesSaldoPaginado = @"
            SELECT
                id,
                cliente_id AS ClienteId,
                usuario_id AS UsuarioId,
                tipo AS Tipo,
                valor AS Valor,
                observacao AS Observacao,
                saldo_anterior AS SaldoAnterior,
                saldo_posterior AS SaldoPosterior,
                data_hora AS DataHora
            FROM movimentacoes_saldo_cliente
            WHERE cliente_id = @ClienteId
            ORDER BY data_hora DESC
            LIMIT @TamanhoPagina OFFSET @Offset;

            SELECT COUNT(*)
            FROM movimentacoes_saldo_cliente
            WHERE cliente_id = @ClienteId;";

        public const string ObterMovimentacoesPaginado = @"
                        SELECT
                                id,
                                cliente_id AS ClienteId,
                                usuario_id AS UsuarioId,
                                tipo AS Tipo,
                                valor AS Valor,
                                observacao AS Observacao,
                                saldo_anterior AS SaldoAnterior,
                                saldo_posterior AS SaldoPosterior,
                                data_hora AS DataHora
                        FROM movimentacoes_saldo_cliente
                        WHERE (@ClienteId IS NULL OR cliente_id = @ClienteId)
                            AND (@UsuarioId IS NULL OR usuario_id = @UsuarioId)
                            AND (@Tipo IS NULL OR tipo = @Tipo)
                            AND (@DataInicio IS NULL OR data_hora >= @DataInicio)
                            AND (@DataFim IS NULL OR data_hora <= @DataFim)
                        ORDER BY data_hora DESC
                        LIMIT @TamanhoPagina OFFSET @Offset;

                        SELECT COUNT(*)
                        FROM movimentacoes_saldo_cliente
                        WHERE (@ClienteId IS NULL OR cliente_id = @ClienteId)
                            AND (@UsuarioId IS NULL OR usuario_id = @UsuarioId)
                            AND (@Tipo IS NULL OR tipo = @Tipo)
                            AND (@DataInicio IS NULL OR data_hora >= @DataInicio)
                            AND (@DataFim IS NULL OR data_hora <= @DataFim);";

        public const string Atualizar = @"
            UPDATE clientes SET
                nome = @Nome,
                apelido = @Apelido,
                telefone = @Telefone,
                cpf_cnpj = @CpfCnpj,
                limite_credito = @LimiteCredito
            WHERE id = @Id;";

        public const string AtualizarSaldoDevedor = @"
            UPDATE clientes
            SET saldo_devedor = @Saldo
            WHERE id = @Id;";

        public const string AdicionarSaldoDevedor = @"
            UPDATE clientes 
            SET saldo_devedor = saldo_devedor + @Valor
            WHERE id = @Id
              AND limite_credito > 0
              AND saldo_devedor + @Valor <= limite_credito;";

        public const string SubtrairSaldoDevedor = @"
            UPDATE clientes 
            SET saldo_devedor = GREATEST(0, saldo_devedor - @Valor)
            WHERE id = @Id;";

        public const string RegistrarMovimentacaoSaldo = @"
            INSERT INTO movimentacoes_saldo_cliente (
                cliente_id,
                usuario_id,
                tipo,
                valor,
                observacao,
                saldo_anterior,
                saldo_posterior,
                data_hora
            ) VALUES (
                @ClienteId,
                @UsuarioId,
                @Tipo,
                @Valor,
                @Observacao,
                @SaldoAnterior,
                @SaldoPosterior,
                @DataHora
            );";
    }
    #endregion
}
