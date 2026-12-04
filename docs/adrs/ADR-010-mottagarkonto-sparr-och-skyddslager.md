# ADR-010: Mottagarkonto i Konton, spärr via applikationstjänst och betalleverantörens skyddslager som egen modul

## Status
Accepted (2026-12-04)

## Context
PRD:n lämnade en öppen fråga: vilken avgränsad kontext äger säljarens mottagarkonto och dess status, och hur får Annonser veta om en spärr så att säljarens aktiva annonser tas bort (`docs/specs/mvp-tryggt-kop-och-salj/prd.md`, Open Questions). `docs/DOMAIN-MAP.md` har bara en fråga om spärrstatus från Konton till Annonser, och ADR-001 tillåter synkrona anrop mellan moduler i samma transaktion.

Planeringen av MVP:n (`docs/specs/mvp-tryggt-kop-och-salj/plan.json`) visade ytterligare tre sömmar som binder flera berättelser:
- Betalleverantörens skyddslager måste översätta besked både till Konton (mottagarkonto, S02) och till Affär (betalning, utbetalning, återbetalning, S05–S08).
- Berättelserna anropade betalleverantören på olika sätt: skapa betalning och avbrott efter commit, men utbetalning och återbetalning inne i affärens transaktion. Det senare fungerar bara för att simulatorn delar databas, vilket strider mot PRD:ns vision att live-temat bara byter simulatorerna.
- En reservation vars betalning aldrig skapades hos simulatorn kunde bli kvar som `reserverad`, eftersom avbrottet inte hade någon betalning att avbryta.

## Decision
- **Mottagarkonto**: Konton äger mottagarkontots status (ansökt, öppnat, nekat) och betalleverantörens referens per ansökan. Konton erbjuder en publik fråga om ett konto får lägga upp (öppnat mottagarkonto och inte spärrat), som Annonser använder.
- **Spärr och borttagen handlare**: en applikationstjänst i webbvärden anropar Konton (spärra, häva) eller Handlarlista (ta bort) och därefter Annonser (ta bort aktiva annonser, med orsak) i samma databastransaktion (ADR-001). Konton beror aldrig på Annonser.
- **Skyddslagret är en egen modul**, `Presentkort.Betalleverantor`, skild från simulatorns modul `Presentkort.Simulatorer.Betalleverantor`. Den äger webhooken `/betalleverantor/webhook` och tabellen över behandlade besked, dedupliserar på besked-id och anropar Kontons och Affärs publika funktioner. Beroendet går skyddslager → Konton och Affär, aldrig tillbaka.
- **Utgående anrop** (skapa betalning, avbrott, utbetalning, återbetalning): Affär sparar begäran i sin transaktion och anropar betalleverantören efter commit genom en port som Affär definierar och skyddslagret implementerar; värden kopplar ihop dem. Pollern (ADR-004) försöker igen med begäranden som inte är kvitterade. Varje begäran bär en idempotensnyckel som simulatorn dedupliserar på: reservationens referens för betalning och avbrott, affär + rörelse för utbetalning och återbetalning.
- **Betalning och avbrott adresseras med reservationens referens.** Simulatorn bekräftar ett avbrott även när ingen betalning finns och nekar därefter att skapa en betalning för referensen, så att reservationstidens utgång alltid kan avsluta reservationen (FR6).

## Consequences
- Den publika frågan "får lägga upp" samlar båda villkoren i Konton, så att Annonser inte behöver känna till mottagarkontot.
- Spärren och borttagningen av annonser kan aldrig hamna i otakt, eftersom de görs i samma transaktion. Applikationstjänsten blir platsen där en ny följd av en spärr läggs till.
- Ingen pengarörelse begärs inne i en transaktion, så live-temat byter bara skyddslagrets adapter och simulatorn: affären ändras inte. Begäranden går inte förlorade vid en krasch efter commit, eftersom de är sparade och pollern försöker igen.
- Mer kod än att anropa simulatorn direkt: en port, en kvitteringskolumn per begäran och idempotens i simulatorn. Arkitekturtestet (ADR-001) måste tillåta skyddslager → Konton/Affär och förbjuda Affär → skyddslager.
- Modulnamnen `Presentkort.Betalleverantor` och `Presentkort.Simulatorer.Betalleverantor` är lätta att blanda ihop; båda står i S02:s specifikation.
- **Reversal**: two-way door – att flytta mottagarkontots status till en annan modul berör Konton, skyddslagret och frågan Annonser använder; att ersätta porten berör Affärs utgående anrop och skyddslagrets adapter. Inga andra moduler påverkas.

## Alternatives Considered
1. **Skyddslagret äger mottagarkontot** – rejected: Annonser skulle behöva fråga både Konton (spärr) och skyddslagret (mottagarkonto), och ytterligare ett publikt API måste hållas i takt.
2. **Konton tar själv bort annonserna vid spärr** – rejected: Konton skulle bero på Annonser, som redan beror på Konton (spärrstatus), och ger ett cirkulärt beroende.
3. **Händelse efter commit från Konton till Annonser vid spärr** – rejected: en förlorad händelse lämnar annonser `aktiv` efter en spärr, vilket ADR-001 redan har avvisat utan outbox (ADR-008).
4. **Anropa betalleverantören inne i affärens transaktion** – rejected: fungerar bara med en simulator i samma databas; en riktig betalleverantör är aldrig en del av plattformens transaktion.
5. **Avsluta en reservation utan betalningsreferens direkt vid tidsgränsen** – rejected: med en riktig betalleverantör kan en betalning finnas trots att svaret gick förlorat, och då kan den betalas utan affär.
6. **Floor option – anropa simulatorn i processen från varje modul, utan port eller skyddslager som egen modul** – rejected: mindre kod, men simulatorn och affären flyter ihop, och live-temat skulle kräva ändringar i Affär och Konton, vilket strider mot PRD:ns vision och ADR-001:s skyddslager.

## Implementation Notes
- S01 bygger arkitekturtestet och den delade transaktionen; S02 bygger skyddslagret, webhooken, pollerns leverans av besked och Kontons mottagarkonto med frågan "får lägga upp".
- S05 inför porten och den sparade begäran för betalningen; S06 avbrottet; S07 utbetalningen; S08 återbetalningen. S09 bygger applikationstjänsten för spärr och borttagen handlare.
- Kontrakten står i `plan.json` under sharedDecisions ("Mottagarkonto i Konton …" och "Betalleverantörens skyddslager och besked").

## Project Compliance
Följer ADR-001 (modulär monolit, delad transaktion, inga direkta tabellåtkomster mellan moduler), ADR-004 (poller), ADR-006 (besked via webhook) och ADR-008 (ingen outbox i MVP:n). Följer Anticorruption Layer-mönstret i `docs/DOMAIN-MAP.md` och principen att betalningar alltid går via betalleverantören (`docs/PRODUCT.md`, Product Principles).

## References
`docs/specs/mvp-tryggt-kop-och-salj/prd.md` (FR2, FR3, FR6, FR11, FR12, Open Questions) · `docs/specs/mvp-tryggt-kop-och-salj/plan.json` · `docs/DOMAIN-MAP.md` · ADR-001 · ADR-004 · ADR-006 · ADR-008
