namespace FlowAtelier.Server.Models;

// ── 通用分页 ──
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

// ── A1: 认证 ──
public sealed record LoginRequest(string UserName, string Password);
public sealed record LoginResponse(string Token, DateTime ExpiresAt, UserDto User, IReadOnlyCollection<string> Permissions);
public sealed record ChangePasswordRequest(string OldPassword, string NewPassword);

// ── A2-A5: RBAC0 管理 ──
public sealed record UserDto(
    Guid Id,
    string UserName,
    string DisplayName,
    bool Enabled,
    IReadOnlyList<string> Roles,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record CreateUserRequest(string UserName, string DisplayName, string Password, List<Guid>? RoleIds);
public sealed record UpdateUserStatusRequest(bool Enabled);
public sealed record ResetPasswordRequest(string NewPassword);
public sealed record AssignUserRolesRequest(List<Guid> RoleIds);

public sealed record RoleDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsBuiltIn,
    IReadOnlyList<string> PermissionCodes);

public sealed record AssignRolePermissionsRequest(List<Guid> PermissionIds);
public sealed record PermissionDto(Guid Id, string Code, string Description);

// ── A6: 操作日志 ──
public sealed record OperationLogDto(
    Guid Id,
    string OperatorName,
    string Action,
    string TargetType,
    string? TargetId,
    string? TargetName,
    string? Detail,
    DateTime CreatedAt);

// ── C1: 文件夹 ──
public sealed record FolderDto(Guid Id, string Name, int DiagramCount, DateTime CreatedAt, DateTime UpdatedAt);
public sealed record FolderUpsertRequest(string Name);

// ── B1-B7 & D1-D3 & F1-F2: 图文档与版本 ──
public sealed record DiagramListItemDto(
    Guid Id,
    string Title,
    Guid OwnerId,
    string OwnerName,
    Guid? FolderId,
    string? FolderName,
    int XmlSizeBytes,
    int CurrentVersion,
    bool HasActiveShareLink,
    int ShareVisitCount,
    int CollaboratorCount,
    string AccessRole, // "Owner" | "Edit" | "View"
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? DeletedAt);

public sealed record DiagramDetailDto(
    Guid Id,
    string Title,
    Guid OwnerId,
    string OwnerName,
    Guid? FolderId,
    string? FolderName,
    string XmlContent,
    int XmlSizeBytes,
    int CurrentVersion,
    string AccessRole,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record CreateDiagramRequest(string Title, Guid? FolderId, string? XmlContent);
public sealed record SaveDiagramRequest(string XmlContent, int BaseVersion, bool ForceOverwrite = false, string? Note = null);
public sealed record RenameDiagramRequest(string Title);
public sealed record MoveDiagramRequest(Guid? FolderId);
public sealed record CopyDiagramRequest(string? NewTitle, Guid? FolderId);

public sealed record DiagramVersionItemDto(
    Guid Id,
    int VersionNumber,
    int XmlSizeBytes,
    string SavedByName,
    string? Note,
    DateTime CreatedAt);

public sealed record DiagramVersionDetailDto(
    Guid Id,
    int VersionNumber,
    string XmlContent,
    string SavedByName,
    string? Note,
    DateTime CreatedAt);

// ── E1-E5: 分享与协作者 ──
public sealed record CreateShareLinkRequest(int? ValidDays);
public sealed record ShareLinkDto(
    Guid Id,
    string Token,
    DateTime? ExpiresAt,
    bool IsRevoked,
    bool IsValid,
    int VisitCount,
    DateTime CreatedAt);

public sealed record CollaboratorDto(
    Guid Id,
    Guid UserId,
    string UserName,
    string DisplayName,
    string AccessLevel,
    DateTime UpdatedAt);

public sealed record AddCollaboratorRequest(string UserName, string AccessLevel);
public sealed record UpdateCollaboratorRequest(string AccessLevel);
public sealed record TransferOwnershipRequest(string TargetUserName);

public sealed record ShareStatusDto(
    ShareLinkDto? ActiveLink,
    IReadOnlyList<CollaboratorDto> Collaborators);

public sealed record GuestDiagramDto(
    string Title,
    string OwnerName,
    string XmlContent,
    int CurrentVersion,
    DateTime UpdatedAt);

// ── Admin 全站元数据（严禁包含 XmlContent） ──
public sealed record AdminDiagramMetadataDto(
    Guid Id,
    string Title,
    string OwnerUserName,
    string OwnerDisplayName,
    int XmlSizeBytes,
    int CurrentVersion,
    bool IsDeleted,
    DateTime CreatedAt,
    DateTime UpdatedAt);
