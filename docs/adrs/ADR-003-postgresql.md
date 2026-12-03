# ADR-003: PostgreSQL via EF Core

## Status
Accepted (2026-12-03)

## Context
NFR:erna kräver:
- att en reklamation och reklamationstidens utgång aldrig båda gäller
- högst en reservation per annons vid samtidiga köp
- tidsgränser som hittas med frågor på tidpunkter, även efter omstart

Datavolymen är liten (`docs/PRODUCT.md`, Proportionality), men live-temat ska inte behöva ändra affären.

## Decision
PostgreSQL med EF Core och Npgsql.
- Alla tidpunkter lagras som `timestamptz` i UTC.
- Högst en reservation per annons säkras med ett villkorat UPDATE (`WHERE status = 'aktiv'`) eller ett partiellt unikt index.
- Konkurrens kring affären hanteras med `xmin` som concurrency token eller med `SELECT … FOR UPDATE`.

## Consequences
- Riktiga transaktioner och lås, och tester mot samma databas (Testcontainers, ADR-009).
- Hanterad drift med säkerhetskopior i Azure (ADR-007). Live-temat behåller databasen.
- En databas att köra lokalt (container).
- Npgsql tar bara emot UTC för `timestamptz`. Svensk tid används bara vid visning och för slutet av giltighetsdatumet.
- **Reversal**: two-way door, men dyr: EF Core gör ett byte möjligt, men låsmönster och migreringar måste göras om.

## Alternatives Considered
1. **SQL Server / Azure SQL** – rejected: dyrare drift och inget den här lösningen behöver utöver PostgreSQL.
2. **Floor option – SQLite** – rejected: EF Cores SQLite-leverantör kan inte jämföra eller sortera `DateTimeOffset` i frågor, vilket deadlinefrågorna behöver. Filen kräver en beständig volym, och live-temat skulle kräva en migrering.

## Implementation Notes
- EF Core-migreringar i källkoden. Ett schema, och tabeller prefixade eller grupperade per modul (ADR-001).

## Project Compliance
Uppfyller Consistency-NFR:erna i PRD:n. Proportionerligt för en driftmiljö.

## References
`docs/specs/mvp-tryggt-kop-och-salj/prd.md` (NFR Consistency, Reliability) · ADR-001 · ADR-004 · ADR-007
