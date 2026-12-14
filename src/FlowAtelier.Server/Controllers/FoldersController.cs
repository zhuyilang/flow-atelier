using FlowAtelier.Server.Domain;
using FlowAtelier.Server.Models;
using FlowAtelier.Server.Services;
using Identity.Principals;
using Identity.Web;
using Microsoft.AspNetCore.Mvc;

namespace FlowAtelier.Server.Controllers;

[ApiController]
[Route("api/folders")]
public sealed class FoldersController : ControllerBase
{
    private readonly DiagramService _diagrams;

    public FoldersController(DiagramService diagrams)
    {
        _diagrams = diagrams;
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.DiagramCreate, PermissionCodes.DiagramEditOwn)]
    public Task<IReadOnlyList<FolderDto>> List()
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.ListFoldersAsync(user.ID);
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.DiagramCreate)]
    public Task<FolderDto> Create([FromBody] FolderUpsertRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.CreateFolderAsync(user.ID, user.RealName, request.Name);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(PermissionCodes.DiagramEditOwn)]
    public Task<FolderDto> Rename(Guid id, [FromBody] FolderUpsertRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.RenameFolderAsync(user.ID, user.RealName, id, request.Name);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(PermissionCodes.DiagramDeleteOwn)]
    public async Task<IActionResult> Delete(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _diagrams.DeleteFolderAsync(user.ID, user.RealName, id);
        return NoContent();
    }
}
