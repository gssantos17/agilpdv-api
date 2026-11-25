using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Domain.Projections;
using Dapper;
using Mapster;

namespace AgilPdv.Infrastructure.Repositories;

public class CaixaRepository : ICaixaRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public CaixaRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Caixa?> ObterPorIdAsync(long id)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Caixa>(QUERY_OBTER_POR_ID, new { Id = id });
    }

    public async Task<Caixa?> ObterAbertoPorUsuarioAsync(long usuarioId)
    {
        using var connection = _connectionFactory.CriarConexao();

        return await connection.QueryFirstOrDefaultAsync<Caixa>(
            QUERY_OBTER_ABERTO_POR_USUARIO,
            new { UsuarioId = usuarioId, Status = (short)StatusCaixa.Aberto });
    }

    public async Task<long> AbrirAsync(Caixa caixa)
    {
        using var connection = _connectionFactory.CriarConexao();

        return await connection.ExecuteScalarAsync<long>(
            QUERY_ABRIR_CAIXA,
            new
            {
                caixa.UsuarioId,
                caixa.DataAbertura,
                caixa.ValorAbertura,
                Status = (short)caixa.Status
            });
    }

    public async Task FecharAsync(Caixa caixa)
    {
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(QUERY_FECHAR_CAIXA, caixa);
    }

    public async Task<long> AdicionarMovimentacaoAsync(MovimentacaoCaixa movimentacao)
    {
        using var connection = _connectionFactory.CriarConexao();

        return await connection.ExecuteScalarAsync<long>(
            QUERY_ADICIONAR_MOVIMENTACAO,
            new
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
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<MovimentacaoCaixa>(
            QUERY_OBTER_MOVIMENTACOES_POR_CAIXA_ID,
            new { CaixaId = caixaId });
    }

    public async Task<ResumoFechamentoCaixa?> ObterResumoFechamentoAsync(long caixaId)
    {
        using var connection = _connectionFactory.CriarConexao();

        var query = string.Concat(
            QUERY_RESUMO_FECHAMENTO_VENDAS_CAIXA,
            QUERY_RESUMO_FECHAMENTO_VENDAS,
            QUERY_RESUMO_FECHAMENTO_PAGAMENTOS,
            QUERY_RESUMO_FECHAMENTO_MOVIMENTACOES,
            QUERY_RESUMO_FECHAMENTO_MOVIMENTACOES_JSON,
            QUERY_RESUMO_FECHAMENTO_FINAL);

        var resultado = await connection.QueryFirstOrDefaultAsync<ResumoFechamentoCaixaQuery>(
            query,
            new { CaixaId = caixaId });

        if (resultado is null)
            return null;

        var resumo = resultado.Adapt<ResumoFechamentoCaixa>();

        resumo.Vendas = JsonSerializer.Deserialize<List<VendaFechamentoCaixa>>(
            resultado.VendasJson,
            JsonOptions) ?? [];

        resumo.Movimentacoes = JsonSerializer.Deserialize<List<MovimentacaoFechamentoCaixa>>(
            resultado.MovimentacoesJson,
            JsonOptions) ?? [];

        return resumo;
    }

    #region Queries

    private const string QUERY_OBTER_POR_ID = @"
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

    private const string QUERY_OBTER_ABERTO_POR_USUARIO = @"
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

    private const string QUERY_ABRIR_CAIXA = @"
        INSERT INTO caixas (usuario_id, data_abertura, valor_abertura, status)
        VALUES (@UsuarioId, @DataAbertura, @ValorAbertura, @Status)
        RETURNING id;";

    private const string QUERY_FECHAR_CAIXA = @"
        UPDATE caixas
        SET
            data_fechamento = @DataFechamento,
            valor_fechamento_calculado = @ValorFechamentoCalculado,
            valor_fechamento_informado = @ValorFechamentoInformado,
            diferenca = @Diferenca,
            status = @Status
        WHERE id = @Id;";

    private const string QUERY_ADICIONAR_MOVIMENTACAO = @"
        INSERT INTO movimentacoes_caixa
            (caixa_id, usuario_id, cliente_id, tipo, valor, forma_pagamento, observacao, data_hora)
        VALUES
            (@CaixaId, @UsuarioId, @ClienteId, @Tipo, @Valor, @FormaPagamento, @Observacao, @DataHora)
        RETURNING id;";

    private const string QUERY_OBTER_MOVIMENTACOES_POR_CAIXA_ID = @"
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

    private const string QUERY_RESUMO_FECHAMENTO_VENDAS_CAIXA = @"
        WITH vendas_caixa AS
        (
            SELECT
                v.id,
                v.caixa_id,
                v.numero_sequencial,
                v.usuario_id,
                v.cliente_id,
                v.endereco_entrega,
                v.subtotal,
                v.desconto,
                v.total,
                v.status,
                v.data_hora,
                COALESCE(
                    (
                        SELECT jsonb_agg(
                            jsonb_build_object(
                                'id', pv.id,
                                'vendaId', pv.venda_id,
                                'codigoFormaPagamento', pv.codigo_forma_pagamento,
                                'valor', pv.valor)
                            ORDER BY pv.id)
                        FROM pagamentos_venda pv
                        WHERE pv.venda_id = v.id
                    ),
                    '[]'::jsonb
                ) AS pagamentos
            FROM vendas v
            WHERE v.caixa_id = @CaixaId
        )";

    private const string QUERY_RESUMO_FECHAMENTO_VENDAS = @"
        ,
        resumo_vendas AS
        (
            SELECT
                COUNT(*) AS quantidade_vendas,
                COUNT(*) FILTER (WHERE status = 1) AS quantidade_vendas_concluidas,
                COUNT(*) FILTER (WHERE status = 2) AS quantidade_vendas_canceladas,
                COALESCE(SUM(total) FILTER (WHERE status = 1), 0) AS total_vendas
            FROM vendas_caixa
        )";

    private const string QUERY_RESUMO_FECHAMENTO_PAGAMENTOS = @"
        ,
        resumo_pagamentos AS
        (
            SELECT
                COUNT(pv.id) AS quantidade_pagamentos,
                COALESCE(SUM(pv.valor), 0) AS total_pagamentos,
                COALESCE(
                    SUM(pv.valor) FILTER (WHERE pv.codigo_forma_pagamento = '01'),
                    0
                ) AS total_pagamentos_dinheiro
            FROM pagamentos_venda pv
            INNER JOIN vendas v ON v.id = pv.venda_id
            WHERE v.caixa_id = @CaixaId
              AND v.status = 1
        )";

    private const string QUERY_RESUMO_FECHAMENTO_MOVIMENTACOES = @"
        ,
        resumo_movimentacoes AS
        (
            SELECT
                COUNT(*) AS quantidade_movimentacoes,
                COALESCE(SUM(mc.valor) FILTER (WHERE mc.tipo = 1), 0) AS total_sangrias,
                COALESCE(SUM(mc.valor) FILTER (WHERE mc.tipo = 2), 0) AS total_suprimentos,
                COALESCE(SUM(mc.valor) FILTER (WHERE mc.tipo = 3), 0) AS total_recebimentos_fiado,
                COALESCE(SUM(mc.valor) FILTER (WHERE mc.tipo = 4), 0) AS total_pagamentos_despesa,
                COALESCE(
                    SUM(mc.valor) FILTER (
                        WHERE mc.tipo = 3
                          AND mc.forma_pagamento = 'Dinheiro'),
                    0
                ) AS total_recebimentos_fiado_dinheiro,
                COALESCE(
                    SUM(mc.valor) FILTER (
                        WHERE mc.tipo = 4
                          AND mc.forma_pagamento = 'Dinheiro'),
                    0
                ) AS total_pagamentos_despesa_dinheiro
            FROM movimentacoes_caixa mc
            WHERE mc.caixa_id = @CaixaId
        )";

    private const string QUERY_RESUMO_FECHAMENTO_MOVIMENTACOES_JSON = @"
        ,
        movimentacoes_json AS
        (
            SELECT
                COALESCE(
                    jsonb_agg(
                        jsonb_build_object(
                            'id', mc.id,
                            'caixaId', mc.caixa_id,
                            'usuarioId', mc.usuario_id,
                            'clienteId', mc.cliente_id,
                            'tipo', mc.tipo,
                            'valor', mc.valor,
                            'formaPagamento', mc.forma_pagamento,
                            'observacao', mc.observacao,
                            'dataHora', mc.data_hora)
                        ORDER BY mc.data_hora, mc.id),
                    '[]'::jsonb
                ) AS movimentacoes
            FROM movimentacoes_caixa mc
            WHERE mc.caixa_id = @CaixaId
        )";

    private const string QUERY_RESUMO_FECHAMENTO_FINAL = @"
        SELECT
            c.id AS CaixaId,
            c.usuario_id AS UsuarioId,
            u.nome AS NomeUsuario,
            c.status AS Status,
            c.data_abertura AS DataAbertura,
            c.data_fechamento AS DataFechamento,
            c.valor_abertura AS ValorAbertura,

            rv.quantidade_vendas AS QuantidadeVendas,
            rv.quantidade_vendas_concluidas AS QuantidadeVendasConcluidas,
            rv.quantidade_vendas_canceladas AS QuantidadeVendasCanceladas,
            rv.total_vendas AS TotalVendas,

            rp.quantidade_pagamentos AS QuantidadePagamentos,
            rp.total_pagamentos AS TotalPagamentos,

            rm.quantidade_movimentacoes AS QuantidadeMovimentacoes,
            rm.total_sangrias AS TotalSangrias,
            rm.total_suprimentos AS TotalSuprimentos,
            rm.total_recebimentos_fiado AS TotalRecebimentosFiado,
            rm.total_pagamentos_despesa AS TotalPagamentosDespesa,

            (
                c.valor_abertura
                + rp.total_pagamentos_dinheiro
                + rm.total_suprimentos
                + rm.total_recebimentos_fiado_dinheiro
                - rm.total_sangrias
                - rm.total_pagamentos_despesa_dinheiro
            ) AS ValorCalculado,

            COALESCE(
                (
                    SELECT jsonb_agg(
                        jsonb_build_object(
                            'id', v.id,
                            'caixaId', v.caixa_id,
                            'numeroSequencial', v.numero_sequencial,
                            'usuarioId', v.usuario_id,
                            'clienteId', v.cliente_id,
                            'enderecoEntrega', v.endereco_entrega,
                            'subtotal', v.subtotal,
                            'desconto', v.desconto,
                            'total', v.total,
                            'status', v.status,
                            'dataHora', v.data_hora,
                            'pagamentos', v.pagamentos)
                        ORDER BY v.data_hora, v.id)
                    FROM vendas_caixa v
                ),
                '[]'::jsonb
            )::text AS VendasJson,

            mj.movimentacoes::text AS MovimentacoesJson
        FROM caixas c
        INNER JOIN usuarios u ON u.id = c.usuario_id
        CROSS JOIN resumo_vendas rv
        CROSS JOIN resumo_pagamentos rp
        CROSS JOIN resumo_movimentacoes rm
        CROSS JOIN movimentacoes_json mj
        WHERE c.id = @CaixaId;";

    #endregion

    private sealed class ResumoFechamentoCaixaQuery
    {
        public long CaixaId { get; set; }
        public long UsuarioId { get; set; }
        public string NomeUsuario { get; set; } = string.Empty;
        public StatusCaixa Status { get; set; }
        public DateTime DataAbertura { get; set; }
        public DateTime? DataFechamento { get; set; }
        public decimal ValorAbertura { get; set; }
        public long QuantidadeVendas { get; set; }
        public long QuantidadeVendasConcluidas { get; set; }
        public long QuantidadeVendasCanceladas { get; set; }
        public decimal TotalVendas { get; set; }
        public long QuantidadePagamentos { get; set; }
        public decimal TotalPagamentos { get; set; }
        public long QuantidadeMovimentacoes { get; set; }
        public decimal TotalSangrias { get; set; }
        public decimal TotalSuprimentos { get; set; }
        public decimal TotalRecebimentosFiado { get; set; }
        public decimal TotalPagamentosDespesa { get; set; }
        public decimal ValorCalculado { get; set; }
        public string VendasJson { get; set; } = "[]";
        public string MovimentacoesJson { get; set; } = "[]";
    }
}
