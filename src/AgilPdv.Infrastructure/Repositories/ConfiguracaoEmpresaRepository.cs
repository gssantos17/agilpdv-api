using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Dapper;

namespace AgilPdv.Infrastructure.Repositories;

public sealed class ConfiguracaoEmpresaRepository : IConfiguracaoEmpresaRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ConfiguracaoEmpresaRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<ConfiguracaoEmpresa> ObterAsync()
    {
        using var connection = _connectionFactory.CriarConexao();
        return await connection.QuerySingleAsync<ConfiguracaoEmpresa>(
            """
            SELECT
                id,
                nome_aplicacao,
                razao_social,
                nome_fantasia,
                cnpj,
                telefone,
                email,
                cep,
                logradouro,
                numero,
                complemento,
                bairro,
                cidade,
                uf,
                mensagem_rodape,
                logo_url,
                atualizado_em
            FROM configuracoes_empresa
            WHERE id = 1;
            """);
    }

    public async Task AtualizarDadosAsync(ConfiguracaoEmpresa configuracao)
    {
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(
            """
            UPDATE configuracoes_empresa
            SET nome_aplicacao = @NomeAplicacao,
                razao_social = @RazaoSocial,
                nome_fantasia = @NomeFantasia,
                cnpj = @Cnpj,
                telefone = @Telefone,
                email = @Email,
                cep = @Cep,
                logradouro = @Logradouro,
                numero = @Numero,
                complemento = @Complemento,
                bairro = @Bairro,
                cidade = @Cidade,
                uf = @Uf,
                mensagem_rodape = @MensagemRodape,
                atualizado_em = CURRENT_TIMESTAMP
            WHERE id = 1;
            """,
            configuracao);
    }

    public async Task AtualizarLogoAsync(string? logoUrl)
    {
        using var connection = _connectionFactory.CriarConexao();
        await connection.ExecuteAsync(
            """
            UPDATE configuracoes_empresa
            SET logo_url = @logoUrl,
                atualizado_em = CURRENT_TIMESTAMP
            WHERE id = 1;
            """,
            new { logoUrl });
    }
}
