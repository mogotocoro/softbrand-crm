namespace SoftBrand.Crm.Data.Entities;

public enum ActivityType
{
    Llamada = 0,
    Correo = 1,
    WhatsApp = 2,
    Nota = 3
}

public class Activity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public ActivityType Type { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string? Response { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
