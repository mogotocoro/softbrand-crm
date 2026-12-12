namespace SoftBrand.Crm.Data.Entities;

public enum ProjectStage
{
    Nuevo = 0,
    Contactado = 1,
    Cotizado = 2,
    Negociacion = 3,
    Ganado = 4,
    Perdido = 5
}

public class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public ProjectStage Stage { get; set; } = ProjectStage.Nuevo;
    public decimal? Amount { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Quote> Quotes { get; set; } = new List<Quote>();
    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
