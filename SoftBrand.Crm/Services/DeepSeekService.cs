using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SoftBrand.Crm.Services;

public class DeepSeekDraftResult
{
    public string Description { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string Conditions { get; set; } = string.Empty;
}

public class DeepSeekService(HttpClient http, IConfiguration config, ILogger<DeepSeekService> logger)
{
    public async Task<DeepSeekDraftResult> DraftQuoteAsync(string clientName, string projectName, string brief, CancellationToken ct = default)
    {
        var apiKey = config["DEEPSEEK_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Falta DEEPSEEK_API_KEY");

        var prompt = $"""
            Eres asistente comercial de SoftBrand (Panamá). Redacta una cotización profesional en español.
            Cliente: {clientName}
            Proyecto: {projectName}
            Brief del usuario: {brief}

            Responde SOLO JSON válido con estas claves:
            - description: 1-3 oraciones de descripción del servicio
            - scope: alcance en viñetas separadas por saltos de línea (sin bullets)
            - conditions: condiciones generales numeradas o con viñetas en texto, estilo SoftBrand (prerrequisitos, alcance, vigencia)
            """;

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.deepseek.com/chat/completions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        var body = new
        {
            model = "deepseek-chat",
            temperature = 0.4,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = "Respondes solo JSON válido para cotizaciones SoftBrand." },
                new { role = "user", content = prompt }
            }
        };
        req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        using var res = await http.SendAsync(req, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            logger.LogError("DeepSeek error {Status}: {Body}", res.StatusCode, json);
            throw new InvalidOperationException($"DeepSeek falló ({(int)res.StatusCode})");
        }

        using var doc = JsonDocument.Parse(json);
        var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()
            ?? "{}";

        using var payload = JsonDocument.Parse(content);
        var root = payload.RootElement;
        return new DeepSeekDraftResult
        {
            Description = root.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "",
            Scope = root.TryGetProperty("scope", out var s) ? s.GetString() ?? "" : "",
            Conditions = root.TryGetProperty("conditions", out var c) ? c.GetString() ?? "" : ""
        };
    }
}
