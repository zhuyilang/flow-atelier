namespace FlowAtelier.Server.Domain;

public sealed class UserEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string UserName { get; set; }
    public required string DisplayName { get; set; }
    public required string PasswordHash { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<UserRoleEntity> UserRoles { get; set; } = [];
}

public sealed class RoleEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsBuiltIn { get; set; } = true;

    public ICollection<UserRoleEntity> UserRoles { get; set; } = [];
    public ICollection<RolePermissionEntity> RolePermissions { get; set; } = [];
}

public sealed class PermissionEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Description { get; set; }

    public ICollection<RolePermissionEntity> RolePermissions { get; set; } = [];
}
public sealed class UserRoleEntity
{
    public Guid UserId { get; set; }
    public UserEntity User { get; set; } = null!;

    public Guid RoleId { get; set; }
    public RoleEntity Role { get; set; } = null!;
}

public sealed class RolePermissionEntity
{
    public Guid RoleId { get; set; }
    public RoleEntity Role { get; set; } = null!;

    public Guid PermissionId { get; set; }
    public PermissionEntity Permission { get; set; } = null!;
}

public sealed class FolderEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerId { get; set; }
    public UserEntity Owner { get; set; } = null!;
    public required string Name { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class DiagramEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Title { get; set; }
    public Guid OwnerId { get; set; }
    public UserEntity Owner { get; set; } = null!;
    public Guid? FolderId { get; set; }
    public FolderEntity? Folder { get; set; }

    /// <summary>
    /// 图的原始 XML 内容：服务端原样存储与回传，不解析、不校验、不改写（R10 / T4）。
    /// </summary>
    public required string XmlContent { get; set; }
    public int XmlSizeBytes { get; set; }

    /// <summary>
    /// 递增版本号，同时用于并发保存的乐观锁冲突检测（R6 / R7）。
    /// </summary>
    public int CurrentVersion { get; set; } = 1;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<DiagramVersionEntity> Versions { get; set; } = [];
    public ICollection<DiagramCollaboratorEntity> Collaborators { get; set; } = [];
    public ICollection<ShareLinkEntity> ShareLinks { get; set; } = [];
}

public sealed class DiagramVersionEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DiagramId { get; set; }
    public DiagramEntity Diagram { get; set; } = null!;
    public int VersionNumber { get; set; }
    public required string XmlContent { get; set; }
    public int XmlSizeBytes { get; set; }
    public Guid SavedByUserId { get; set; }
    public UserEntity SavedByUser { get; set; } = null!;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class DiagramCollaboratorEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DiagramId { get; set; }
    public DiagramEntity Diagram { get; set; } = null!;
    public Guid UserId { get; set; }
    public UserEntity User { get; set; } = null!;
    /// <summary>View 或 Edit（R4）。</summary>
    public required string AccessLevel { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ShareLinkEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DiagramId { get; set; }
    public DiagramEntity Diagram { get; set; } = null!;
    public required string Token { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime? RevokedAt { get; set; }
    public int VisitCount { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class OperationLogEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? OperatorId { get; set; }
    public required string OperatorName { get; set; }
    public required string Action { get; set; }
    public required string TargetType { get; set; }
    public string? TargetId { get; set; }
    public string? TargetName { get; set; }
    public string? Detail { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
