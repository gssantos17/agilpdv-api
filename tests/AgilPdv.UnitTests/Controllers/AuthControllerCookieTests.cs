using System;
using System.Collections.Generic;
using System.Text.Json;
using AgilPdv.Api.Controllers;
using AgilPdv.Application.DTOs.Auth;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;

namespace AgilPdv.UnitTests.Controllers;

public class AuthControllerCookieTests
{
    [Fact]
    public async Task Login_ReturnsUserOnly_AndSetsHttpOnlySessionCookies()
    {
        const string accessToken = "access-token-value";
        const string refreshToken = "refresh-token-value";
        var usuario = new UsuarioSessaoDto(7, "Operador Teste", "operador", 2);
        var tokenResponse = new TokenResponseDto(
            accessToken,
            refreshToken,
            DateTime.UtcNow.AddHours(8),
            DateTime.UtcNow.AddDays(7),
            usuario);

        var authService = new Mock<IAuthService>();
        authService
            .Setup(service => service.AutenticarAsync(It.IsAny<LoginRequestDto>()))
            .ReturnsAsync(tokenResponse);

        var environment = new Mock<IWebHostEnvironment>();
        environment
            .SetupGet(value => value.EnvironmentName)
            .Returns(Environments.Development);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cookies:SameSite"] = "Lax"
            })
            .Build();

        var httpContext = new DefaultHttpContext();
        var controller = new AuthController(
            authService.Object,
            new Mock<IAntiforgery>().Object,
            configuration,
            environment.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };

        var action = await controller.Entrar(new LoginRequestDto("operador", "senha"));

        var response = Assert.IsType<OkObjectResult>(action);
        var body = Assert.IsType<ApiResponse<UsuarioSessaoDto>>(response.Value);
        Assert.Equal(usuario, body.Dados);

        var responseJson = JsonSerializer.Serialize(body);
        Assert.DoesNotContain(accessToken, responseJson);
        Assert.DoesNotContain(refreshToken, responseJson);

        var cookies = httpContext.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("AgilPdv.AccessToken", cookies);
        Assert.Contains("AgilPdv.RefreshToken", cookies);
        Assert.Contains("HttpOnly", cookies, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SameSite=Lax", cookies, StringComparison.OrdinalIgnoreCase);
    }
}
