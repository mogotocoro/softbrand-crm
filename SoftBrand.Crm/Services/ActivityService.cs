using Microsoft.EntityFrameworkCore;
using SoftBrand.Crm.Data;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Services;

public class ActivityService(CrmDbContext db)
{
    public Task<List<Activity>> GetByProjectAsync(Guid projectId, CancellationToken ct = default) =>
        db.Activities.AsNoTracking()
            .Where(a => a.ProjectId == projectId)
            .OrderByDescending(a => a.OccurredAt)
            .ToListAsync(ct);

    public Task<List<Activity>> GetByClientAsync(Guid clientId, CancellationToken ct = default) =>
        db.Activities.AsNoTracking()
            .Include(a => a.Project)
            .Where(a => a.Project.ClientId == clientId)
            .OrderByDescending(a => a.OccurredAt)
            .Take(50)
            .ToListAsync(ct);

    public Task<List<Activity>> RecentAsync(int take = 30, CancellationToken ct = default) =>
        db.Activities.AsNoTracking()
            .Include(a => a.Project).ThenInclude(p => p.Client)
            .OrderByDescending(a => a.OccurredAt)
            .Take(take)
            .ToListAsync(ct);

    public async Task<Activity> CreateAsync(Activity activity, CancellationToken ct = default)
    {
        activity.Id = Guid.NewGuid();
        activity.Subject = activity.Subject.Trim();
        activity.Response = string.IsNullOrWhiteSpace(activity.Response) ? null : activity.Response.Trim();
        activity.CreatedAt = DateTimeOffset.UtcNow;
        if (activity.OccurredAt == default) activity.OccurredAt = DateTimeOffset.UtcNow;

        db.Activities.Add(activity);

        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == activity.ProjectId, ct);
        if (project is not null) project.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        return activity;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var existing = await db.Activities.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (existing is null) return;
        db.Activities.Remove(existing);
        await db.SaveChangesAsync(ct);
    }
}
