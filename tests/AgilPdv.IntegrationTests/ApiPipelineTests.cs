using System.Net;
using System.Net.Http.Headers;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace AgilPdv.IntegrationTests;

public sealed class ApiPipelineTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory _factory;

    public ApiPipelineTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ObterSessaoSemTokenRetornaUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/Auth/session");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ObterSessaoComTokenValidoRetornaOk()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GerarToken(PerfilUsuario.Operador));

        var response = await client.GetAsync("/api/v1/Auth/session");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OperadorNaoAcessaEndpointDeAdministrador()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GerarToken(PerfilUsuario.Operador));

        var response = await client.PostAsync("/api/v1/Usuarios", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ObterTokenCsrfRetornaTokenECookie()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/Auth/csrf-token");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("requestToken", body);
        Assert.Contains("AgilPdv.Antiforgery=", string.Join(";", response.Headers.GetValues("Set-Cookie")));
    }

    [Fact]
    public async Task OrigemCorsConfiguradaRecebeCabecalhosDeAcesso()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:3000");

        var response = await client.GetAsync("/api/v1/Auth/csrf-token");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "http://localhost:3000",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal(
            "true",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
    }

    private string GerarToken(PerfilUsuario perfil)
    {
        var tokenService = _factory.Services.GetRequiredService<ITokenService>();
        return tokenService.GerarAccessToken(1, "teste", "Usuário de teste", perfil);
    }
}
