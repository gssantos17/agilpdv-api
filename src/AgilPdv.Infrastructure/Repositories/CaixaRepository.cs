using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class CaixaRepository : ICaixaRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CaixaRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Caixa?> ObterPorIdAsync(long id)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            SELECT 
                id AS Id,
                usuario_id AS UsuarioId,
                data_abertura AS DataAbertura,
                data_fechamento AS DataFechamento,
                valor_abertura AS ValorAbertura,
                valor_fechamento_calculado AS ValorFechamentoCalculado,
                valor_fechamento_informado AS ValorFechamentoInformado,
                diferenca AS Diferenca,
                status AS Status
            FROM caixas 
            WHERE id = @Id;";

        return await connection.QueryFirstOrDefaultAsync<Caixa>(sql, new { Id = id });
    }

    public async Task<Caixa?> ObterAbertoPorUsuarioAsync(long usuarioId)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            SELECT 
                id AS Id,
                usuario_id AS UsuarioId,
                data_abertura AS DataAbertura,
                data_fechamento AS DataFechamento,
                valor_abertura AS ValorAbertura,
                valor_fechamento_calculado AS ValorFechamentoCalculado,
                valor_fechamento_informado AS ValorFechamentoInformado,
                diferenca AS Diferenca,
                status AS Status
            FROM caixas 
            WHERE usuario_id = @UsuarioId 
              AND status = @Status
            ORDER BY id DESC 
            LIMIT 1;";

        return await connection.QueryFirstOrDefaultAsync<Caixa>(sql, new
        {
            UsuarioId = usuarioId,
            Status = (short)StatusCaixa.Aberto
        });
    }

    public async Task<long> AbrirAsync(Caixa caixa)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            INSERT INTO caixas (usuario_id, data_abertura, valor_abertura, status)
            VALUES (@UsuarioId, @DataAbertura, @ValorAbertura, @Status)
            RETURNING id;";

        return await connection.ExecuteScalarAsync<long>(sql, new
        {
            caixa.UsuarioId,
            caixa.DataAbertura,
            caixa.ValorAbertura,
            Status = (short)caixa.Status
        });
    }

    public async Task FecharAsync(Caixa caixa)
    {
        const string sql = @"
            UPDATE caixas
            SET 
                data_fechamento = @DataFechamento,
                valor_fechamento_calculado = @ValorFechamentoCalculado,
                valor_fechamento_informado = @ValorFechamentoInformado,
                diferenca = @Diferenca,
                status = @Status
            WHERE id = @Id;";

        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(sql, caixa);
    }

    public async Task<long> AdicionarMovimentacaoAsync(MovimentacaoCaixa movimentacao)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            INSERT INTO movimentacoes_caixa 
            (
                caixa_id, 
                usuario_id, 
                cliente_id, 
                tipo, 
                valor, 
                forma_pagamento, 
                observacao, 
                data_hora
            )
            VALUES 
            (
                @CaixaId, 
                @UsuarioId, 
                @ClienteId, 
                @Tipo, 
                @Valor, 
                @FormaPagamento, 
                @Observacao, 
                @DataHora
            )
            RETURNING id;";

        return await connection.ExecuteScalarAsync<long>(sql, new
        {
            movimentacao.CaixaId,
            movimentacao.UsuarioId,
            movimentacao.ClienteId,
            Tipo = (short)movimentacao.Tipo,
            movimentacao.Valor,
            FormaPagamento = movimentacao.FormaPagamento.ToString(),
            movimentacao.Observacao,
            movimentacao.DataHora
        });
    }

    public async Task<IEnumerable<MovimentacaoCaixa>> ObterMovimentacoesPorCaixaIdAsync(long caixaId)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            SELECT 
                id AS Id,
                caixa_id AS CaixaId,
                usuario_id AS UsuarioId,
                cliente_id AS ClienteId,
                tipo AS Tipo,
                valor AS Valor,
                forma_pagamento AS FormaPagamento,
                observacao AS Observacao,
                data_hora AS DataHora
            FROM movimentacoes_caixa
            WHERE caixa_id = @CaixaId
            ORDER BY data_hora DESC;";

        return await connection.QueryAsync<MovimentacaoCaixa>(sql, new { CaixaId = caixaId });
    }
}