# ADR-007: Drift i Azure Sweden Central

## Status
Accepted (2026-12-03)

## Context
Inbjudna testare ska nå MVP:n när som helst, och pollern för tidsgränser ska köra hela tiden (ADR-004). Det finns en driftmiljö. Stacken är .NET 10 med Blazor (WebSockets på interaktiva sidor) och PostgreSQL. Testdatan är påhittad, men GDPR gäller principiellt för plattformen.

## Decision
- Azure App Service (Linux) med en instans, "Always On" och WebSockets påslaget.
- Azure Database for PostgreSQL Flexible Server, Burstable-nivå.
- Båda i regionen Sweden Central.
- Deploy med GitHub Actions. Hemligheter (krypteringsnycklar, plattformsägarlösenord, anslutningssträng) i App Service-inställningar eller Key Vault.

## Consequences
- Förstklassigt stöd för .NET, hanterade säkerhetskopior och data inom EU.
- En månadskostnad även när ingen testar.
- En instans räcker för prototypskala, men vid deploy kan två instanser överlappa kort. Pollern tål det (ADR-004).
- **Reversal**: two-way door. Appen är en vanlig ASP.NET Core-app och databasen vanlig PostgreSQL.

## Alternatives Considered
1. **Container-PaaS (Fly.io, Render) med hanterad Postgres (t.ex. Neon)** – rejected: portabelt och ofta billigare, men vissa gratisnivåer söver appen, vilket stoppar pollern.
2. **Floor option – egen VPS med Docker Compose** – rejected: billigast, men TLS, säkerhetskopior och uppdateringar blir utvecklarens ansvar.

## Implementation Notes
- Hälsokontroll på App Service. Inställningar för N, påminnelsetid och reservationstid per miljö (FR14).

## Project Compliance
En driftmiljö (`docs/PRODUCT.md`, Proportionality). GDPR (Regulatory).

## References
ADR-002 · ADR-003 · ADR-004 · ADR-005
