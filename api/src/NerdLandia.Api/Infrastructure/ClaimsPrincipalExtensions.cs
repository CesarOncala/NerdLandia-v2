using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using NerdLandia.Application.Common;

namespace NerdLandia.Api.Infrastructure;

internal static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw new UnauthorizedException("Token sem identificação do usuário.");
}
