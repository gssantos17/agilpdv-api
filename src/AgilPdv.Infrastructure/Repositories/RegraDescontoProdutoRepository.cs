using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public sealed class RegraDescontoProdutoRepository : IRegraDescontoProdutoRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    public RegraDescontoProdutoRepository(IDbConnectionFactory connectionFactory) => _connectionFactory = connectionFactory;

    public Task<IReadOnlyList<RegraDescontoProduto>> ObterTodosAsync() => ObterAsync(false);
    public Task<IReadOnlyList<RegraDescontoProduto>> ObterAtivosAsync() => ObterAsync(true);

    private async Task<IReadOnlyList<RegraDescontoProduto>> ObterAsync(bool apenasAtivos)
    {
        using var connection = _connectionFactory.CriarConexao();
        var rows = await connection.QueryAsync<RegraLinha>("""
            SELECT r.id, r.nome, r.percentual_desconto AS PercentualDesconto, r.ativo,
                   r.criado_por_usuario_id AS CriadoPorUsuarioId, r.criado_em AS CriadoEm, r.atualizado_em AS AtualizadoEm,
                   rp.produto_id AS ProdutoId, p.nome AS ProdutoNome
            FROM regras_desconto_produto r
            LEFT JOIN regras_desconto_produto_itens rp ON rp.regra_id = r.id
            LEFT JOIN produtos p ON p.id = rp.produto_id
            WHERE (@ApenasAtivos = FALSE OR r.ativo = TRUE)
            ORDER BY r.id DESC, p.nome;
            """, new { ApenasAtivos = apenasAtivos });
        return rows.GroupBy(x => x.Id).Select(g => new RegraDescontoProduto
        {
            Id = g.Key, Nome = g.First().Nome, PercentualDesconto = g.First().PercentualDesconto,
            Ativo = g.First().Ativo, CriadoPorUsuarioId = g.First().CriadoPorUsuarioId,
            CriadoEm = g.First().CriadoEm, AtualizadoEm = g.First().AtualizadoEm,
            ProdutoIds = g.Where(x => x.ProdutoId.HasValue).Select(x => x.ProdutoId!.Value).ToArray(),
            ProdutosNomes = g.Where(x => x.ProdutoNome is not null).Select(x => x.ProdutoNome!).ToArray()
        }).ToArray();
    }

    public async Task<RegraDescontoProduto?> ObterPorIdAsync(long id) =>
        (await ObterTodosAsync()).FirstOrDefault(r => r.Id == id);

    public async Task<long> CriarAsync(RegraDescontoProduto regra)
    {
        using var connection = _connectionFactory.CriarConexao();
        if (connection.State != System.Data.ConnectionState.Open) connection.Open();
        using var tx = connection.BeginTransaction();
        try
        {
            var id = await connection.ExecuteScalarAsync<long>("""
                INSERT INTO regras_desconto_produto (nome, percentual_desconto, ativo, criado_por_usuario_id)
                VALUES (@Nome, @PercentualDesconto, @Ativo, @CriadoPorUsuarioId) RETURNING id;
                """, regra, tx);
            await connection.ExecuteAsync("INSERT INTO regras_desconto_produto_itens (regra_id, produto_id) VALUES (@id, @ProdutoId);",
                regra.ProdutoIds.Select(produtoId => new { id, ProdutoId = produtoId }), tx);
            tx.Commit();
            return id;
        }
        catch { tx.Rollback(); throw; }
    }

    public async Task AtualizarAsync(RegraDescontoProduto regra)
    {
        using var connection = _connectionFactory.CriarConexao();
        if (connection.State != System.Data.ConnectionState.Open) connection.Open();
        using var tx = connection.BeginTransaction();
        try
        {
            await connection.ExecuteAsync("""
                UPDATE regras_desconto_produto SET nome=@Nome, percentual_desconto=@PercentualDesconto,
                    ativo=@Ativo, atualizado_em=CURRENT_TIMESTAMP WHERE id=@Id;
                DELETE FROM regras_desconto_produto_itens WHERE regra_id=@Id;
                """, regra, tx);
            await connection.ExecuteAsync("INSERT INTO regras_desconto_produto_itens (regra_id, produto_id) VALUES (@Id, @ProdutoId);",
                regra.ProdutoIds.Select(produtoId => new { regra.Id, ProdutoId = produtoId }), tx);
            tx.Commit();
        }
        catch { tx.Rollback(); throw; }
    }

    public async Task<IReadOnlyList<long>> ObterProdutosEmOutrasRegrasAtivasAsync(IEnumerable<long> produtoIds, long? regraIgnoradaId = null)
    {
        var ids = produtoIds.Distinct().ToArray();
        if (ids.Length == 0) return Array.Empty<long>();
        using var connection = _connectionFactory.CriarConexao();
        var conflicts = await connection.QueryAsync<long>("""
            SELECT DISTINCT i.produto_id FROM regras_desconto_produto_itens i
            INNER JOIN regras_desconto_produto r ON r.id=i.regra_id
            WHERE r.ativo=TRUE AND i.produto_id=ANY(@ids) AND (@regraIgnoradaId IS NULL OR r.id<>@regraIgnoradaId);
            """, new { ids, regraIgnoradaId });
        return conflicts.ToArray();
    }

    private sealed class RegraLinha
    {
        public long Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public decimal PercentualDesconto { get; set; }
        public bool Ativo { get; set; }
        public long CriadoPorUsuarioId { get; set; }
        public DateTime CriadoEm { get; set; }
        public DateTime? AtualizadoEm { get; set; }
        public long? ProdutoId { get; set; }
        public string? ProdutoNome { get; set; }
    }
}
