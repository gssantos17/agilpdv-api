using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Domain.QueryResults;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public class ProdutoRepository : IProdutoRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ProdutoRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<long> CriarAsync(Produto produto)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.ExecuteScalarAsync<long>(Queries.Criar, produto);
    }

    public async Task<Produto?> ObterPorIdAsync(long id)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Produto>(Queries.ObterPorId, new { id });
    }

    public async Task<IEnumerable<Produto>> ObterPorIdsAsync(IEnumerable<long> ids)
    {
        var listaIds = ids?.Distinct().ToArray();
        if (listaIds == null || listaIds.Length == 0)
            return Enumerable.Empty<Produto>();

        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<Produto>(Queries.ObterPorIds, new { ids = listaIds });
    }

    public async Task<IEnumerable<Produto>> ObterPorIdsParaVendaAsync(IEnumerable<long> ids)
    {
        var listaIds = ids?.Distinct().ToArray();
        if (listaIds == null || listaIds.Length == 0) return Enumerable.Empty<Produto>();
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<Produto>(Queries.ObterPorIdsParaVenda, new { ids = listaIds });
    }

    public async Task<Produto?> ObterPorCodigoBarrasAsync(string codigoBarras)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryFirstOrDefaultAsync<Produto>(Queries.ObterPorCodigoBarras, new { codigoBarras });
    }

    public async Task<ProdutoListaResultado> ObterTodosAsync(
        ProdutoQueryParams queryParams)
    {
        using var connection = _connectionFactory.CriarConexao();

        var offset =
            (queryParams.Pagina - 1) * queryParams.Limite;

        using var multi =
            await connection.QueryMultipleAsync(
                Queries.ObterTodosPaginado,
                new
                {
                    TamanhoPagina = queryParams.Limite,
                    Offset = offset,
                    queryParams.Nome,
                    queryParams.CategoriaId,
                    queryParams.Ativo
                });

        var itens = await multi.ReadAsync<Produto>();

        var totalRegistros =
            await multi.ReadFirstAsync<int>();

        var resumo =
            await multi.ReadFirstAsync<ProdutoResumo>();

        return new ProdutoListaResultado
        {
            Itens = itens,
            TotalRegistros = totalRegistros,
            Resumo = resumo
        };
    }

    public async Task<IEnumerable<Produto>> BuscarPorNomeAsync(string termo)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<Produto>(Queries.BuscarPorNome, new { Termo = $"%{termo}%" });
    }

    public async Task<IEnumerable<Produto>> BuscarParaPdvAsync(string termo)
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QueryAsync<Produto>(Queries.BuscarParaPdv, new
        {
            termo = termo,
            TermoLike = $"%{termo}%"
        });
    }

    public async Task AtualizarAsync(Produto produto)
    {
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(Queries.Atualizar, produto);
    }

    public async Task<bool> AlterarStatusAsync(long id, bool ativo)
    {
        using var connection = _connectionFactory.CriarConexao();

        var linhasAfetadas = await connection.ExecuteAsync(Queries.AlterarStatus, new
        {
            Id = id,
            Ativo = ativo
        });

        return linhasAfetadas > 0;
    }

    public async Task<bool> AdicionarEstoqueAsync(
        long id,
        decimal quantidade,
        decimal? novoPrecoCusto = null,
        decimal? novoPrecoVenda = null,
        ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        const string sql = Queries.AdicionarEstoque;
        var param = new { Id = id, Quantidade = quantidade, NovoPrecoCusto = novoPrecoCusto, NovoPrecoVenda = novoPrecoVenda };

        if (transaction != null)
        {
            var linhas = await transaction.Connection!.ExecuteAsync(sql, param, transaction);
            return linhas > 0;
        }

        using var connection = _connectionFactory.CriarConexao();
        var linhasAfetadas = await connection.ExecuteAsync(sql, param);
        return linhasAfetadas > 0;
    }

    public async Task<bool> SubtrairEstoqueAsync(long id, decimal quantidade, ITransactionContext? transactionContext = null)
    {
        var transaction = DbTransactionContext.Unwrap(transactionContext);
        var connection = transaction?.Connection ?? _connectionFactory.CriarConexao();

        const string sql = @"
        UPDATE produtos 
        SET estoque_atual = estoque_atual - @Quantidade
        WHERE id = @Id AND estoque_atual >= @Quantidade;";

        var linhasAfetadas = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            Quantidade = quantidade
        }, transaction);

        return linhasAfetadas > 0;
    }

    #region Queries

    private static class Queries
    {
        public const string Criar = @"
            INSERT INTO produtos (
                nome,
                codigo_barras,
                categoria_id,
                preco_custo,
                preco_venda,
                unidade_medida,
                estoque_atual,
                estoque_minimo,
                ncm,
                cest,
                cfop_padrao,
                origem
            ) VALUES (
                @Nome,
                @CodigoBarras,
                @CategoriaId,
                @PrecoCusto,
                @PrecoVenda,
                @UnidadeMedida,
                @EstoqueAtual,
                @EstoqueMinimo,
                @Ncm,
                @Cest,
                @CfopPadrao,
                @Origem
            )
            RETURNING id;";

        public const string ObterPorId = @"
            SELECT 
                p.id,
                p.nome,
                p.codigo_barras,
                p.categoria_id,
                p.preco_custo,
                p.preco_venda,
                p.unidade_medida,
                p.estoque_atual,
                p.estoque_minimo,
                p.ncm,
                p.cest,
                p.cfop_padrao,
                p.origem,
                c.descricao AS categoria_descricao,
                p.ativo
            FROM produtos p
            LEFT JOIN categorias c ON c.id = p.categoria_id
            WHERE p.id = @id;";

        public const string ObterPorIds = @"
            SELECT 
                p.id,
                p.nome,
                p.codigo_barras,
                p.categoria_id,
                p.preco_custo,
                p.preco_venda,
                p.unidade_medida,
                p.estoque_atual,
                p.estoque_minimo,
                p.ncm,
                p.cest,
                p.cfop_padrao,
                p.origem,
                c.descricao AS categoria_descricao,
                p.ativo
            FROM produtos p
            LEFT JOIN categorias c ON c.id = p.categoria_id
            WHERE p.id = ANY(@ids);";

        public const string ObterPorIdsParaVenda = @"
            SELECT p.id, p.nome, p.codigo_barras, p.categoria_id,
                p.preco_venda AS preco_venda_original,
                (p.preco_venda * (1 - COALESCE(r.percentual_desconto, 0) / 100)) AS preco_venda,
                r.percentual_desconto AS percentual_desconto_promocional,
                p.unidade_medida, p.estoque_atual, p.estoque_minimo, p.ncm, p.cest,
                p.cfop_padrao, p.origem, c.descricao AS categoria_descricao, p.ativo
            FROM produtos p
            LEFT JOIN categorias c ON c.id = p.categoria_id
            LEFT JOIN regras_desconto_produto_itens ri ON ri.produto_id = p.id
            LEFT JOIN regras_desconto_produto r ON r.id = ri.regra_id AND r.ativo = TRUE
            WHERE p.id = ANY(@ids);";

        public const string ObterPorCodigoBarras = @"
            SELECT 
                p.id,
                p.nome,
                p.codigo_barras,
                p.categoria_id,
                p.preco_custo,
                p.preco_venda,
                p.unidade_medida,
                p.estoque_atual,
                p.estoque_minimo,
                p.ncm,
                p.cest,
                p.cfop_padrao,
                p.origem,
                c.descricao AS categoria_descricao,
                p.ativo
            FROM produtos p
            LEFT JOIN categorias c ON c.id = p.categoria_id
            WHERE p.codigo_barras = @codigoBarras;";

        public const string ObterTodosPaginado = @"
        SELECT
            p.id,
            p.nome,
            p.codigo_barras,
            p.categoria_id,
            p.preco_custo,
            p.preco_venda,
            p.unidade_medida,
            p.estoque_atual,
            p.estoque_minimo,
            p.ncm,
            p.cest,
            p.cfop_padrao,
            p.origem,
            c.descricao AS categoria_descricao,
            p.ativo
        FROM produtos p
        LEFT JOIN categorias c ON c.id = p.categoria_id
        WHERE (@Nome IS NULL OR unaccent(p.nome) ILIKE unaccent('%' || @Nome || '%'))
          AND (@CategoriaId IS NULL OR p.categoria_id = @CategoriaId)
          AND (@Ativo IS NULL OR p.ativo = @Ativo)
        ORDER BY p.nome ASC
        LIMIT @TamanhoPagina OFFSET @Offset;

        SELECT COUNT(1)
        FROM produtos p
        WHERE (@Nome IS NULL OR unaccent(p.nome) ILIKE unaccent('%' || @Nome || '%'))
          AND (@CategoriaId IS NULL OR p.categoria_id = @CategoriaId)
          AND (@Ativo IS NULL OR p.ativo = @Ativo);

        SELECT
            COUNT(*) FILTER (
                WHERE p.ativo = TRUE
            ) AS Ativos,

            COUNT(*) FILTER (
                WHERE p.estoque_atual <= p.estoque_minimo
            ) AS EstoqueBaixo,

            COALESCE(
                SUM(p.preco_custo * p.estoque_atual),
                0
            ) AS ValorEstoque
        FROM produtos p
        WHERE (@Nome IS NULL OR unaccent(p.nome) ILIKE unaccent('%' || @Nome || '%'))
          AND (@CategoriaId IS NULL OR p.categoria_id = @CategoriaId)
          AND (@Ativo IS NULL OR p.ativo = @Ativo);
    ";

        public const string BuscarPorNome = @"
            SELECT 
                p.id,
                p.nome,
                p.codigo_barras,
                p.categoria_id,
                p.preco_custo,
                p.preco_venda,
                p.unidade_medida,
                p.estoque_atual,
                p.estoque_minimo,
                p.ncm,
                p.cest,
                p.cfop_padrao,
                p.origem,
                c.descricao AS categoria_descricao,
                p.ativo
            FROM produtos p
            LEFT JOIN categorias c ON c.id = p.categoria_id
            WHERE unaccent(p.nome) ILIKE unaccent(@Termo)
            ORDER BY p.nome ASC;";

        public const string BuscarParaPdv = @"
            SELECT 
                p.id,
                p.nome,
                p.codigo_barras,
                p.categoria_id,
                p.preco_custo,
                p.preco_venda AS preco_venda_original,
                (p.preco_venda * (1 - COALESCE(r.percentual_desconto, 0) / 100)) AS preco_venda,
                r.percentual_desconto AS percentual_desconto_promocional,
                p.unidade_medida,
                p.estoque_atual,
                p.estoque_minimo,
                p.ncm,
                p.cest,
                p.cfop_padrao,
                p.origem,
                c.descricao AS categoria_descricao,
                p.ativo
            FROM produtos p
            LEFT JOIN categorias c ON c.id = p.categoria_id
            LEFT JOIN regras_desconto_produto_itens ri ON ri.produto_id = p.id
            LEFT JOIN regras_desconto_produto r ON r.id = ri.regra_id AND r.ativo = TRUE
            WHERE p.ativo = TRUE 
            AND (p.codigo_barras = @Termo OR unaccent(p.nome) ILIKE unaccent(@TermoLike))
            ORDER BY p.nome ASC;";

        public const string Atualizar = @"
            UPDATE produtos SET
                nome = @Nome,
                codigo_barras = @CodigoBarras,
                categoria_id = @CategoriaId,
                preco_custo = @PrecoCusto,
                preco_venda = @PrecoVenda,
                unidade_medida = @UnidadeMedida,
                estoque_atual = @EstoqueAtual,
                estoque_minimo = @EstoqueMinimo,
                ncm = @Ncm,
                cest = @Cest,
                cfop_padrao = @CfopPadrao,
                origem = @Origem
            WHERE id = @Id;";

        public const string AlterarStatus = @"
            UPDATE produtos 
            SET ativo = @Ativo 
            WHERE id = @Id;";

        public const string AdicionarEstoque = @"
            UPDATE produtos 
            SET estoque_atual = estoque_atual + @Quantidade,
                preco_custo = COALESCE(@NovoPrecoCusto, preco_custo),
                preco_venda = COALESCE(@NovoPrecoVenda, preco_venda)
            WHERE id = @Id;";
    }

    #endregion
}
