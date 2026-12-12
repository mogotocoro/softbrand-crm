using SoftBrand.Crm.Data.Entities;
using System.Net;

namespace SoftBrand.Crm.Services;

public class WhatsAppLinkService(IConfiguration config)
{
    public string? BuildQuoteShareUrl(Client client, Quote quote)
    {
        var e164 = client.WhatsAppE164;
        if (string.IsNullOrWhiteSpace(e164)) return null;

        var digits = e164.TrimStart('+');
        var baseUrl = (config["PUBLIC_BASE_URL"] ?? "").TrimEnd('/');
        var pdfHint = string.IsNullOrWhiteSpace(baseUrl)
            ? "Te comparto la cotización en PDF."
            : $"PDF: {baseUrl}/api/quotes/{quote.Id}/pdf";

        var text = $"""
            Hola {client.Name}, te comparto la cotización SoftBrand Nro {quote.Number} del proyecto "{quote.Project.Name}".
            Total inicial: USD ${quote.TotalInstall:N2}.
            {pdfHint}
            """;

        return $"https://wa.me/{digits}?text={WebUtility.UrlEncode(text)}";
    }
}
