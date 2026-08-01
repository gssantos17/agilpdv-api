using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;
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

    public async Task<long> CriarContaReceberAsync(ContaReceber conta, IDbTransaction? transaction = null)
    {
        if (transaction != null)
        {
            return await transaction.Connection!.ExecuteScalarAsync<long>(Queries.CriarContaReceber, conta, transaction);
        }

        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(Queries.CriarContaReceber, conta);
    }

    public async Task<ContaReceber?> ObterContaReceberPorIdAsync(long id, IDbTransaction? transaction = null)
    {
        if (transaction != null)
        {
            return await transaction.Connection!.QueryFirstOrDefaultAsync<ContaReceber>(Queries.ObterContaReceberPorId, new { id }, transaction);
        }

        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<ContaReceber>(Queries.ObterContaReceberPorId, new { id });
    }

    public async Task<IEnumerable<ContaReceber>> ObterContasReceberPorClienteAsync(long clienteId)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryAsync<ContaReceber>(Queries.ObterContasReceberPorCliente, new { clienteId });
    }

    public async Task<bool> AtualizarPagamentoContaReceberAsync(
        long id,
        decimal valorPago,
        StatusContaReceber status,
        DateTime? dataQuitacao,
        IDbTransaction? transaction = null)
    {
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

        using var connection = _connectionFactory.CreateConnection();
        var linhasAfetadas = await connection.ExecuteAsync(Queries.AtualizarPagamentoContaReceber, param);
        return linhasAfetadas > 0;
    }

    public async Task CancelarContasReceberPorVendaIdAsync(long vendaId, IDbTransaction transaction)
    {
        var param = new
        {
            VendaId = vendaId,
            StatusCancelado = (short)StatusContaReceber.Cancelada, // Alterado de Cancelada para Cancelado
            StatusPendente = (short)StatusContaReceber.Pendente
        };

        await transaction.Connection!.ExecuteAsync(Queries.CancelarContasReceberPorVendaId, param, transaction);
    }

    #endregion

    #region Contas a Pagar

    public async Task<long> CriarContaPagarAsync(ContaPagar conta, IDbTransaction? transaction = null)
    {
        if (transaction != null)
        {
            return await transaction.Connection!.ExecuteScalarAsync<long>(Queries.CriarContaPagar, conta, transaction);
        }

        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(Queries.CriarContaPagar, conta);
    }

    public async Task<ContaPagar?> ObterContaPagarPorIdAsync(long id, IDbTransaction? transaction = null)
    {
        var connection = transaction?.Connection ?? _connectionFactory.CreateConnection();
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

    public async Task<IEnumerable<ContaPagar>> ObterContasPagarPendentesAsync()
    {
        using var connection = _connectionFactory.CreateConnection();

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
        IDbTransaction? transaction = null)
    {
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

        using var connection = _connectionFactory.CreateConnection();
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
            WHERE id = @Id;";

        public const string CancelarContasReceberPorVendaId = @"
            UPDATE contas_a_receber 
            SET status = @StatusCancelado
            WHERE venda_id = @VendaId AND status = @StatusPendente;";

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