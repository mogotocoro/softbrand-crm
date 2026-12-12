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

## DNS Namecheap

Ver [deploy/DNS-NAMECHEAP.md](deploy/DNS-NAMECHEAP.md): registro **A**, host `crm` → `72.60.123.15`.

## Deploy VPS

1. Copiar `deploy/.env.example` → `deploy/.env` y completar secretos (`DEEPSEEK_API_KEY`, `RESEND_API_KEY`, etc.).
2. Build local: `docker build -t ghcr.io/mogotocoro/fabrikone:softbrand-crm SoftBrand.Crm`
3. Push: `docker push ghcr.io/mogotocoro/fabrikone:softbrand-crm` (tag público bajo el paquete fabrikone)
4. Hostinger Docker Manager: proyecto `softbrand-crm` (VPS `1195801`) con `deploy/docker-compose.yml` + env.

Login prod: ver `deploy/.env` en el servidor (no está en git).
