# ADR-006: Betalsimulatorns besked via HTTP till appens egen webhook

## Status
Accepted (2026-12-03)

## Context
Betalsimulatorn ska bete sig som en riktig marknadsplatslösning: beskeden kommer i efterhand och kan komma flera gånger (PRD FR14; `docs/DOMAIN-MAP.md`, Integration Patterns). Live-temat ska bara byta simulatorn bakom skyddslagret.

## Decision
- Betalsimulatorn är en modul i samma app (ADR-001).
- När testaren väljer utfall, eller plattformen begär utbetalning, återbetalning eller avbrott, köar simulatorn ett besked i sin egen tabell.
- Pollern (ADR-004) skickar beskedet som HTTP POST till appens webhook-ändpunkt för betalleverantören, i leverantörsliknande format. Testaren kan skicka samma besked igen.
- Skyddslagret översätter beskedet till Affärs och mottagarkontots språk och behandlar det idempotent.

## Consequences
- Ändpunkten, serialiseringen och dubbla leveranser prövas redan i MVP:n. Live-temat byter bara avsändaren och lägger till signaturkontroll.
- Appen behöver känna sin egen bas-URL, och ändpunkten undantas från antiforgery.
- **Reversal**: two-way door. Leveranssättet byts i simulatormodulen.

## Alternatives Considered
1. **Floor option – anrop i processen till skyddslagrets hanterare** – rejected: mindre uppsättning, men HTTP-ändpunkten skulle byggas och prövas först i live-temat.

## Implementation Notes
- Varje besked bär en unik id som skyddslagret dedupliserar på, och en referens till reservationen eller ansökan (FR2, FR6).
- Simulatorns avbrott av en betalning är idempotent (ADR-004).

## Project Compliance
Följer Anticorruption Layer-mönstret i `docs/DOMAIN-MAP.md`. Betalningar går bara via betalleverantören (`docs/PRODUCT.md`, Product Principles).

## References
`docs/specs/mvp-tryggt-kop-och-salj/prd.md` (FR2, FR6, FR8, FR10, FR14, NFR Reliability) · ADR-001 · ADR-004
