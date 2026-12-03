# ADR-004: Tidsgränser via poller i appen över databasen

## Status
Accepted (2026-12-03)

## Context
Fyra tidsgränser ska behandlas senast 1 minut efter att tiden har gått ut, eller 1 minut efter start om appen var nere (PRD, NFR Reliability):
- reservationstiden (15 minuter)
- reklamationstidens slut
- påminnelsetiden
- giltighetsdatumet för aktiva annonser

Datamodellen har redan tidpunkterna som kolumner. Betalsimulatorns besked ska också levereras i efterhand (ADR-006).

## Decision
- En `BackgroundService` i appen frågar databasen ungefär var 15:e sekund efter rader vars tidsgräns har passerat.
- Varje rad behandlas i en egen transaktion.
- Raden tas med ett villkorat UPDATE (`WHERE` tillstånd) eller med `FOR UPDATE SKIP LOCKED`. Två instanser som kör samtidigt, till exempel under en deploy, behandlar då aldrig samma rad två gånger.
- Samma poller levererar betalsimulatorns köade besked.

## Consequences
- Klarar omstart av sig själv: tillståndet i raden är den enda sanningen, och inga jobb behöver avbrytas vid bekräftelse eller reklamation.
- Inget extra beroende.
- Appen måste köra hela tiden ("Always On", ADR-007), annars stannar tidsgränserna.
- Avbrottet av betalningen efter 15 minuter kan skickas två gånger, så betalsimulatorns avbrott måste vara idempotent (FR14).
- **Reversal**: two-way door. Ett byte till en jobbkö påverkar bara pollerns modul.

## Alternatives Considered
1. **Hangfire med PostgreSQL-lagring** – rejected: varje tidsgräns blir ett jobb som dubblerar tillståndet i raden och måste avbrytas eller ignoreras. Ett beroende till.
2. **Quartz.NET med beständig lagring** – rejected: samma dubblering och mer konfiguration.
3. **Floor option – poller över befintliga kolumner** – chosen, see Decision.

## Implementation Notes
- Index på varje tidsgränskolumn som pollern frågar på.
- Intervallet är en inställning per miljö.

## Project Compliance
Uppfyller NFR Reliability. Inga nya driftkomponenter i prototypskala.

## References
`docs/specs/mvp-tryggt-kop-och-salj/prd.md` (FR5, FR6, FR8, FR9, NFR Reliability) · ADR-003 · ADR-006 · ADR-007 · ADR-008
