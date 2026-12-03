# ADR-008: Ingen outbox i MVP:n; påminnelsen i samma transaktion

## Status
Accepted (2026-12-03)

## Context
PRD:n frågar om påminnelsen före reklamationstidens slut ska levereras med en transaktionell outbox redan i MVP:n, eftersom den skyddar köparens pengar (Open Questions). Enligt `docs/DOMAIN-MAP.md` väntar outbox till live-temat. NFR Reliability kräver 0 dubbla mejl när varje besked kommer två gånger. E-postsimulatorn skriver till en inkorg i samma databas.

## Decision
- Ingen outbox i MVP:n.
- Påminnelsen skickas av pollern (ADR-004). Inkorgsraden skrivs och affärens flagga "påminnelse skickad" sätts i samma transaktion, under regeln om delad transaktion i ADR-001.
- Övriga notifieringar skickas i processen efter commit. Mottagaren dedupliserar på en nyckel (affär eller annons + händelsetyp), så att samma händelse ger ett enda mejl.
- Outbox införs tillsammans med riktig e-post i live-temat.

## Consequences
- Påminnelsen levereras exakt en gång i MVP:n utan extra maskineri.
- En krasch mellan commit och utskick kan tappa ett simulerat mejl, utom påminnelsen. Det godtas i prototypskala.
- Lösningen för påminnelsen bygger på att e-postsimulatorn ligger i samma databas. Den slutar fungera när en riktig e-posttjänst kopplas in, och då krävs outbox.
- **Reversal**: two-way door. En outbox-tabell kan läggas till och tömmas av den befintliga pollern.

## Alternatives Considered
1. **Outbox för alla notifieringar redan nu** – rejected: lite extra kod givet pollern, men avviker från Domain Map och behövs inte förrän e-posten är riktig.
2. **Floor option – allt efter commit, även påminnelsen** – rejected: påminnelsen skyddar köparens pengar och kan inte få tappas.

## Implementation Notes
- Dedupliceringsnyckeln lagras med notifieringen (Data Requirements: Notifiering).

## Project Compliance
Säkerhet går före bekvämlighet (`docs/PRODUCT.md`, Product Principles). Följer Domain Maps "Outbox väntar till live-temat".

## References
`docs/specs/mvp-tryggt-kop-och-salj/prd.md` (FR9, FR13, NFR Reliability, Open Questions) · `docs/DOMAIN-MAP.md` · ADR-001 · ADR-004
