using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Services;

public class EmailService(HttpClient http, IConfiguration config, ILogger<EmailService> logger)
{
    public async Task SendQuoteAsync(Quote quote, string toEmail, string? pdfPath, CancellationToken ct = default)
    {
        var apiKey = config["RESEND_API_KEY"];
        var from = config["EMAIL_FROM"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("Configura RESEND_API_KEY y EMAIL_FROM");

        if (string.IsNullOrWhiteSpace(toEmail))
            throw new InvalidOperationException("El cliente no tiene correo");

        var clientName = quote.Project.Client.Name;
        var subject = $"Cotización {quote.Number} — SoftBrand / {quote.Project.Name}";
        var html = $"""
            <p>Hola {clientName},</p>
            <p>Adjuntamos la cotización <strong>Nro {quote.Number}</strong> para el proyecto <strong>{quote.Project.Name}</strong>.</p>
            <p>Total inicial: <strong>USD ${quote.TotalInstall:N2}</strong></p>
            <p>Quedamos atentos a sus comentarios.</p>
            <p>SoftBrand</p>
            """;

        var attachments = new List<object>();
        if (!string.IsNullOrWhiteSpace(pdfPath) && File.Exists(pdfPath))
        {
            var bytes = await File.ReadAllBytesAsync(pdfPath, ct);
            attachments.Add(new
            {
                filename = Path.GetFileName(pdfPath),
                content = Convert.ToBase64String(bytes)
            });
        }

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        var payload = new
        {
            from,
            to = new[] { toEmail },
            subject,
            html,
            attachments
        };
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var res = await http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            logger.LogError("Resend error {Status}: {Body}", res.StatusCode, body);
            throw new InvalidOperationException($"No se pudo enviar el correo ({(int)res.StatusCode})");
        }
    }
}
