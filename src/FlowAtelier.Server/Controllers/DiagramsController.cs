using System.Text;
using FlowAtelier.Server.Domain;
using FlowAtelier.Server.Models;
using FlowAtelier.Server.Services;
using Identity.Principals;
using Identity.Web;
using Microsoft.AspNetCore.Mvc;

namespace FlowAtelier.Server.Controllers;

[ApiController]
[Route("api/diagrams")]
public sealed class DiagramsController : ControllerBase
{
    private readonly DiagramService _diagrams;

    public DiagramsController(DiagramService diagrams)
    {
        _diagrams = diagrams;
    }

    [HttpGet("my")]
    [RequirePermission(PermissionCodes.DiagramCreate, PermissionCodes.DiagramEditOwn)]
    public Task<PagedResult<DiagramListItemDto>> ListMy(
        [FromQuery] string? keyword,
        [FromQuery] Guid? folderId,
        [FromQuery] bool rootOnly = false,
        [FromQuery] DateTime? createdFrom = null,
        [FromQuery] DateTime? createdTo = null,
        [FromQuery] string? sortBy = "updatedAt",
        [FromQuery] bool desc = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.ListMyDiagramsAsync(user.ID, keyword, folderId, rootOnly, createdFrom, createdTo, sortBy, desc, page, pageSize);
    }

    [HttpGet("shared")]
    [RequirePermission(PermissionCodes.DiagramEditShared, PermissionCodes.DiagramCreate)]
    public Task<PagedResult<DiagramListItemDto>> ListShared(
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.ListSharedWithMeAsync(user.ID, keyword, page, pageSize);
    }

    [HttpGet("trash")]
    [RequirePermission(PermissionCodes.DiagramRestore, PermissionCodes.DiagramDeleteOwn)]
    public Task<PagedResult<DiagramListItemDto>> ListTrash([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.ListTrashAsync(user.ID, page, pageSize);
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.DiagramCreate)]
    public Task<DiagramDetailDto> Create([FromBody] CreateDiagramRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.CreateDiagramAsync(user.ID, user.RealName, request);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(PermissionCodes.DiagramEditOwn, PermissionCodes.DiagramEditShared)]
    public Task<DiagramDetailDto> GetDetail(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.GetDiagramDetailAsync(user.ID, id);
    }

    [HttpPut("{id:guid}/save")]
    [RequirePermission(PermissionCodes.DiagramEditOwn, PermissionCodes.DiagramEditShared)]
    public Task<DiagramDetailDto> Save(Guid id, [FromBody] SaveDiagramRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.SaveDiagramAsync(user.ID, user.RealName, id, request);
    }

    [HttpPut("{id:guid}/rename")]
    [RequirePermission(PermissionCodes.DiagramEditOwn)]
    public async Task<IActionResult> Rename(Guid id, [FromBody] RenameDiagramRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _diagrams.RenameDiagramAsync(user.ID, user.RealName, id, request.Title);
        return NoContent();
    }

    [HttpPut("{id:guid}/move")]
    [RequirePermission(PermissionCodes.DiagramEditOwn)]
    public async Task<IActionResult> Move(Guid id, [FromBody] MoveDiagramRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _diagrams.MoveDiagramAsync(user.ID, user.RealName, id, request.FolderId);
        return NoContent();
    }

    [HttpPost("{id:guid}/copy")]
    [RequirePermission(PermissionCodes.DiagramCreate)]
    public Task<DiagramDetailDto> Copy(Guid id, [FromBody] CopyDiagramRequest request)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.CopyDiagramAsync(user.ID, user.RealName, id, request);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(PermissionCodes.DiagramDeleteOwn)]
    public async Task<IActionResult> SoftDelete(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _diagrams.SoftDeleteDiagramAsync(user.ID, user.RealName, id);
        return NoContent();
    }

    [HttpPost("{id:guid}/restore")]
    [RequirePermission(PermissionCodes.DiagramRestore)]
    public async Task<IActionResult> Restore(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _diagrams.RestoreDiagramAsync(user.ID, user.RealName, id);
        return NoContent();
    }

    [HttpDelete("{id:guid}/permanent")]
    [RequirePermission(PermissionCodes.DiagramDeleteOwn)]
    public async Task<IActionResult> PermanentDelete(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        await _diagrams.PermanentDeleteDiagramAsync(user.ID, user.RealName, id);
        return NoContent();
    }

    [HttpGet("{id:guid}/versions")]
    [RequirePermission(PermissionCodes.DiagramEditOwn, PermissionCodes.DiagramEditShared)]
    public Task<IReadOnlyList<DiagramVersionItemDto>> ListVersions(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.ListVersionsAsync(user.ID, id);
    }

    [HttpGet("{id:guid}/versions/{versionNumber:int}")]
    [RequirePermission(PermissionCodes.DiagramEditOwn, PermissionCodes.DiagramEditShared)]
    public Task<DiagramVersionDetailDto> GetVersionDetail(Guid id, int versionNumber)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.GetVersionDetailAsync(user.ID, id, versionNumber);
    }

    [HttpPost("{id:guid}/versions/{versionNumber:int}/rollback")]
    [RequirePermission(PermissionCodes.DiagramEditOwn, PermissionCodes.DiagramEditShared)]
    public Task<DiagramDetailDto> Rollback(Guid id, int versionNumber)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        return _diagrams.RollbackVersionAsync(user.ID, user.RealName, id, versionNumber);
    }

    /// <summary>
    /// F1 & T8：导出原始 .drawio XML 文件下载。
    /// </summary>
    [HttpGet("{id:guid}/export/drawio")]
    [RequirePermission(PermissionCodes.DiagramEditOwn, PermissionCodes.DiagramEditShared)]
    public async Task<IActionResult> ExportDrawio(Guid id)
    {
        IUserPrincipal user = this.RequireCurrentUser();
        DiagramDetailDto detail = await _diagrams.GetDiagramDetailAsync(user.ID, id);
        byte[] bytes = Encoding.UTF8.GetBytes(detail.XmlContent);
        return File(bytes, "application/xml; charset=utf-8", $"{detail.Title}.drawio");
    }
}
