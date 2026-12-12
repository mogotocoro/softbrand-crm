# SoftBrand CRM

CRM de ventas personal (mobile-first) · .NET 11 + Blazor + PostgreSQL.

- URL prod: `https://crm.softbrand.pro`
- VPS Hostinger: `1195801` / `72.60.123.15`
- Proyecto Docker: `softbrand-crm` (Postgres propio, aislado de FabrikOne/n8n)

## Local

```powershell
docker compose -f deploy/docker-compose.local.yml up -d --build
# http://localhost:5080
# admin@softbrand.pro / SoftBrand2026!
```

O solo Postgres local y `dotnet run` en `SoftBrand.Crm` (puerto 5432 o ajusta connection string; local compose usa 5433).

## DNS GoDaddy

Ver [deploy/DNS-GODADDY.md](deploy/DNS-GODADDY.md): registro A `crm` → `72.60.123.15`.

## Deploy VPS

1. Copiar `deploy/.env.example` → `deploy/.env` y completar secretos.
2. Build + push imagen: `ghcr.io/mogotocoro/softbrand-crm:prod`
3. Hostinger Docker: proyecto `softbrand-crm` con `deploy/docker-compose.yml` + env.
