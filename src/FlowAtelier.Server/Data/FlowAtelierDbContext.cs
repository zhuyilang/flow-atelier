using FlowAtelier.Server.Domain;
using Microsoft.EntityFrameworkCore;

namespace FlowAtelier.Server.Data;

public sealed class FlowAtelierDbContext : DbContext
{
    public FlowAtelierDbContext(DbContextOptions<FlowAtelierDbContext> options) : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<RoleEntity> Roles => Set<RoleEntity>();
    public DbSet<PermissionEntity> Permissions => Set<PermissionEntity>();
    public DbSet<UserRoleEntity> UserRoles => Set<UserRoleEntity>();
    public DbSet<RolePermissionEntity> RolePermissions => Set<RolePermissionEntity>();
    public DbSet<FolderEntity> Folders => Set<FolderEntity>();
    public DbSet<DiagramEntity> Diagrams => Set<DiagramEntity>();
    public DbSet<DiagramVersionEntity> DiagramVersions => Set<DiagramVersionEntity>();
    public DbSet<DiagramCollaboratorEntity> DiagramCollaborators => Set<DiagramCollaboratorEntity>();
    public DbSet<ShareLinkEntity> ShareLinks => Set<ShareLinkEntity>();
    public DbSet<OperationLogEntity> OperationLogs => Set<OperationLogEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserEntity>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.UserName).HasMaxLength(64).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(64).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(256).IsRequired();
            e.HasIndex(x => x.UserName).IsUnique();
        });

        modelBuilder.Entity<RoleEntity>(e =>
        {
            e.ToTable("roles");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(32).IsRequired();
            e.Property(x => x.Description).HasMaxLength(256);
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<PermissionEntity>(e =>
        {
            e.ToTable("permissions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(64).IsRequired();
            e.Property(x => x.Description).HasMaxLength(256).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<UserRoleEntity>(e =>
        {
            e.ToTable("user_roles");
            e.HasKey(x => new { x.UserId, x.RoleId });
            e.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RolePermissionEntity>(e =>
        {
            e.ToTable("role_permissions");
            e.HasKey(x => new { x.RoleId, x.PermissionId });
            e.HasOne(x => x.Role).WithMany(r => r.RolePermissions).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Permission).WithMany(p => p.RolePermissions).HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FolderEntity>(e =>
        {
            e.ToTable("folders");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(128).IsRequired();
            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OwnerId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<DiagramEntity>(e =>
        {
            e.ToTable("diagrams");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.XmlContent).HasColumnType("longtext").IsRequired();
            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Folder).WithMany().HasForeignKey(x => x.FolderId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.OwnerId, x.IsDeleted, x.UpdatedAt });
            e.HasIndex(x => x.FolderId);
            e.HasIndex(x => x.Title);
        });

        modelBuilder.Entity<DiagramVersionEntity>(e =>
        {
            e.ToTable("diagram_versions");
            e.HasKey(x => x.Id);
            e.Property(x => x.XmlContent).HasColumnType("longtext").IsRequired();
            e.Property(x => x.Note).HasMaxLength(200);
            e.HasOne(x => x.Diagram).WithMany(d => d.Versions).HasForeignKey(x => x.DiagramId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SavedByUser).WithMany().HasForeignKey(x => x.SavedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DiagramId, x.VersionNumber }).IsUnique();
        });

        modelBuilder.Entity<DiagramCollaboratorEntity>(e =>
        {
            e.ToTable("diagram_collaborators");
            e.HasKey(x => x.Id);
            e.Property(x => x.AccessLevel).HasMaxLength(16).IsRequired();
            e.HasOne(x => x.Diagram).WithMany(d => d.Collaborators).HasForeignKey(x => x.DiagramId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.DiagramId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<ShareLinkEntity>(e =>
        {
            e.ToTable("share_links");
            e.HasKey(x => x.Id);
            e.Property(x => x.Token).HasMaxLength(64).IsRequired();
            e.HasOne(x => x.Diagram).WithMany(d => d.ShareLinks).HasForeignKey(x => x.DiagramId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.Token).IsUnique();
            e.HasIndex(x => new { x.DiagramId, x.IsRevoked });
        });

        modelBuilder.Entity<OperationLogEntity>(e =>
        {
            e.ToTable("operation_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.OperatorName).HasMaxLength(64).IsRequired();
            e.Property(x => x.Action).HasMaxLength(64).IsRequired();
            e.Property(x => x.TargetType).HasMaxLength(64).IsRequired();
            e.Property(x => x.TargetId).HasMaxLength(64);
            e.Property(x => x.TargetName).HasMaxLength(200);
            e.Property(x => x.Detail).HasMaxLength(500);
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.OperatorName);
            e.HasIndex(x => x.TargetType);
        });
    }
}
