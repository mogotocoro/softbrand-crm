using Microsoft.EntityFrameworkCore;
using SoftBrand.Crm.Data;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Services;

public class ClientService(CrmDbContext db, SequenceService sequences)
{
    public Task<List<Client>> SearchAsync(string? q, CancellationToken ct = default)
    {
        var query = db.Clients.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(term) ||
                c.Code.ToLower().Contains(term) ||
                (c.Ruc != null && c.Ruc.ToLower().Contains(term)) ||
                (c.Email != null && c.Email.ToLower().Contains(term)));
        }

        return query.OrderByDescending(c => c.UpdatedAt).ToListAsync(ct);
    }

    public Task<Client?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Clients
            .Include(c => c.Projects.OrderByDescending(p => p.UpdatedAt))
            .Include(c => c.Documents.OrderByDescending(d => d.CreatedAt))
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<Client> CreateAsync(Client client, CancellationToken ct = default)
    {
        client.Id = Guid.NewGuid();
        client.Code = await sequences.NextClientCodeAsync(ct);
        client.PhoneCountryCode = string.IsNullOrWhiteSpace(client.PhoneCountryCode) ? "507" : client.PhoneCountryCode.Trim();
        client.CreatedAt = client.UpdatedAt = DateTimeOffset.UtcNow;
        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);
        return client;
    }

    public async Task UpdateAsync(Client client, CancellationToken ct = default)
    {
        var existing = await db.Clients.FirstOrDefaultAsync(c => c.Id == client.Id, ct)
            ?? throw new InvalidOperationException("Cliente no encontrado");

        existing.Name = client.Name.Trim();
        existing.Ruc = NullIfEmpty(client.Ruc);
        existing.Email = NullIfEmpty(client.Email);
        existing.PhoneCountryCode = string.IsNullOrWhiteSpace(client.PhoneCountryCode) ? "507" : client.PhoneCountryCode.Trim();
        existing.PhoneNumber = NullIfEmpty(client.PhoneNumber);
        existing.Observation = NullIfEmpty(client.Observation);
        existing.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var existing = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (existing is null) return;
        db.Clients.Remove(existing);
        await db.SaveChangesAsync(ct);
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
