using FlowAtelier.Server.Infrastructure;
using FlowAtelier.Server.Models;
using FlowAtelier.Server.Services;
using Identity.Authorization;
using Identity.Credentials;
using Identity.Principals;
using Identity.Services;
using Identity.Web;
using Microsoft.AspNetCore.Mvc;

namespace FlowAtelier.Server.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthenticationService _authentication;
    private readonly CredentialManager _credentials;
    private readonly AuthorizationService _authorization;
    private readonly RbacAdminService _rbac;
    private readonly AuditLogService _audit;

    public AuthController(
        AuthenticationService authentication,
        CredentialManager credentials,
        AuthorizationService authorization,
        RbacAdminService rbac,
        AuditLogService audit)
    {
        _authentication = authentication;
        _credentials = credentials;
        _authorization = authorization;
        _rbac = rbac;
        _audit = audit;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
            throw AppException.BadRequest("请输入用户名和密码。");

        try
        {
            string token = _authentication.SignIn(request.UserName, request.Password);
            IUserPrincipal principal = _credentials.GetCredential(token)
                ?? throw AppException.Unauthorized("用户名或密码错误。", "AUTH_INVALID");
            Certification cert = _credentials.GetCertification(token)
                ?? throw AppException.Unauthorized("用户名或密码错误。", "AUTH_INVALID");

            UserDto user = await _rbac.GetUserByIdAsync(principal.ID);
            IReadOnlyCollection<string> perms = _authorization.GetPermissions(principal);
            await _audit.WriteAsync(user.Id, user.UserName, "Auth.Login", "User", user.Id.ToString(), user.UserName);

            return Ok(new LoginResponse(token, cert.Validity.NotAfter, user, perms));
        }
        catch (UnauthorizedAccessException)
        {
            throw AppException.Unauthorized("用户名或密码错误，或账号已被停用。", "AUTH_INVALID");
        }
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        string? token = Request.ReadBearerOrQueryToken();
        if (!string.IsNullOrWhiteSpace(token))
        {
            IUserPrincipal? principal = _credentials.GetCredential(token);
            _authentication.SignOut(token);
            if (principal is not null)
                await _audit.WriteAsync(principal.ID, principal.RealName, "Auth.Logout", "User", principal.ID.ToString(), principal.RealName);
        }
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<ActionResult<object>> Me()
    {
        IUserPrincipal principal = this.RequireCurrentUser();
        UserDto user = await _rbac.GetUserByIdAsync(principal.ID);
        IReadOnlyCollection<string> permissions = _authorization.GetPermissions(principal);
        return Ok(new { user, permissions });
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        IUserPrincipal principal = this.RequireCurrentUser();
        await _rbac.ChangeOwnPasswordAsync(principal.ID, request);
        return NoContent();
    }
}
