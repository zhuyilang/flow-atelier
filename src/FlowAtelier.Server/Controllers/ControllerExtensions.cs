using FlowAtelier.Server.Infrastructure;
using Identity.Principals;
using Microsoft.AspNetCore.Mvc;

namespace FlowAtelier.Server.Controllers;

internal static class ControllerExtensions
{
    public static IUserPrincipal RequireCurrentUser(this ControllerBase controller)
    {
        IUserPrincipal? principal = controller.HttpContext.Features.Get<IUserPrincipal>();
        return principal ?? throw AppException.Unauthorized("请先登录后再访问。");
    }

    public static string? ReadBearerOrQueryToken(this HttpRequest request)
    {
        string header = request.Headers.Authorization.ToString();
        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            string token = header["Bearer ".Length..].Trim();
            if (!string.IsNullOrWhiteSpace(token))
                return token;
        }
        string queryToken = request.Query["token"].ToString();
        return string.IsNullOrWhiteSpace(queryToken) ? null : queryToken;
    }
}
