using System;
using System.Security.Claims;

namespace AgilPdv.Api.Extensions;

public static class ClaimsPrincipalExtensions
{



    public static long ObterUsuarioId(this ClaimsPrincipal user)
    {
        var claimValue = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? user.FindFirst("sub")?.Value
                      ?? user.FindFirst("id")?.Value;

        if (long.TryParse(claimValue, out var id))
        {
            return id;
        }

        throw new UnauthorizedAccessException("Usuário não autenticado ou Claim de ID ausente no Token.");
    }
}
