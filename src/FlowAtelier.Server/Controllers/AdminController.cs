using FlowAtelier.Server.Domain;
using FlowAtelier.Server.Models;
using FlowAtelier.Server.Services;
using Identity.Principals;
using Identity.Web;
using Microsoft.AspNetCore.Mvc;

namespace FlowAtelier.Server.Controllers;

/// <summary>
/// 【后台管理接口层】对应 A2-A6（用户管理、三类内置角色只读维护、角色授权、用户授角色、全站元数据审计、操作日志）。
/// 权限声明方式：在每个 Action 上标注 [RequirePermission(权限点)]，由 ASP.NET Core 收集为端点元数据，
/// 请求到达时由 PermissionAuthorizationMiddleware 统一拦截判定（无登录 401 / 无权限 403 / 通过则 _next 放行）。
/// </summary>
[ApiController]
[Route("api/admin")]
public sealed class AdminController : ControllerBase
{
    private readonly RbacAdminService _rbac;
    private readonly AuditLogService _audit;

    public AdminController(RbacAdminService rbac, AuditLogService audit)
    {
        _rbac = rbac;
        _audit = audit;
    }

    [HttpGet("users")]
    [RequirePermission(PermissionCodes.AdminUserManage)]
    public Task<PagedResult<UserDto>> ListUsers([FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        _rbac.ListUsersAsync(keyword, page, pageSize);

    [HttpPost("users")]
    [RequirePermission(PermissionCodes.AdminUserManage)]
    public Task<UserDto> CreateUser([FromBody] CreateUserRequest request)
    {
        IUserPrincipal op = this.RequireCurrentUser();
        return _rbac.CreateUserAsync(op.ID, op.RealName, request);
    }

    [HttpPut("users/{id:guid}/status")]
    [RequirePermission(PermissionCodes.AdminUserManage)]
    public async Task<IActionResult> SetUserStatus(Guid id, [FromBody] UpdateUserStatusRequest request)
    {
        IUserPrincipal op = this.RequireCurrentUser();
        await _rbac.SetUserEnabledAsync(op.ID, op.RealName, id, request.Enabled);
        return NoContent();
    }

    [HttpPut("users/{id:guid}/reset-password")]
    [RequirePermission(PermissionCodes.AdminUserManage)]
    public async Task<IActionResult> ResetPassword(Guid id, [FromBody] ResetPasswordRequest request)
    {
        IUserPrincipal op = this.RequireCurrentUser();
        await _rbac.ResetPasswordAsync(op.ID, op.RealName, id, request.NewPassword);
        return NoContent();
    }

    [HttpPut("users/{id:guid}/roles")]
    [RequirePermission(PermissionCodes.AdminUserManage)]
    public async Task<IActionResult> AssignUserRoles(Guid id, [FromBody] AssignUserRolesRequest request)
    {
        IUserPrincipal op = this.RequireCurrentUser();
        await _rbac.AssignUserRolesAsync(op.ID, op.RealName, id, request.RoleIds);
        return NoContent();
    }

    [HttpGet("roles")]
    [RequirePermission(PermissionCodes.AdminUserManage)]
    public Task<IReadOnlyList<RoleDto>> ListRoles() => _rbac.ListRolesAsync();

    [HttpGet("permissions")]
    [RequirePermission(PermissionCodes.AdminUserManage)]
    public Task<IReadOnlyList<PermissionDto>> ListPermissions() => _rbac.ListPermissionsAsync();

    [HttpPut("roles/{id:guid}/permissions")]
    [RequirePermission(PermissionCodes.AdminUserManage)]
    public async Task<IActionResult> AssignRolePermissions(Guid id, [FromBody] AssignRolePermissionsRequest request)
    {
        IUserPrincipal op = this.RequireCurrentUser();
        await _rbac.AssignRolePermissionsAsync(op.ID, op.RealName, id, request.PermissionIds);
        return NoContent();
    }

    [HttpGet("diagrams/metadata")]
    [RequirePermission(PermissionCodes.AdminMetadataView)]
    public Task<PagedResult<AdminDiagramMetadataDto>> ListAllDiagramMetadata([FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        _rbac.ListAllDiagramMetadataAsync(keyword, page, pageSize);

    [HttpGet("logs")]
    [RequirePermission(PermissionCodes.AdminLogView)]
    public Task<PagedResult<OperationLogDto>> ListLogs(
        [FromQuery] string? operatorName,
        [FromQuery] string? targetType,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20) =>
        _audit.QueryAsync(operatorName, targetType, from, to, page, pageSize);
}
