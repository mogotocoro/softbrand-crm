using Microsoft.EntityFrameworkCore;
using SoftBrand.Crm.Data;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Services;

public class DocumentService(CrmDbContext db, IConfiguration config, IWebHostEnvironment env)
{
    public static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".xml", ".webp"
    };

    public const long MaxBytes = 20 * 1024 * 1024;

    public Task<List<Document>> GetForClientAsync(Guid clientId, CancellationToken ct = default) =>
        db.Documents.AsNoTracking()
            .Where(d => d.ClientId == clientId && d.QuoteId == null)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(ct);

    public Task<List<Document>> GetForQuoteAsync(Guid quoteId, CancellationToken ct = default) =>
        db.Documents.AsNoTracking()
            .Where(d => d.QuoteId == quoteId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(ct);

    public Task<Document?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Documents.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<Document> SaveAsync(Stream content, string fileName, string contentType, Guid? clientId, Guid? quoteId, CancellationToken ct = default)
    {
        if (clientId is null && quoteId is null)
            throw new InvalidOperationException("El archivo debe asociarse a un cliente o cotización");

        var ext = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(ext))
            throw new InvalidOperationException("Tipo de archivo no permitido");

        if (quoteId.HasValue && clientId is null)
        {
            var quote = await db.Quotes.Include(q => q.Project).FirstOrDefaultAsync(q => q.Id == quoteId, ct)
                ?? throw new InvalidOperationException("Cotización no encontrada");
            clientId = quote.Project.ClientId;
        }

        var root = config["UPLOAD_DIR"] ?? Path.Combine(env.ContentRootPath, "App_Data", "uploads");
        var folder = Path.Combine(root, "files");
        Directory.CreateDirectory(folder);

        var id = Guid.NewGuid();
        var storedName = $"{id:N}{ext}";
        var fullPath = Path.Combine(folder, storedName);

        await using (var fs = File.Create(fullPath))
        {
            await content.CopyToAsync(fs, ct);
        }

        var info = new FileInfo(fullPath);
        if (info.Length > MaxBytes)
        {
            File.Delete(fullPath);
            throw new InvalidOperationException("El archivo supera 20 MB");
        }

        var doc = new Document
        {
            Id = id,
            ClientId = clientId,
            QuoteId = quoteId,
            FileName = Path.GetFileName(fileName),
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            StoragePath = fullPath,
            SizeBytes = info.Length,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Documents.Add(doc);
        await db.SaveChangesAsync(ct);
        return doc;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var doc = await db.Documents.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (doc is null) return;
        if (File.Exists(doc.StoragePath)) File.Delete(doc.StoragePath);
        db.Documents.Remove(doc);
        await db.SaveChangesAsync(ct);
    }
}
