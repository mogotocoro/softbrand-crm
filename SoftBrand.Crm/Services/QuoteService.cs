using Microsoft.EntityFrameworkCore;
using SoftBrand.Crm.Data;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Services;

public class QuoteService(CrmDbContext db, SequenceService sequences)
{
    public Task<Quote?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Quotes
            .Include(q => q.Items.OrderBy(i => i.SortOrder))
            .Include(q => q.Documents.OrderByDescending(d => d.CreatedAt))
            .Include(q => q.Project).ThenInclude(p => p.Client)
            .FirstOrDefaultAsync(q => q.Id == id, ct);

    public Task<List<Quote>> GetByProjectAsync(Guid projectId, CancellationToken ct = default) =>
        db.Quotes.AsNoTracking()
            .Include(q => q.Items)
            .Where(q => q.ProjectId == projectId)
            .OrderByDescending(q => q.Number)
            .ToListAsync(ct);

    public async Task<Quote> CreateAsync(Quote quote, CancellationToken ct = default)
    {
        quote.Id = Guid.NewGuid();
        quote.Number = await sequences.NextQuoteNumberAsync(ct);
        quote.CreatedAt = quote.UpdatedAt = DateTimeOffset.UtcNow;
        NormalizeDiscount(quote);

        var order = 0;
        foreach (var item in quote.Items)
        {
            item.Id = Guid.NewGuid();
            item.QuoteId = quote.Id;
            item.SortOrder = order++;
        }

        db.Quotes.Add(quote);

        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == quote.ProjectId, ct);
        if (project is not null)
        {
            project.UpdatedAt = DateTimeOffset.UtcNow;
            if (project.Stage is ProjectStage.Nuevo or ProjectStage.Contactado)
                project.Stage = ProjectStage.Cotizado;
        }

        await db.SaveChangesAsync(ct);
        return (await GetAsync(quote.Id, ct))!;
    }

    public async Task UpdateAsync(Quote quote, CancellationToken ct = default)
    {
        var existing = await db.Quotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quote.Id, ct)
            ?? throw new InvalidOperationException("Cotización no encontrada");

        existing.QuoteDate = quote.QuoteDate;
        existing.ValidUntil = quote.ValidUntil;
        existing.Description = quote.Description.Trim();
        existing.Scope = quote.Scope.Trim();
        existing.Conditions = quote.Conditions.Trim();
        existing.Status = quote.Status;
        existing.DiscountType = quote.DiscountType;
        existing.DiscountValue = quote.DiscountValue;
        existing.DiscountLabel = quote.DiscountLabel;
        NormalizeDiscount(existing);
        existing.UpdatedAt = DateTimeOffset.UtcNow;

        db.QuoteItems.RemoveRange(existing.Items);
        existing.Items.Clear();
        var order = 0;
        foreach (var item in quote.Items)
        {
            existing.Items.Add(new QuoteItem
            {
                Id = Guid.NewGuid(),
                QuoteId = existing.Id,
                Concept = item.Concept.Trim(),
                InstallAmount = item.InstallAmount,
                AnnualAmount = item.AnnualAmount,
                SortOrder = order++
            });
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task SetPdfPathAsync(Guid id, string path, CancellationToken ct = default)
    {
        var q = await db.Quotes.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Cotización no encontrada");
        q.PdfPath = path;
        q.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task MarkSentAsync(Guid id, CancellationToken ct = default)
    {
        var q = await db.Quotes.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Cotización no encontrada");
        q.Status = QuoteStatus.Sent;
        q.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private static void NormalizeDiscount(Quote quote)
    {
        if (quote.DiscountType == DiscountType.None || quote.DiscountValue <= 0)
        {
            quote.DiscountType = DiscountType.None;
            quote.DiscountValue = 0;
            quote.DiscountLabel = null;
        }
        else
        {
            quote.DiscountLabel = string.IsNullOrWhiteSpace(quote.DiscountLabel) ? null : quote.DiscountLabel.Trim();
        }
    }
}
