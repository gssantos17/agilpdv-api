using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Domain.Relatorios;
using AgilPdv.Platform.Abstractions.Paginacao;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public sealed class RelatorioRepository : IRelatorioRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RelatorioRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<DadosRelatorioVendas> ObterVendasAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        string fusoHorario)
    {
        using var connection = _connectionFactory.CriarConexao();
        using var resultados = await connection.QueryMultipleAsync(
            Queries.ObterVendas,
            new { inicioUtc, fimUtc, fusoHorario });

        var resumo = await resultados.ReadSingleAsync<ResumoVendasRelatorio>();
        var formasPagamento =
            (await resultados.ReadAsync<VendaPorFormaPagamentoRelatorio>()).ToArray();
        var produtosMaisVendidos =
            (await resultados.ReadAsync<ProdutoMaisVendidoRelatorio>()).ToArray();
        var vendasPorDia =
            (await resultados.ReadAsync<VendaPorDiaRelatorio>()).ToArray();

        return new DadosRelatorioVendas(
            resumo,
            formasPagamento,
            produtosMaisVendidos,
            vendasPorDia);
    }

    public async Task<ListaPaginada<VendaAnaliticaRelatorio>> ObterVendasAnaliticasAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        string fusoHorario,
        int pagina,
        int limite,
        bool incluirTodas = false)
    {
        using var connection = _connectionFactory.CriarConexao();
        using var resultados = await connection.QueryMultipleAsync(
            Queries.ObterVendasAnaliticas,
            new
            {
                inicioUtc,
                fimUtc,
                fusoHorario,
                limite,
                offset = ((long)pagina - 1) * limite,
                incluirTodas
            });

        var totalRegistros = await resultados.ReadSingleAsync<int>();
        var vendas = (await resultados.ReadAsync<VendaAnaliticaRelatorio>()).ToArray();
        return new ListaPaginada<VendaAnaliticaRelatorio>(
            vendas,
            totalRegistros,
            pagina,
            limite);
    }

    private static class Queries
    {
        public const string ObterVendas = """
            SELECT
                COUNT(*) FILTER (WHERE status = 1) AS quantidade_vendas,
                COUNT(*) FILTER (WHERE status = 2) AS quantidade_canceladas,
                COALESCE(SUM(total) FILTER (WHERE status = 1), 0) AS faturamento_total,
                COALESCE(AVG(total) FILTER (WHERE status = 1), 0) AS ticket_medio
            FROM vendas
            WHERE data_hora >= @inicioUtc
              AND data_hora < @fimUtc;

            SELECT
                pv.codigo_forma_pagamento,
                COUNT(*) AS quantidade_pagamentos,
                COALESCE(SUM(pv.valor), 0) AS valor_total
            FROM pagamentos_venda pv
            INNER JOIN vendas v ON v.id = pv.venda_id
            WHERE v.data_hora >= @inicioUtc
              AND v.data_hora < @fimUtc
              AND v.status = 1
            GROUP BY pv.codigo_forma_pagamento
            ORDER BY valor_total DESC, pv.codigo_forma_pagamento;

            SELECT
                p.id AS produto_id,
                p.nome AS nome_produto,
                COALESCE(SUM(iv.quantidade), 0) AS quantidade_vendida,
                COALESCE(SUM(iv.subtotal_item), 0) AS valor_vendido
            FROM itens_venda iv
            INNER JOIN vendas v ON v.id = iv.venda_id
            INNER JOIN produtos p ON p.id = iv.produto_id
            WHERE v.data_hora >= @inicioUtc
              AND v.data_hora < @fimUtc
              AND v.status = 1
            GROUP BY p.id, p.nome
            ORDER BY quantidade_vendida DESC, valor_vendido DESC, p.nome
            LIMIT 10;

            SELECT
                ((v.data_hora AT TIME ZONE @fusoHorario)::date)::timestamp AS data,
                COUNT(*) AS quantidade_vendas,
                COALESCE(SUM(v.total), 0) AS faturamento
            FROM vendas v
            WHERE v.data_hora >= @inicioUtc
              AND v.data_hora < @fimUtc
              AND v.status = 1
            GROUP BY (v.data_hora AT TIME ZONE @fusoHorario)::date
            ORDER BY data;
            """;

        public const string ObterVendasAnaliticas = """
            SELECT COUNT(*)::int
            FROM vendas v
            WHERE v.data_hora >= @inicioUtc
              AND v.data_hora < @fimUtc;

            SELECT
                v.id AS venda_id,
                v.numero_sequencial,
                (v.data_hora AT TIME ZONE @fusoHorario)::timestamp AS data_hora,
                u.nome AS nome_operador,
                COALESCE(c.nome, 'Consumidor final') AS nome_cliente,
                v.total,
                v.status,
                COALESCE(pg.pagamentos, '') AS pagamentos,
                v.endereco_entrega AS endereco_entrega
            FROM vendas v
            INNER JOIN usuarios u ON u.id = v.usuario_id
            LEFT JOIN clientes c ON c.id = v.cliente_id
            LEFT JOIN LATERAL (
                SELECT string_agg(
                    pv.codigo_forma_pagamento || ':' || pv.valor::text,
                    '|' ORDER BY pv.id
                ) AS pagamentos
                FROM pagamentos_venda pv
                WHERE pv.venda_id = v.id
            ) pg ON TRUE
            WHERE v.data_hora >= @inicioUtc
              AND v.data_hora < @fimUtc
            ORDER BY v.data_hora DESC, v.id DESC
            LIMIT CASE WHEN @incluirTodas THEN 2147483647 ELSE @limite END
            OFFSET CASE WHEN @incluirTodas THEN 0 ELSE @offset END;
            """;
    }
}
