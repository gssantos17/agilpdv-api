using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Domain.Relatorios;
using AgilPdv.Platform.Abstractions.Paginacao;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public sealed class RelatorioFinanceiroRepository : IRelatorioFinanceiroRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RelatorioFinanceiroRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<DadosFluxoFinanceiro> ObterFluxoAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        DateOnly dataInicio,
        DateOnly dataFim,
        string fusoHorario)
    {
        using var connection = _connectionFactory.CriarConexao();
        using var resultados = await connection.QueryMultipleAsync(
            Queries.ObterResumoFluxo,
            new { inicioUtc, fimUtc, fusoHorario });

        var resumo = await resultados.ReadSingleAsync<ResumoFluxoFinanceiroRelatorio>();
        var porDia = (await resultados.ReadAsync<FluxoPorDiaRelatorio>()).ToArray();
        var porCategoria = (await resultados.ReadAsync<FluxoPorCategoriaRelatorio>()).ToArray();
        return new DadosFluxoFinanceiro(resumo, porDia, porCategoria);
    }

    public async Task<ListaPaginada<MovimentoFluxoRelatorio>> ObterMovimentosFluxoAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        string fusoHorario,
        int pagina,
        int limite)
    {
        using var connection = _connectionFactory.CriarConexao();
        using var resultados = await connection.QueryMultipleAsync(
            Queries.ObterMovimentosFluxo,
            new
            {
                inicioUtc,
                fimUtc,
                fusoHorario,
                limite,
                offset = ((long)pagina - 1) * limite
            });

        var total = await resultados.ReadSingleAsync<int>();
        var itens = (await resultados.ReadAsync<MovimentoFluxoRelatorio>()).ToArray();
        return new ListaPaginada<MovimentoFluxoRelatorio>(itens, total, pagina, limite);
    }

    public async Task<DadosContasFinanceiras> ObterContasAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        DateOnly dataInicio,
        DateOnly dataFim,
        DateOnly dataReferencia,
        string fusoHorario,
        int pagina,
        int limite)
    {
        using var connection = _connectionFactory.CriarConexao();
        var parametros = new DynamicParameters();
        parametros.Add("inicioUtc", inicioUtc);
        parametros.Add("fimUtc", fimUtc);
        parametros.Add("dataInicio", dataInicio.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parametros.Add("dataFim", dataFim.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parametros.Add("dataReferencia", dataReferencia.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parametros.Add("fusoHorario", fusoHorario);
        parametros.Add("limite", limite);
        parametros.Add("offset", ((long)pagina - 1) * limite);

        using var resultados = await connection.QueryMultipleAsync(
            Queries.ObterContas,
            parametros);

        var resumo = await resultados.ReadSingleAsync<ResumoContasFinanceirasRelatorio>();
        var total = await resultados.ReadSingleAsync<int>();
        var contas = (await resultados.ReadAsync<ContaFinanceiraAnaliticaRelatorio>()).ToArray();
        return new DadosContasFinanceiras(
            resumo,
            new ListaPaginada<ContaFinanceiraAnaliticaRelatorio>(
                contas,
                total,
                pagina,
                limite));
    }

    private static class Queries
    {
        private const string MovimentosFluxoCte = """
            WITH movimentos AS (
                SELECT
                    'v-' || pv.id::text AS id,
                    v.data_hora,
                    'Entrada'::text AS tipo,
                    'Venda #' || v.numero_sequencial::text AS descricao,
                    CASE pv.codigo_forma_pagamento
                        WHEN '1' THEN 'Dinheiro'
                        WHEN '01' THEN 'Dinheiro'
                        WHEN '2' THEN 'Cheque'
                        WHEN '02' THEN 'Cheque'
                        WHEN '3' THEN 'Cartão de crédito'
                        WHEN '03' THEN 'Cartão de crédito'
                        WHEN '4' THEN 'Cartão de débito'
                        WHEN '04' THEN 'Cartão de débito'
                        WHEN '10' THEN 'Vale alimentação'
                        WHEN '11' THEN 'Vale refeição'
                        WHEN '12' THEN 'Vale presente'
                        WHEN '13' THEN 'Vale combustível'
                        WHEN '15' THEN 'Boleto'
                        WHEN '17' THEN 'PIX'
                        ELSE 'Outros'
                    END AS categoria,
                    'PDV'::text AS origem,
                    pv.valor AS entrada,
                    0::numeric AS saida
                FROM pagamentos_venda pv
                INNER JOIN vendas v ON v.id = pv.venda_id
                WHERE v.data_hora >= @inicioUtc
                  AND v.data_hora < @fimUtc
                  AND v.status = 1
                  AND pv.codigo_forma_pagamento NOT IN ('5', '05')

                UNION ALL

                SELECT
                    'r-' || mf.id::text,
                    mf.data_hora,
                    'Entrada'::text,
                    COALESCE(mf.observacao, 'Recebimento de crediário'),
                    'Recebimento de crediário'::text,
                    'Conta a receber'::text,
                    mf.valor,
                    0::numeric
                FROM movimentacoes_financeiras mf
                WHERE mf.data_hora >= @inicioUtc
                  AND mf.data_hora < @fimUtc
                  AND mf.tipo_conta = 1
                  AND mf.tipo_evento = 2

                UNION ALL

                SELECT
                    'p-' || mf.id::text,
                    mf.data_hora,
                    'Saída'::text,
                    COALESCE(cap.descricao, mf.observacao, 'Pagamento de conta'),
                    'Contas a pagar'::text,
                    CASE cap.origem_pagamento
                        WHEN 1 THEN 'Caixa'
                        WHEN 2 THEN 'Banco'
                        ELSE 'Não informado'
                    END,
                    0::numeric,
                    mf.valor
                FROM movimentacoes_financeiras mf
                LEFT JOIN contas_a_pagar cap
                    ON mf.conta_id = cap.id
                WHERE mf.data_hora >= @inicioUtc
                  AND mf.data_hora < @fimUtc
                  AND mf.tipo_conta = 2
                  AND mf.tipo_evento = 3
            )
            """;

        private const string ContasFinanceirasCte = """
            WITH contas AS (
                SELECT
                    'receber'::text AS tipo,
                    car.id,
                    car.descricao,
                    c.nome AS nome_relacionado,
                    car.valor_total AS valor_previsto,
                    COALESCE(pag.valor_periodo, 0)::numeric AS valor_realizado,
                    CASE WHEN car.status IN (1, 2)
                        THEN GREATEST(car.valor_total - car.valor_pago, 0)
                        ELSE 0
                    END::numeric AS saldo_aberto,
                    car.data_vencimento::timestamp AS data_vencimento,
                    pag.ultima_movimentacao AS data_ultima_movimentacao,
                    car.status::smallint AS status
                FROM contas_a_receber car
                INNER JOIN clientes c ON c.id = car.cliente_id
                LEFT JOIN LATERAL (
                    SELECT
                        SUM(mf.valor) AS valor_periodo,
                        MAX(mf.data_hora AT TIME ZONE @fusoHorario) AS ultima_movimentacao
                    FROM movimentacoes_financeiras mf
                    WHERE mf.tipo_conta = 1
                      AND mf.conta_id = car.id
                      AND mf.tipo_evento = 2
                      AND mf.data_hora >= @inicioUtc
                      AND mf.data_hora < @fimUtc
                ) pag ON TRUE
                WHERE car.data_vencimento BETWEEN @dataInicio AND @dataFim
                   OR pag.valor_periodo IS NOT NULL

                UNION ALL

                SELECT
                    'pagar'::text,
                    cap.id,
                    cap.descricao,
                    COALESCE(f.nome_fantasia, 'Sem fornecedor'),
                    cap.valor,
                    COALESCE(pag.valor_periodo, 0)::numeric,
                    CASE WHEN cap.status = 1 THEN cap.valor ELSE 0 END::numeric,
                    cap.data_vencimento::timestamp,
                    pag.ultima_movimentacao,
                    cap.status::smallint
                FROM contas_a_pagar cap
                LEFT JOIN fornecedores f ON f.id = cap.fornecedor_id
                LEFT JOIN LATERAL (
                    SELECT
                        SUM(mf.valor) AS valor_periodo,
                        MAX(mf.data_hora AT TIME ZONE @fusoHorario) AS ultima_movimentacao
                    FROM movimentacoes_financeiras mf
                    WHERE mf.tipo_conta = 2
                      AND mf.conta_id = cap.id
                      AND mf.tipo_evento = 3
                      AND mf.data_hora >= @inicioUtc
                      AND mf.data_hora < @fimUtc
                ) pag ON TRUE
                WHERE cap.data_vencimento BETWEEN @dataInicio AND @dataFim
                   OR pag.valor_periodo IS NOT NULL
            )
            """;

        public const string ObterResumoFluxo = MovimentosFluxoCte + """
            SELECT
                COALESCE(SUM(entrada), 0) AS total_entradas,
                COALESCE(SUM(saida), 0) AS total_saidas,
                COUNT(*) FILTER (WHERE entrada > 0) AS quantidade_entradas,
                COUNT(*) FILTER (WHERE saida > 0) AS quantidade_saidas
            FROM movimentos;
            """ + MovimentosFluxoCte + """
            SELECT
                ((data_hora AT TIME ZONE @fusoHorario)::date)::timestamp AS data,
                COALESCE(SUM(entrada), 0) AS entradas,
                COALESCE(SUM(saida), 0) AS saidas
            FROM movimentos
            GROUP BY (data_hora AT TIME ZONE @fusoHorario)::date
            ORDER BY data;
            """ + MovimentosFluxoCte + """
            SELECT
                categoria,
                tipo,
                COUNT(*) AS quantidade,
                COALESCE(SUM(entrada + saida), 0) AS valor
            FROM movimentos
            GROUP BY categoria, tipo
            ORDER BY valor DESC, categoria;
            """;

        public const string ObterMovimentosFluxo = MovimentosFluxoCte + """
            SELECT COUNT(*)::int FROM movimentos;
            """ + MovimentosFluxoCte + """
            SELECT
                id,
                (data_hora AT TIME ZONE @fusoHorario)::timestamp AS data_hora,
                tipo,
                descricao,
                categoria,
                origem,
                entrada,
                saida
            FROM movimentos
            ORDER BY data_hora DESC, id DESC
            LIMIT @limite OFFSET @offset;
            """;

        public const string ObterContas = ContasFinanceirasCte + """
            SELECT
                COALESCE(SUM(valor_previsto) FILTER (
                    WHERE tipo = 'receber'
                      AND status <> 4
                      AND data_vencimento::date BETWEEN @dataInicio AND @dataFim
                ), 0) AS total_receber_vencimentos,
                COALESCE(SUM(valor_realizado) FILTER (WHERE tipo = 'receber'), 0) AS total_recebido_no_periodo,
                COALESCE(SUM(valor_previsto) FILTER (
                    WHERE tipo = 'pagar'
                      AND data_vencimento::date BETWEEN @dataInicio AND @dataFim
                ), 0) AS total_pagar_vencimentos,
                COALESCE(SUM(valor_realizado) FILTER (WHERE tipo = 'pagar'), 0) AS total_pago_no_periodo,
                COALESCE(SUM(saldo_aberto) FILTER (WHERE tipo = 'receber'), 0) AS saldo_receber_aberto,
                COALESCE(SUM(saldo_aberto) FILTER (WHERE tipo = 'pagar'), 0) AS saldo_pagar_aberto,
                COALESCE((
                    SELECT SUM(GREATEST(car.valor_total - car.valor_pago, 0))
                    FROM contas_a_receber car
                    WHERE car.status IN (1, 2)
                      AND car.data_vencimento < @dataReferencia
                ), 0) AS receber_vencido,
                COALESCE((
                    SELECT SUM(cap.valor)
                    FROM contas_a_pagar cap
                    WHERE cap.status = 1
                      AND cap.data_vencimento < @dataReferencia
                ), 0) AS pagar_vencido
            FROM contas;
            """ + ContasFinanceirasCte + """
            SELECT COUNT(*)::int FROM contas;
            """ + ContasFinanceirasCte + """
            SELECT
                id,
                tipo,
                descricao,
                nome_relacionado,
                valor_previsto,
                valor_realizado,
                saldo_aberto,
                data_vencimento,
                data_ultima_movimentacao,
                status
            FROM contas
            ORDER BY data_vencimento DESC, tipo, id DESC
            LIMIT @limite OFFSET @offset;
            """;
    }
}
