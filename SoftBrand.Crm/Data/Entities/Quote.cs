namespace SoftBrand.Crm.Data.Entities;

public enum QuoteStatus
{
    Draft = 0,
    Sent = 1,
    Accepted = 2,
    Rejected = 3
}

public enum DiscountType
{
    None = 0,
    Percent = 1,
    Fixed = 2
}

public class Quote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public int Number { get; set; }
    public DateOnly QuoteDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly? ValidUntil { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string Conditions { get; set; } = string.Empty;
    public QuoteStatus Status { get; set; } = QuoteStatus.Draft;
    public DiscountType DiscountType { get; set; } = DiscountType.None;
    public decimal DiscountValue { get; set; }
    public string? DiscountLabel { get; set; }
    public string? PdfPath { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<QuoteItem> Items { get; set; } = new List<QuoteItem>();
    public ICollection<Document> Documents { get; set; } = new List<Document>();

    public decimal SubtotalInstall => Items.Sum(i => i.InstallAmount);
    public decimal SubtotalAnnual => Items.Sum(i => i.AnnualAmount);

    public decimal DiscountOnInstall
    {
        get
        {
            if (DiscountType == DiscountType.None || DiscountValue <= 0) return 0;
            return DiscountType == DiscountType.Percent
                ? Math.Round(SubtotalInstall * DiscountValue / 100m, 2)
                : Math.Min(DiscountValue, SubtotalInstall);
        }
    }

    public decimal TotalInstall => Math.Max(0, SubtotalInstall - DiscountOnInstall);
    public bool HasDiscount => DiscountType != DiscountType.None && DiscountValue > 0;
}
