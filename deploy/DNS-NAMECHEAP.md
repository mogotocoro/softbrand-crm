# DNS Namecheap — crm.softbrand.pro

En Namecheap → Domain List → **softbrand.pro** → Manage → Advanced DNS → Add New Record:

| Type | Host | Value | TTL |
|------|------|-------|-----|
| **A Record** | `crm` | `72.60.123.15` | Automatic (o 5 min) |

Resultado: `crm.softbrand.pro` → VPS Hostinger `1195801`.

Traefik ya tiene el router `Host(crm.softbrand.pro)` con Let's Encrypt (`mytlschallenge`). Cuando el A propague, HTTPS debería emitir solo.
