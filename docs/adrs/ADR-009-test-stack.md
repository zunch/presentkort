# ADR-009: Teststack: xUnit, Testcontainers och Playwright

## Status
Accepted (2026-12-03)

## Context
NFR:erna kräver test av:
- samtidiga köp
- besked som kommer två gånger
- att koden aldrig syns i mejl eller loggar
- att alla sex flödena fungerar på en 360 px bred skärm

Stacken är .NET 10, Blazor och PostgreSQL (ADR-002, ADR-003).

## Decision
- xUnit för enhets- och integrationstester.
- Integrationstesterna kör mot en riktig PostgreSQL i container (Testcontainers) och appens testvärd i minnet (`WebApplicationFactory`).
- Playwright för .NET kör användarflödena i en webbläsare med 360 px bredd.

## Consequences
- Lås, transaktioner och idempotens prövas mot riktig databas, och flödena prövas hela vägen, inklusive simulatorernas rundor.
- Docker krävs lokalt och i CI. Playwright-testerna är långsammare och körs som en egen svit.
- **Reversal**: two-way door. Testverktyg kan bytas utan att produktkoden påverkas.

## Alternatives Considered
1. **xUnit + EF Core InMemory** – rejected: saknar transaktioner och lås, så konsistens-NFR:erna går inte att bevisa.
2. **Floor option – xUnit + Testcontainers utan webbläsartester** – rejected: flödena på 360 px och de interaktiva sidorna skulle bara kontrolleras för hand.

## Implementation Notes
- Testmiljön sätter N och reservationstiden till sekunder eller minuter (FR14).

## Project Compliance
Uppfyller verifieringen i PRD:ns NFR-tabell.

## References
`docs/specs/mvp-tryggt-kop-och-salj/prd.md` (NFR) · ADR-002 · ADR-003
