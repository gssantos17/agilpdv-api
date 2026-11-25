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
using AgilPdv.Platform.Abstractions.Paginacao;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class FinanceiroRepository : IFinanceiroRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public FinanceiroRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    #region Contas a Receber

    public async Task<bool> ClientePossuiContaVencidaEmAbertoAsync(long clienteId, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM contas_a_receber
                WHERE cliente_id = @clienteId
                  AND data_vencimento < CURRENT_DATE
                  AND status IN (1, 2)
            );
            """;
        if (transaction is not null)
            return await transaction.Connection!.ExecuteScalarAsync<bool>(sql, new { clienteId }, transaction);
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<bool>(sql, new { clienteId });
    }

    public async Task<long> CriarContaReceberAsync(ContaReceber conta, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            return await transaction.Connection!.ExecuteScalarAsync<long>(Queries.CriarContaReceber, conta, transaction);
        }

        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(Queries.CriarContaReceber, conta);
    }

    public async Task<ContaReceber?> ObterContaReceberPorIdAsync(long id, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            return await transaction.Connection!.QueryFirstOrDefaultAsync<ContaReceber>(Queries.ObterContaReceberPorId, new { id }, transaction);
        }

        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<ContaReceber>(Queries.ObterContaReceberPorId, new { id });
    }

    public async Task<IEnumerable<ContaReceber>> ObterContasReceberPorVendaIdAsync(long vendaId, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
            return await transaction.Connection!.QueryAsync<ContaReceber>(Queries.ObterContasReceberPorVendaId, new { vendaId }, transaction);

        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<ContaReceber>(Queries.ObterContasReceberPorVendaId, new { vendaId });
    }

    public async Task<ListaPaginada<ContaReceber>> ObterContasReceberPaginadasAsync(FinanceiroQueryParams queryParams)
    {
        var paginaAtual = queryParams.Pagina <= 0 ? 1 : queryParams.Pagina;
        var limite = queryParams.Limite <= 0 ? 20 : queryParams.Limite;
        limite = Math.Min(limite, 200);

        var parametros = new DynamicParameters();
        var filtros = new List<string>();

        if (queryParams.ClienteId.HasValue)
        {
            filtros.Add("car.cliente_id = @ClienteId");
            parametros.Add("@ClienteId", queryParams.ClienteId.Value);
        }

        if (queryParams.Status.HasValue)
        {
            filtros.Add("car.status = @Status");
            parametros.Add("@Status", queryParams.Status.Value);
        }

        if (queryParams.DataInicio.HasValue)
        {
            filtros.Add("car.data_vencimento >= @DataInicio");
            parametros.Add("@DataInicio", queryParams.DataInicio.Value);
        }

        if (queryParams.DataFim.HasValue)
        {
            filtros.Add("car.data_vencimento <= @DataFim");
            parametros.Add("@DataFim", queryParams.DataFim.Value.AddDays(1).Date);
        }

        if (!string.IsNullOrWhiteSpace(queryParams.Busca))
        {
            var termo = queryParams.Busca.Trim();
            filtros.Add("(car.descricao ILIKE @Busca OR CAST(car.id AS TEXT) ILIKE @Busca)");
            parametros.Add("@Busca", $"%{termo}%");
        }

        var whereClause = filtros.Count > 0 ? $"WHERE {string.Join(" AND ", filtros)}" : string.Empty;

        using var connection = _connectionFactory.CriarConexao();
        parametros.Add("@Limite", limite);
        parametros.Add("@Offset", (paginaAtual - 1) * limite);

        using var resultados = await connection.QueryMultipleAsync(
            $@"
                SELECT COUNT(*)::int
                FROM contas_a_receber car
                {whereClause};

                SELECT
                    car.id,
                    car.cliente_id AS ClienteId,
                    car.venda_id AS VendaId,
                    car.descricao AS Descricao,
                    car.valor_total AS ValorTotal,
                    car.valor_pago AS ValorPago,
                    car.status,
                    car.data_vencimento::timestamp AS DataVencimento,
                    car.data_quitacao AS DataQuitacao,
                    car.criado_em AS CriadoEm,
                    c.id AS Id,
                    c.nome AS Nome
                FROM contas_a_receber car
                INNER JOIN clientes c ON c.id = car.cliente_id
                {whereClause}
                ORDER BY car.data_vencimento ASC, car.id ASC
                LIMIT @Limite OFFSET @Offset;",
            parametros);

        var total = await resultados.ReadSingleAsync<int>();
        var itens = resultados.Read<ContaReceber, Cliente, ContaReceber>(
            (conta, cliente) =>
            {
                conta.Cliente = cliente;
                return conta;
            },
            splitOn: "Id").ToArray();

        return new ListaPaginada<ContaReceber>(itens, total, paginaAtual, limite);
    }

    public async Task<IEnumerable<ContaReceber>> ObterContasReceberPorClienteAsync(long clienteId)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<ContaReceber>(Queries.ObterContasReceberPorCliente, new { clienteId });
    }

    public async Task<bool> AtualizarPagamentoContaReceberAsync(
        long id,
        decimal valorPago,
        StatusContaReceber status,
        DateTime? dataQuitacao,
        ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var param = new
        {
            Id = id,
            ValorPago = valorPago,
            Status = (short)status,
            DataQuitacao = dataQuitacao
        };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(Queries.AtualizarPagamentoContaReceber, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.AtualizarPagamentoContaReceber, param);
        return linhasAfetadas > 0;
    }

    public async Task CancelarContasReceberPorVendaIdAsync(long vendaId, ITransactionContext transactionContext)
    {
        var transaction = DbTransactionContext.UnwrapRequired(transactionContext);
        var param = new
        {
            VendaId = vendaId,
            StatusCancelado = (short)StatusContaReceber.Cancelada,
            StatusPendente = (short)StatusContaReceber.Pendente
        };

        await transaction.Connection!.ExecuteAsync(Queries.CancelarContasReceberPorVendaId, param, transaction);
    }

    public async Task RegistrarMovimentacaoFinanceiraAsync(MovimentacaoFinanceira movimentacao, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var connection = transaction?.Connection ?? _connectionFactory.CriarConexao();
        var disposeConnection = transaction == null;

        try
        {
            await connection.ExecuteAsync(Queries.RegistrarMovimentacaoFinanceira, new
            {
                TipoConta = movimentacao.TipoConta,
                ContaId = movimentacao.ContaId,
                TipoEvento = movimentacao.TipoEvento,
                Valor = movimentacao.Valor,
                Observacao = movimentacao.Observacao,
                UsuarioId = movimentacao.UsuarioId,
                SaldoAnterior = movimentacao.SaldoAnterior,
                SaldoPosterior = movimentacao.SaldoPosterior,
                StatusAnterior = movimentacao.StatusAnterior,
                StatusPosterior = movimentacao.StatusPosterior,
                DataHora = movimentacao.DataHora,
                Metadata = movimentacao.Metadata
            }, transaction);
        }
        finally
        {
            if (disposeConnection) connection.Dispose();
        }
    }

    public async Task<IEnumerable<MovimentacaoFinanceira>> ObterHistoricoFinanceiroAsync(short tipoConta, long contaId)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<MovimentacaoFinanceira>(Queries.ObterHistoricoFinanceiro, new
        {
            TipoConta = tipoConta,
            ContaId = contaId
        });
    }

    #endregion

    #region Contas a Pagar

    public async Task<long> CriarContaPagarAsync(ContaPagar conta, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        if (transaction != null)
        {
            return await transaction.Connection!.ExecuteScalarAsync<long>(Queries.CriarContaPagar, conta, transaction);
        }

        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(Queries.CriarContaPagar, conta);
    }

    public async Task<ContaPagar?> ObterContaPagarPorIdAsync(long id, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var connection = transaction?.Connection ?? _connectionFactory.CriarConexao();
        var disposeConnection = transaction == null;

        try
        {
            var result = await connection.QueryAsync<ContaPagar, Fornecedor, ContaPagar>(
                Queries.ObterContaPagarPorId,
                (conta, fornecedor) =>
                {
                    conta.Fornecedor = fornecedor;
                    return conta;
                },
                new { id },
                transaction: transaction,
                splitOn: "FornecedorIdSql"
            );

            return result.FirstOrDefault();
        }
        finally
        {
            if (disposeConnection) connection.Dispose();
        }
    }

    public async Task<ListaPaginada<ContaPagar>> ObterContasPagarPaginadasAsync(FinanceiroQueryParams queryParams)
    {
        var paginaAtual = queryParams.Pagina <= 0 ? 1 : queryParams.Pagina;
        var limite = queryParams.Limite <= 0 ? 20 : queryParams.Limite;
        limite = Math.Min(limite, 200);

        var parametros = new DynamicParameters();
        var filtros = new List<string>();

        if (queryParams.FornecedorId.HasValue)
        {
            filtros.Add("cp.fornecedor_id = @FornecedorId");
            parametros.Add("@FornecedorId", queryParams.FornecedorId.Value);
        }

        if (queryParams.Status.HasValue)
        {
            filtros.Add("cp.status = @Status");
            parametros.Add("@Status", queryParams.Status.Value);
        }

        if (queryParams.DataInicio.HasValue)
        {
            filtros.Add("cp.data_vencimento >= @DataInicio");
            parametros.Add("@DataInicio", queryParams.DataInicio.Value);
        }

        if (queryParams.DataFim.HasValue)
        {
            filtros.Add("cp.data_vencimento <= @DataFim");
            parametros.Add("@DataFim", queryParams.DataFim.Value.AddDays(1).Date);
        }

        if (!string.IsNullOrWhiteSpace(queryParams.Busca))
        {
            var termo = queryParams.Busca.Trim();
            filtros.Add("(cp.descricao ILIKE @Busca OR CAST(cp.id AS TEXT) ILIKE @Busca)");
            parametros.Add("@Busca", $"%{termo}%");
        }

        var whereClause = filtros.Count > 0 ? $"WHERE {string.Join(" AND ", filtros)}" : string.Empty;

        using var connection = _connectionFactory.CriarConexao();
        parametros.Add("@Limite", limite);
        parametros.Add("@Offset", (paginaAtual - 1) * limite);

        using var resultados = await connection.QueryMultipleAsync(
            $@"
                SELECT COUNT(*)::int
                FROM contas_a_pagar cp
                {whereClause};

                SELECT 
                    cp.id,
                    cp.fornecedor_id AS FornecedorId,
                    cp.caixa_id AS CaixaId,
                    cp.descricao,
                    cp.valor,
                    cp.data_vencimento::timestamp AS DataVencimento,
                    cp.data_pagamento AS DataPagamento,
                    cp.status,
                    cp.origem_pagamento AS OrigemPagamento,
                    cp.criado_em AS CriadoEm,
                    f.id AS FornecedorIdSql,
                    f.nome_fantasia AS NomeFantasia
                FROM contas_a_pagar cp
                LEFT JOIN fornecedores f ON f.id = cp.fornecedor_id
                {whereClause}
                ORDER BY cp.data_vencimento ASC, cp.id ASC
                LIMIT @Limite OFFSET @Offset;",
            parametros);

        var total = await resultados.ReadSingleAsync<int>();
        var itens = resultados.Read<ContaPagar, Fornecedor, ContaPagar>(
            (conta, fornecedor) =>
            {
                conta.Fornecedor = fornecedor;
                return conta;
            },
            splitOn: "FornecedorIdSql").ToArray();

        return new ListaPaginada<ContaPagar>(itens, total, paginaAtual, limite);
    }

    public async Task<IEnumerable<ContaPagar>> ObterContasPagarPendentesAsync()
    {
        using var connection = _connectionFactory.CriarConexao();

        return await connection.QueryAsync<ContaPagar, Fornecedor, ContaPagar>(
            Queries.ObterContasPagarPendentes,
            (conta, fornecedor) =>
            {
                conta.Fornecedor = fornecedor;
                return conta;
            },
            new { StatusPendente = (short)StatusContaPagar.Pendente },
            splitOn: "FornecedorIdSql"
        );
    }

    public async Task<bool> BaixarContaPagarAsync(
        long id,
        StatusContaPagar status,
        DateTime dataPagamento,
        ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var param = new
        {
            Id = id,
            Status = (short)status,
            DataPagamento = dataPagamento
        };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(Queries.BaixarContaPagar, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.BaixarContaPagar, param);
        return linhasAfetadas > 0;
    }

    #endregion

    #region Queries

    private static class Queries
    {
        public const string CriarContaReceber = @"
            INSERT INTO contas_a_receber (
                cliente_id,
                venda_id,
                descricao,
                valor_total,
                valor_pago,
                status,
                data_vencimento,
                data_quitacao,
                criado_em
            ) VALUES (
                @ClienteId,
                @VendaId,
                @Descricao,
                @ValorTotal,
                @ValorPago,
                @Status,
                @DataVencimento,
                @DataQuitacao,
                @CriadoEm
            )
            RETURNING id;";

        public const string ObterContaReceberPorId = @"
            SELECT 
                id,
                cliente_id AS ClienteId,
                venda_id AS VendaId,
                descricao AS Descricao,
                valor_total AS ValorTotal,
                valor_pago AS ValorPago,
                status,
                data_vencimento::timestamp AS DataVencimento,
                data_quitacao AS DataQuitacao,
                criado_em AS CriadoEm
            FROM contas_a_receber
            WHERE id = @id;";

        public const string ObterContasReceberPorCliente = @"
            SELECT 
                id,
                cliente_id AS ClienteId,
                venda_id AS VendaId,
                descricao AS Descricao,
                valor_total AS ValorTotal,
                valor_pago AS ValorPago,
                status,
                data_vencimento::timestamp AS DataVencimento,
                data_quitacao AS DataQuitacao,
                criado_em AS CriadoEm
            FROM contas_a_receber
            WHERE cliente_id = @clienteId
            ORDER BY data_vencimento ASC;";

        public const string AtualizarPagamentoContaReceber = @"
            UPDATE contas_a_receber
            SET valor_pago = @ValorPago,
                status = @Status,
                data_quitacao = @DataQuitacao
            WHERE id = @Id
              AND status IN (1, 2);";

        public const string CancelarContasReceberPorVendaId = @"
            UPDATE contas_a_receber 
            SET status = @StatusCancelado
            WHERE venda_id = @VendaId AND status = @StatusPendente;";

        public const string ObterContasReceberPorVendaId = @"
            SELECT
                id,
                cliente_id AS ClienteId,
                venda_id AS VendaId,
                descricao AS Descricao,
                valor_total AS ValorTotal,
                valor_pago AS ValorPago,
                status,
                data_vencimento::timestamp AS DataVencimento,
                data_quitacao AS DataQuitacao,
                criado_em AS CriadoEm
            FROM contas_a_receber
            WHERE venda_id = @vendaId
            ORDER BY id
            FOR UPDATE;";

        public const string RegistrarMovimentacaoFinanceira = @"
            INSERT INTO movimentacoes_financeiras (
                tipo_conta,
                conta_id,
                tipo_evento,
                valor,
                observacao,
                usuario_id,
                saldo_anterior,
                saldo_posterior,
                status_anterior,
                status_posterior,
                data_hora,
                metadata
            ) VALUES (
                @TipoConta,
                @ContaId,
                @TipoEvento,
                @Valor,
                @Observacao,
                @UsuarioId,
                @SaldoAnterior,
                @SaldoPosterior,
                @StatusAnterior,
                @StatusPosterior,
                @DataHora,
                CAST(@Metadata AS jsonb)
            );";

        public const string ObterHistoricoFinanceiro = @"
            SELECT
                id,
                tipo_conta AS TipoConta,
                conta_id AS ContaId,
                tipo_evento AS TipoEvento,
                valor AS Valor,
                observacao AS Observacao,
                usuario_id AS UsuarioId,
                saldo_anterior AS SaldoAnterior,
                saldo_posterior AS SaldoPosterior,
                status_anterior AS StatusAnterior,
                status_posterior AS StatusPosterior,
                data_hora AS DataHora,
                metadata AS Metadata
            FROM movimentacoes_financeiras
            WHERE tipo_conta = @TipoConta
              AND conta_id = @ContaId
            ORDER BY data_hora DESC;";

        public const string CriarContaPagar = @"
            INSERT INTO contas_a_pagar (
                fornecedor_id,
                caixa_id,
                descricao,
                valor,
                data_vencimento,
                data_pagamento,
                status,
                origem_pagamento,
                criado_em
            ) VALUES (
                @FornecedorId,
                @CaixaId,
                @Descricao,
                @Valor,
                @DataVencimento,
                @DataPagamento,
                @Status,
                @OrigemPagamento,
                @CriadoEm
            )
            RETURNING id;";

        public const string ObterContaPagarPorId = @"
            SELECT 
                cp.id,
                cp.fornecedor_id AS FornecedorId,
                cp.caixa_id AS CaixaId,
                cp.descricao,
                cp.valor,
                cp.data_vencimento::timestamp AS DataVencimento,
                cp.data_pagamento AS DataPagamento,
                cp.status,
                cp.origem_pagamento AS OrigemPagamento,
                cp.criado_em AS CriadoEm,
                f.id AS FornecedorIdSql,
                f.nome_fantasia AS NomeFantasia
            FROM contas_a_pagar cp
            LEFT JOIN fornecedores f ON f.id = cp.fornecedor_id
            WHERE cp.id = @id;";

        public const string ObterContasPagarPendentes = @"
            SELECT 
                cp.id,
                cp.fornecedor_id AS FornecedorId,
                cp.caixa_id AS CaixaId,
                cp.descricao,
                cp.valor,
                cp.data_vencimento::timestamp AS DataVencimento,
                cp.data_pagamento AS DataPagamento,
                cp.status,
                cp.origem_pagamento AS OrigemPagamento,
                cp.criado_em AS CriadoEm,
                f.id AS FornecedorIdSql,
                f.nome_fantasia AS NomeFantasia
            FROM contas_a_pagar cp
            LEFT JOIN fornecedores f ON f.id = cp.fornecedor_id
            WHERE cp.status = @StatusPendente
            ORDER BY cp.data_vencimento ASC;";

        public const string BaixarContaPagar = @"
            UPDATE contas_a_pagar
            SET status = @Status,
                data_pagamento = @DataPagamento
            WHERE id = @Id;";
    }

    #endregion
}
