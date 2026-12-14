namespace FlowAtelier.Server.Domain;

/// <summary>
/// 系统内置的三类角色常量（严禁增减或改名）。
/// </summary>
public static class BuiltInRoles
{
    public static readonly Guid GuestId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid UserId = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid AdminId = Guid.Parse("10000000-0000-0000-0000-000000000003");

    public const string Guest = "Guest";
    public const string User = "User";
    public const string Admin = "Admin";
}

/// <summary>
/// 题目规定的 11 个标准权限点常量。
/// </summary>
public static class PermissionCodes
{
    public const string DiagramViewShared = "diagram.view_shared";
    public const string DiagramCreate = "diagram.create";
    public const string DiagramEditOwn = "diagram.edit_own";
    public const string DiagramDeleteOwn = "diagram.delete_own";
    public const string DiagramShare = "diagram.share";
    public const string DiagramTransfer = "diagram.transfer";
    public const string DiagramRestore = "diagram.restore";
    public const string DiagramEditShared = "diagram.edit_shared";
    public const string AdminUserManage = "admin.user_manage";
    public const string AdminMetadataView = "admin.metadata_view";
    public const string AdminLogView = "admin.log_view";

    public static readonly (string Code, string Description)[] All =
    [
        (DiagramViewShared, "访客通过有效分享链接只读查看流程图"),
        (DiagramCreate, "新建流程图与导入 .drawio 文件"),
        (DiagramEditOwn, "编辑、保存、重命名、复制与导出自己拥有的流程图"),
        (DiagramDeleteOwn, "删除自己拥有的流程图（移入回收站或彻底删除）"),
        (DiagramShare, "生成/撤销分享链接、管理协作者与查看分享状态"),
        (DiagramTransfer, "将自己拥有的流程图所有权转交他人"),
        (DiagramRestore, "从回收站还原自己删除的流程图"),
        (DiagramEditShared, "编辑、保存、复制与导出被授予编辑权的共享流程图"),
        (AdminUserManage, "管理员用户管理、角色查看与授权维护"),
        (AdminMetadataView, "管理员查看全站图文档元数据（不含绘制内容）"),
        (AdminLogView, "管理员按条件检索系统操作日志")
    ];
}

public static class CollaboratorAccess
{
    public const string View = "View";
    public const string Edit = "Edit";
}

public static class SystemLimits
{
    /// <summary>单图 XML 最大允许体积：5 MB（T4）。</summary>
    public const int MaxDiagramXmlBytes = 5 * 1024 * 1024;

    /// <summary>每张图最多保留的历史版本快照数量（R7）。</summary>
    public const int MaxVersionSnapshots = 20;

    /// <summary>回收站保留天数（R8）。</summary>
    public const int TrashRetentionDays = 30;
}
