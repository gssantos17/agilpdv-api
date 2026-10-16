using System.Threading.Tasks;
using AgilPdv.Api;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AgilPdv.Api.Filters;

public sealed class AntiforgeryValidationFilter : IAsyncAuthorizationFilter
{
    private readonly IAntiforgery _antiforgery;

    public AntiforgeryValidationFilter(IAntiforgery antiforgery)
    {
        _antiforgery = antiforgery;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        var method = request.Method;
        if (HttpMethods.IsGet(method) ||
            HttpMethods.IsHead(method) ||
            HttpMethods.IsOptions(method) ||
            HttpMethods.IsTrace(method))
        {
            return;
        }

        var path = request.Path.Value;
        var isAuthenticationEndpoint =
            string.Equals(path, "/api/v1/Auth/login", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(path, "/api/v1/Auth/refresh-token", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(path, "/api/v1/Auth/logout", System.StringComparison.OrdinalIgnoreCase);

        if (!isAuthenticationEndpoint &&
            !request.Cookies.ContainsKey(AuthenticationCookies.AccessToken))
        {
            return;
        }

        try
        {
            await _antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            context.Result = new BadRequestObjectResult(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "CSRF_INVALIDO",
                "Token antifalsificação ausente ou inválido.",
                context.HttpContext.TraceIdentifier));
        }
    }
}
