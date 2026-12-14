using FlowAtelier.Server.Data;
using FlowAtelier.Server.Domain;
using FlowAtelier.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowAtelier.Server.Services;

public sealed class AuditLogService
{
    private readonly FlowAtelierDbContext _db;

    public AuditLogService(FlowAtelierDbContext db)
    {
        _db = db;
    }

    public async Task WriteAsync(
        Guid? operatorId,
        string operatorName,
        string action,
        string targetType,
        string? targetId = null,
        string? targetName = null,
        string? detail = null)
    {
        _db.OperationLogs.Add(new OperationLogEntity
        {
            OperatorId = operatorId,
            OperatorName = operatorName,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            TargetName = targetName,
            Detail = detail,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    public async Task<PagedResult<OperationLogDto>> QueryAsync(
        string? operatorName,
        string? targetType,
        DateTime? from,
        DateTime? to,
        int page = 1,
        int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<OperationLogEntity> query = _db.OperationLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(operatorName))
            query = query.Where(l => l.OperatorName.Contains(operatorName.Trim()));
        if (!string.IsNullOrWhiteSpace(targetType))
            query = query.Where(l => l.TargetType == targetType.Trim());
        if (from.HasValue)
            query = query.Where(l => l.CreatedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(l => l.CreatedAt <= to.Value);

        int total = await query.CountAsync();
        List<OperationLogDto> items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new OperationLogDto(
                l.Id,
                l.OperatorName,
                l.Action,
                l.TargetType,
                l.TargetId,
                l.TargetName,
                l.Detail,
                l.CreatedAt))
            .ToListAsync();

        return new PagedResult<OperationLogDto>(items, total, page, pageSize);
    }
}
