using Microsoft.EntityFrameworkCore;
using SoftBrand.Crm.Data;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Services;

public class SequenceService(CrmDbContext db)
{
    public async Task<int> NextAsync(string key, CancellationToken ct = default)
    {
        var seq = await db.NumberSequences.FirstOrDefaultAsync(x => x.Key == key, ct);
        if (seq is null)
        {
            seq = new NumberSequence { Key = key, NextValue = 1 };
            db.NumberSequences.Add(seq);
        }

        var value = seq.NextValue;
        seq.NextValue++;
        await db.SaveChangesAsync(ct);
        return value;
    }

    public async Task<string> NextClientCodeAsync(CancellationToken ct = default)
    {
        var n = await NextAsync("client", ct);
        return $"CLI-{n:D4}";
    }

    public Task<int> NextQuoteNumberAsync(CancellationToken ct = default) => NextAsync("quote", ct);
}
