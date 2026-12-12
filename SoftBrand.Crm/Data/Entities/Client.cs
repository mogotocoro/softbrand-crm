namespace SoftBrand.Crm.Data.Entities;

public class Client
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Ruc { get; set; }
    public string? Email { get; set; }
    /// <summary>ISO country calling code without +, e.g. 507</summary>
    public string PhoneCountryCode { get; set; } = "507";
    public string? PhoneNumber { get; set; }
    public string? Observation { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Project> Projects { get; set; } = new List<Project>();
    public ICollection<Document> Documents { get; set; } = new List<Document>();

    public string? WhatsAppE164
    {
        get
        {
            if (string.IsNullOrWhiteSpace(PhoneNumber)) return null;
            var digits = new string(PhoneNumber.Where(char.IsDigit).ToArray());
            var cc = new string(PhoneCountryCode.Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(digits) || string.IsNullOrEmpty(cc)) return null;
            return $"+{cc}{digits}";
        }
    }
}
