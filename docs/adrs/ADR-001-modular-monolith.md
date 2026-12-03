# ADR-001: Modulär monolit med delad transaktion mellan moduler

## Status
Accepted (2026-12-03)

## Context
MVP:n byggs av en utvecklare, för en driftmiljö och i prototypskala (`docs/PRODUCT.md`, Proportionality). `docs/DOMAIN-MAP.md` delar domänen i kontexterna Annonser, Affär, Konton och Notifieringar, och de externa tjänsterna simuleras bakom skyddslager (ACL). Flera krav ändrar data i mer än en kontext i en och samma ändring:
- FR6: annonsen blir `såld` och affären skapas i `kod utlämnad`, och koden lämnas ut från Annonser till Affär.
- FR11 och FR12: aktiva annonser blir `borttagen` vid spärr eller när en handlare tas bort.

## Decision
- En enda körbar applikation med en modul per avgränsad kontext: Annonser, Affär, Konton, Notifieringar och simulatorerna för betalleverantör, BankID och e-post.
- Moduler når varandra bara genom varandras publika funktioner. Ingen modul läser eller skriver en annan moduls tabeller direkt. Regeln kontrolleras med ett arkitekturtest.
- Ändringar som spänner över moduler görs med synkrona anrop till publika funktioner inom en och samma databastransaktion. Det betyder en DbContext per förfrågan, eller flera som delar anslutning och transaktion.
- Händelser efter commit används bara för notifieringar (e-post), aldrig för tillståndsändringar.

## Consequences
- Det blir lätt att uppfylla "i en och samma ändring" (FR6) och konsistenskraven i NFR:erna, med en deploy och en databas.
- Gränserna hålls bara med konvention och test, inte med processgränser, så de kan glida om testet saknas.
- En invändning i den andra granskningen godtogs: en regel om "bara händelser efter commit" klarar inte FR6, och en förlorad händelse efter en krasch skulle lämna annonser `aktiv` efter en spärr. Därför den delade transaktionen.
- **Reversal**: one-way door. Att dela upp i tjänster senare kräver att varje transaktion som spänner över moduler ersätts med sagor eller en outbox.

## Alternatives Considered
1. **Separata tjänster** (simulatorer eller kontexter som egna appar) – rejected: överskrider prototypstadiet och en utvecklare (`docs/PRODUCT.md`, Proportionality).
2. **Moduler som bara kommunicerar med händelser efter commit** – rejected: klarar inte FR6:s krav på en enda ändring, och utan outbox kan händelser gå förlorade.
3. **Floor option – vanlig monolit utan modulregler** – rejected: kontexterna och skyddslagren flyter ihop före live-temat, och då blir det inte "bara att byta simulatorerna".

## Implementation Notes
- En mapp och ett projekt eller namnrymd per modul. Ett arkitekturtest (t.ex. NetArchTest eller ArchUnitNET) förbjuder beroenden på andra modulers interna typer.
- Transaktionsgränsen sätts i applikationstjänsten som tar emot förfrågan eller beskedet.

## Project Compliance
Följer de avgränsade kontexterna och integrationsmönstren i `docs/DOMAIN-MAP.md` och PRD:ns begränsning "modulär monolit".

## References
`docs/DOMAIN-MAP.md` · `docs/specs/mvp-tryggt-kop-och-salj/prd.md` (FR6, FR11, FR12, NFR) · ADR-003 · ADR-008
