using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using SoftBrand.Crm.Components;
using SoftBrand.Crm.Data;
using SoftBrand.Crm.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthorization();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? BuildConnectionString(builder.Configuration);

builder.Services.AddDbContext<CrmDbContext>(opt =>
    opt.UseNpgsql(connectionString));

builder.Services.AddScoped<SequenceService>();
builder.Services.AddScoped<ClientService>();
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<ActivityService>();
builder.Services.AddScoped<QuoteService>();
builder.Services.AddScoped<QuotePdfService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<WhatsAppLinkService>();
builder.Services.AddHttpClient<DeepSeekService>();
builder.Services.AddHttpClient<EmailService>();

builder.Services.AddHealthChecks();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
    await db.Database.MigrateAsync();
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();

app.MapHealthChecks("/health");

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.MapPost("/api/login", async (HttpContext ctx, IConfiguration config) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var email = form["email"].ToString();
    var password = form["password"].ToString();
    var adminEmail = config["ADMIN_EMAIL"] ?? "admin@softbrand.pro";
    var adminPassword = config["ADMIN_PASSWORD"] ?? "SoftBrand2026!";

    if (!string.Equals(email, adminEmail, StringComparison.OrdinalIgnoreCase) ||
        password != adminPassword)
    {
        return Results.Redirect("/login?error=1");
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.Name, adminEmail),
        new(ClaimTypes.Email, adminEmail),
        new(ClaimTypes.Role, "Admin")
    };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await ctx.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties { IsPersistent = true });

    return Results.Redirect("/");
}).DisableAntiforgery();

app.MapGet("/api/quotes/{id:guid}/pdf", async (Guid id, QuoteService quotes, IAuthorizationService _, HttpContext ctx) =>
{
    if (ctx.User.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var quote = await quotes.GetAsync(id);
    if (quote?.PdfPath is null || !File.Exists(quote.PdfPath))
        return Results.NotFound();

    return Results.File(quote.PdfPath, "application/pdf", Path.GetFileName(quote.PdfPath));
}).RequireAuthorization();

app.MapGet("/api/documents/{id:guid}", async (Guid id, DocumentService docs, HttpContext ctx) =>
{
    if (ctx.User.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    var doc = await docs.GetAsync(id);
    if (doc is null || !File.Exists(doc.StoragePath))
        return Results.NotFound();

    return Results.File(doc.StoragePath, doc.ContentType, doc.FileName);
}).RequireAuthorization();

app.MapPost("/api/documents/upload", async (HttpContext ctx, DocumentService docs) =>
{
    if (ctx.User.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();

    if (!ctx.Request.HasFormContentType)
        return Results.BadRequest("Formulario inválido");

    var form = await ctx.Request.ReadFormAsync();
    var file = form.Files.GetFile("file");
    if (file is null || file.Length == 0)
        return Results.BadRequest("Archivo requerido");

    Guid? clientId = Guid.TryParse(form["clientId"], out var c) ? c : null;
    Guid? quoteId = Guid.TryParse(form["quoteId"], out var q) ? q : null;
    await using var stream = file.OpenReadStream();
    var doc = await docs.SaveAsync(stream, file.FileName, file.ContentType, clientId, quoteId);
    return Results.Ok(new { doc.Id, doc.FileName });
}).RequireAuthorization().DisableAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static string BuildConnectionString(IConfiguration config)
{
    var host = config["DB_HOST"] ?? "localhost";
    var port = config["DB_PORT"] ?? "5432";
    var db = config["DB_NAME"] ?? "softbrand";
    var user = config["DB_USER"] ?? "softbrand";
    var password = config["DB_PASSWORD"] ?? "softbrand";
    return $"Host={host};Port={port};Database={db};Username={user};Password={password}";
}
