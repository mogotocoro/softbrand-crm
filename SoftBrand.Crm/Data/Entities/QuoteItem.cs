namespace SoftBrand.Crm.Data.Entities;

public class QuoteItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid QuoteId { get; set; }
    public Quote Quote { get; set; } = null!;
    public string Concept { get; set; } = string.Empty;
    public decimal InstallAmount { get; set; }
    public decimal AnnualAmount { get; set; }
    public int SortOrder { get; set; }
}
