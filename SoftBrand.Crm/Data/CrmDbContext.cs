using Microsoft.EntityFrameworkCore;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Data;

public class CrmDbContext(DbContextOptions<CrmDbContext> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Client>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(32);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Ruc).HasMaxLength(40);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.PhoneCountryCode).HasMaxLength(8);
            e.Property(x => x.PhoneNumber).HasMaxLength(40);
        });

        modelBuilder.Entity<Project>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.Client).WithMany(c => c.Projects).HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ClientId, x.Stage });
        });

        modelBuilder.Entity<Activity>(e =>
        {
            e.Property(x => x.Subject).HasMaxLength(500).IsRequired();
            e.HasOne(x => x.Project).WithMany(p => p.Activities).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.OccurredAt);
        });

        modelBuilder.Entity<Quote>(e =>
        {
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.DiscountValue).HasPrecision(18, 2);
            e.Property(x => x.DiscountLabel).HasMaxLength(120);
            e.HasOne(x => x.Project).WithMany(p => p.Quotes).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuoteItem>(e =>
        {
            e.Property(x => x.Concept).HasMaxLength(300).IsRequired();
            e.Property(x => x.InstallAmount).HasPrecision(18, 2);
            e.Property(x => x.AnnualAmount).HasPrecision(18, 2);
            e.HasOne(x => x.Quote).WithMany(q => q.Items).HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Document>(e =>
        {
            e.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(120);
            e.Property(x => x.StoragePath).HasMaxLength(500);
            e.HasOne(x => x.Client).WithMany(c => c.Documents).HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Quote).WithMany(q => q.Documents).HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<NumberSequence>(e =>
        {
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(40);
        });
    }
}
