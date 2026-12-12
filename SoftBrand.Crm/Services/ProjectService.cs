using Microsoft.EntityFrameworkCore;
using SoftBrand.Crm.Data;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Services;

public class ProjectService(CrmDbContext db)
{
    public static readonly ProjectStage[] PipelineStages =
    [
        ProjectStage.Nuevo,
        ProjectStage.Contactado,
        ProjectStage.Cotizado,
        ProjectStage.Negociacion,
        ProjectStage.Ganado,
        ProjectStage.Perdido
    ];

    public Task<List<Project>> GetByClientAsync(Guid clientId, CancellationToken ct = default) =>
        db.Projects.AsNoTracking()
            .Where(p => p.ClientId == clientId)
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync(ct);

    public Task<List<Project>> GetPipelineAsync(CancellationToken ct = default) =>
        db.Projects.AsNoTracking()
            .Include(p => p.Client)
            .OrderBy(p => p.Stage)
            .ThenByDescending(p => p.UpdatedAt)
            .ToListAsync(ct);

    public Task<Project?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Projects
            .Include(p => p.Client)
            .Include(p => p.Activities.OrderByDescending(a => a.OccurredAt))
            .Include(p => p.Quotes.OrderByDescending(q => q.Number))
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Project> CreateAsync(Project project, CancellationToken ct = default)
    {
        project.Id = Guid.NewGuid();
        project.Name = project.Name.Trim();
        project.CreatedAt = project.UpdatedAt = DateTimeOffset.UtcNow;
        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        return project;
    }

    public async Task UpdateAsync(Project project, CancellationToken ct = default)
    {
        var existing = await db.Projects.FirstOrDefaultAsync(p => p.Id == project.Id, ct)
            ?? throw new InvalidOperationException("Proyecto no encontrado");

        existing.Name = project.Name.Trim();
        existing.Stage = project.Stage;
        existing.Amount = project.Amount;
        existing.Notes = string.IsNullOrWhiteSpace(project.Notes) ? null : project.Notes.Trim();
        existing.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task SetStageAsync(Guid id, ProjectStage stage, CancellationToken ct = default)
    {
        var existing = await db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new InvalidOperationException("Proyecto no encontrado");
        existing.Stage = stage;
        existing.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var existing = await db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (existing is null) return;
        db.Projects.Remove(existing);
        await db.SaveChangesAsync(ct);
    }
}
