using FlowAtelier.Server.Domain;
using FlowAtelier.Server.Models;
using FlowAtelier.Server.Services;
using Identity.Principals;
using Identity.Web;
using Microsoft.AspNetCore.Mvc;

namespace FlowAtelier.Server.Controllers;

[ApiController]
public sealed class SharesController : ControllerBase
{
    private readonly ShareService _shares;

    public SharesController(ShareService shares)
    {
        _shares = shares;
    }

    [HttpGet("api/diagrams/{id:guid}/share")]
    [RequirePermission(PermissionCodes.DiagramShare)]
    public Task<ShareStatusDto> GetStatus(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _shares.GetShareStatusAsync(user.ID, id);
    }

    [HttpPost("api/diagrams/{id:guid}/share/link")]
    [RequirePermission(PermissionCodes.DiagramShare)]
    public Task<ShareLinkDto> CreateLink(Guid id, [FromBody] CreateShareLinkRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _shares.CreateOrReplaceShareLinkAsync(user.ID, user.RealName, id, request.ValidDays);
    }

    [HttpDelete("api/diagrams/{id:guid}/share/link")]
    [RequirePermission(PermissionCodes.DiagramShare)]
    public async Task<IActionResult> RevokeLink(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _shares.RevokeShareLinkAsync(user.ID, user.RealName, id);
        return NoContent();
    }

    [HttpPost("api/diagrams/{id:guid}/collaborators")]
    [RequirePermission(PermissionCodes.DiagramShare)]
    public Task<CollaboratorDto> AddCollaborator(Guid id, [FromBody] AddCollaboratorRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _shares.AddCollaboratorAsync(user.ID, user.RealName, id, request);
    }

    [HttpPut("api/diagrams/{id:guid}/collaborators/{collaboratorUserId:guid}")]
    [RequirePermission(PermissionCodes.DiagramShare)]
    public async Task<IActionResult> UpdateCollaborator(Guid id, Guid collaboratorUserId, [FromBody] UpdateCollaboratorRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _shares.UpdateCollaboratorAsync(user.ID, user.RealName, id, collaboratorUserId, request.AccessLevel);
        return NoContent();
    }

    [HttpDelete("api/diagrams/{id:guid}/collaborators/{collaboratorUserId:guid}")]
    [RequirePermission(PermissionCodes.DiagramShare)]
    public async Task<IActionResult> RemoveCollaborator(Guid id, Guid collaboratorUserId)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _shares.RemoveCollaboratorAsync(user.ID, user.RealName, id, collaboratorUserId);
        return NoContent();
    }

    [HttpPost("api/diagrams/{id:guid}/transfer")]
    [RequirePermission(PermissionCodes.DiagramTransfer)]
    public async Task<IActionResult> TransferOwnership(Guid id, [FromBody] TransferOwnershipRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _shares.TransferOwnershipAsync(user.ID, user.RealName, id, request.TargetUserName);
        return NoContent();
    }

    /// <summary>
    /// E2 & T7：匿名访客通过分享链接只读浏览。
    /// 虽然标注 [AllowAnonymous] 跳过登录认证，但严格执行三项校验（Token 存在、未过期、未撤销），
    /// 并显式禁用 HTTP 缓存（R3：撤销或过期后立即失效，不保留缓存副本）。
    /// </summary>
    [HttpGet("api/public/share/{token}")]
    [AllowAnonymous]
    public async Task<ActionResult<GuestDiagramDto>> GuestView(string token)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        Response.Headers.Pragma = "no-cache";
        GuestDiagramDto dto = await _shares.ViewByShareTokenAsync(token);
        return Ok(dto);
    }
}
