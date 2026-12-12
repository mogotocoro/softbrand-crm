using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SoftBrand.Crm.Data.Entities;

namespace SoftBrand.Crm.Services;

public class QuotePdfService(IConfiguration config, IWebHostEnvironment env)
{
    static QuotePdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<string> GenerateAsync(Quote quote, CancellationToken ct = default)
    {
        var uploadRoot = config["UPLOAD_DIR"] ?? Path.Combine(env.ContentRootPath, "App_Data", "uploads");
        var quotesDir = Path.Combine(uploadRoot, "quotes");
        Directory.CreateDirectory(quotesDir);
        var fileName = $"Cotizacion{quote.Number}.pdf";
        var fullPath = Path.Combine(quotesDir, fileName);

        var client = quote.Project.Client;
        var companyPhone = config["COMPANY_PHONE"] ?? "66282683";
        var companyEmail = config["COMPANY_EMAIL"] ?? "proyectos@microsoluciones.net";
        var signerName = config["SIGNER_NAME"] ?? "Ing. Lisandro Mendez";
        var signerTitle = config["SIGNER_TITLE"] ?? "Desarrollador de Software";
        var brandLine = config["BRAND_LINE"] ?? "SoftBrand";

        await Task.Run(() =>
        {
            QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.Letter);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken3));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text(brandLine).SemiBold().FontSize(16).FontColor(Colors.Blue.Darken3);
                            row.ConstantItem(180).AlignRight().Column(meta =>
                            {
                                meta.Item().Text($"Fecha: {quote.QuoteDate:dd/MM/yyyy}");
                                if (quote.ValidUntil.HasValue)
                                    meta.Item().Text($"Vence: {quote.ValidUntil:dd/MM/yyyy}");
                                meta.Item().Text($"Nro: {quote.Number}").SemiBold();
                            });
                        });
                        col.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Blue.Darken2);
                    });

                    page.Content().PaddingVertical(16).Column(col =>
                    {
                        col.Spacing(12);

                        col.Item().Text(t =>
                        {
                            t.Span("Señor(a):").SemiBold();
                            t.Span($"\n{client.Name}");
                        });

                        col.Item().Column(block =>
                        {
                            block.Item().Text("Descripción del servicio").SemiBold().FontSize(11);
                            block.Item().PaddingTop(4).Text(quote.Description);
                        });

                        col.Item().Column(block =>
                        {
                            block.Item().Text("Alcance del servicio").SemiBold().FontSize(11);
                            foreach (var line in SplitLines(quote.Scope))
                                block.Item().PaddingTop(2).Text($"• {line}");
                        });

                        col.Item().Column(block =>
                        {
                            block.Item().Text("Inversión").SemiBold().FontSize(11);
                            block.Item().PaddingTop(6).Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    c.RelativeColumn(3);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(2);
                                });

                                table.Header(h =>
                                {
                                    h.Cell().Element(HeaderCell).Text("Concepto");
                                    h.Cell().Element(HeaderCell).AlignRight().Text("Instalación / Configuración");
                                    h.Cell().Element(HeaderCell).AlignRight().Text("Anualidad (Mantenimiento)");
                                });

                                foreach (var item in quote.Items.OrderBy(i => i.SortOrder))
                                {
                                    table.Cell().Element(BodyCell).Text(item.Concept);
                                    table.Cell().Element(BodyCell).AlignRight().Text($"USD ${item.InstallAmount:N2}");
                                    table.Cell().Element(BodyCell).AlignRight().Text($"USD ${item.AnnualAmount:N2}");
                                }

                                table.Cell().Element(TotalCell).Text("Subtotal").SemiBold();
                                table.Cell().Element(TotalCell).AlignRight().Text($"USD ${quote.SubtotalInstall:N2}").SemiBold();
                                table.Cell().Element(TotalCell).AlignRight().Text($"USD ${quote.SubtotalAnnual:N2}").SemiBold();

                                if (quote.HasDiscount)
                                {
                                    var label = string.IsNullOrWhiteSpace(quote.DiscountLabel) ? "Descuento" : quote.DiscountLabel;
                                    var discountText = quote.DiscountType == DiscountType.Percent
                                        ? $"{label} ({quote.DiscountValue:0.##}%)"
                                        : label;
                                    table.Cell().Element(BodyCell).Text(discountText);
                                    table.Cell().Element(BodyCell).AlignRight().Text($"- USD ${quote.DiscountOnInstall:N2}");
                                    table.Cell().Element(BodyCell).AlignRight().Text("—");
                                }

                                table.Cell().Element(TotalCell).Text(quote.HasDiscount ? "Total Inicial" : "Total Inicial").SemiBold();
                                table.Cell().Element(TotalCell).AlignRight().Text($"USD ${quote.TotalInstall:N2}").SemiBold();
                                table.Cell().Element(TotalCell).AlignRight().Text($"USD ${quote.SubtotalAnnual:N2}").SemiBold();
                            });
                        });

                        if (!string.IsNullOrWhiteSpace(quote.Conditions))
                        {
                            col.Item().Column(block =>
                            {
                                block.Item().Text("Condiciones Generales y Cobertura").SemiBold().FontSize(11);
                                foreach (var line in SplitLines(quote.Conditions))
                                    block.Item().PaddingTop(3).Text(line);
                            });
                        }

                        col.Item().PaddingTop(24).Column(sig =>
                        {
                            sig.Item().Text("Atentamente,");
                            sig.Item().PaddingTop(16).Text(signerName).SemiBold();
                            sig.Item().Text($"{signerTitle}  {companyPhone}");
                            sig.Item().Text(companyEmail);
                            sig.Item().Text($"{brandLine}  {companyPhone}");
                        });
                    });

                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span($"{brandLine} · Cotización {quote.Number} · ");
                        t.CurrentPageNumber();
                        t.Span(" / ");
                        t.TotalPages();
                    });
                });
            }).GeneratePdf(fullPath);
        }, ct);

        return fullPath;
    }

    private static IEnumerable<string> SplitLines(string text) =>
        text.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static IContainer HeaderCell(IContainer c) =>
        c.Background(Colors.Blue.Darken3).Padding(6).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold().FontSize(9));

    private static IContainer BodyCell(IContainer c) =>
        c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5).PaddingHorizontal(4);

    private static IContainer TotalCell(IContainer c) =>
        c.Background(Colors.Grey.Lighten4).PaddingVertical(6).PaddingHorizontal(4);
}
