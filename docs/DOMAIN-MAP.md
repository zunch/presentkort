# Domain Map

## Subdomains
<!-- One entry per subdomain: core, supporting, or generic, why, and what it owns. -->

| Subdomain | Type | Rationale | Owns |
|-----------|------|-----------|------|
| Affär (tryggt köp) | core | Det som skiljer marknadsplatsen från allmänna köp- och säljsajter och som North Star mäter; mest regler och tillstånd. | Affärens livscykel: köpa, kvarhållen betalning och utlämning av koden i samma ögonblick, reklamationstid (N dagar från att koden lämnas ut), tidig bekräftelse, reklamation och plattformsägarens reklamationsbeslut (godkänd → full återbetalning, avslagen → utbetalning), utbetalning eller återbetalning |
| Annonser | supporting | Vanlig marknadsplatsfunktion; nödvändig men inte särskiljande, ska fungera tillräckligt bra. | Annonsen: handlare, saldo, pris, giltighetsdatum, status (aktiv/reserverad/såld/borttagen) och koden fram till försäljning |
| Handlarlista | supporting | Referensdata som plattformsägaren sköter; enda regeln är regulatorisk (bara handlare på listan). | Godkända handlare, med notering att villkoren tillåter vidareförsäljning |
| ~~Reklamation och spärr~~ | – | Uppgick 2026-12-03 vid förenklingen av reklamationen: reklamationen är ett tillstånd och ett beslut i Affär, och spärren en manuell åtgärd i Konton och identitet. | – |
| Konton och identitet | generic | BankID och inloggning köps in, bakom ett anti-korruptionslager så att testläge och riktigt läge kan bytas. | Konto för köpare och säljare, inloggning med BankID, spärr av säljare (manuell åtgärd av plattformsägaren) |
| Betalning | generic | Betalleverantörens marknadsplatslösning; egen betalhantering är ett uttalat icke-mål. Bakom ett anti-korruptionslager. | Kvarhållen betalning, utbetalning, återbetalning |
| Notifieringar | generic | Köps in; ingen egen domänlogik, men kravet att båda parter ska gå att nå förutsätter den. | E-post till parterna (koden har lämnats ut, reklamationstiden är slut, utbetalt) |

## Relationships
<!-- Optional. How subdomains relate, in domain language ("a visit happens at a facility"). -->

- En annons för en handlare på listan blir en affär när en köpare betalar. Medan betalningen pågår är annonsen `reserverad`. Den blir `såld` när betalningen hålls kvar och `aktiv` igen om betalningen misslyckas eller avbryts.
- Affären ber Betalning hålla kvar köparens betalning och lämnar ut koden från annonsen till köparen i samma ögonblick som betalningen hålls kvar.
- När koden lämnas ut börjar reklamationstiden, oavsett när köparen öppnar koden. Går den ut utan reklamation sker utbetalning till säljaren; bekräftar köparen tidigare sker utbetalningen direkt.
- En reklamation stoppar reklamationstiden. Plattformsägarens reklamationsbeslut leder antingen till återbetalning av hela priset till köparen eller till utbetalning till säljaren.
- Plattformsägaren kan spärra en säljare som en separat åtgärd. En spärrad säljare kan inte lägga upp nya annonser, och säljarens aktiva annonser tas bort. Påbörjade affärer fortsätter.
- När plattformsägaren tar bort en handlare från listan tas handlarens aktiva annonser bort.

## Worked Example
<!-- Optional. Named instances, a scenario across subdomains, and the rules it shows. -->

- Säljaren Sara lägger upp ett presentkort på 500 kr hos Stadens Bokhandel för 420 kr.
- Köparen Karl betalar 420 kr, som Betalning håller kvar.
- I samma ögonblick lämnas koden ut till Karl, och då börjar reklamationstiden (N dagar) räknas, även om Karl öppnar koden först senare.
- Ingen reklamation kommer in, så utbetalning till Sara sker automatiskt när tiden har gått ut. Hade Karl bekräftat tidigare hade utbetalningen skett direkt.
- Regler som exemplet visar: koden lämnas bara ut när betalningen hålls kvar, och utbetalning sker först när reklamationstiden har gått ut utan reklamation eller köparen har bekräftat.

## Open Questions
<!-- A contested classification, both sides recorded, never forced into a verdict. -->

- Reklamation: i dag ett tillstånd och ett manuellt beslut i Affär. Om reklamationsandelen blir hög och saldokontroll eller säljarbetyg tas upp igen (se docs/PRODUCT.md, Open Questions) kan förtroendebedömningen växa till ett eget delområde, och då som core. Core Domain Chart: låg differentiering och komplexitet i dag, men på väg mot hög om den automatiseras.

## Bounded Contexts

| Context | Purpose | Subdomains owned | Team | Code location |
|---------|---------|------------------|------|---------------|
| Annonser | Säljaren lägger upp, ändrar och tar bort kort; köparen bläddrar | Annonser, Handlarlista | en utvecklare | bestäms senare (modul i modulär monolit) |
| Affär | Driver affärens tillstånd från kvarhållen betalning till utbetalning eller återbetalning, inklusive reklamation och reklamationsbeslut: `kod utlämnad → (reklamation öppen) → utbetald / återbetald`. Affären börjar i `kod utlämnad`, eftersom koden lämnas ut i samma ögonblick som betalningen hålls kvar. | Affär | en utvecklare | bestäms senare (modul i modulär monolit) |
| ~~Reklamation~~ | Uppgick i Affär 2026-12-03; spärr flyttade till Konton. | – | – | – |
| Konton | Konto, inloggning, BankID-identifiering, spärr av säljare | Konton och identitet | en utvecklare | bestäms senare (modul i modulär monolit) |
| Notifieringar | Skickar e-post när något händer i andra kontexter | Notifieringar | en utvecklare | bestäms senare (modul i modulär monolit) |
| Betalleverantör (extern) | Marknadsplatslösning med kvarhållen betalning | Betalning | leverantören | simulator i MVP:n |
| BankID-leverantör (extern) | Identifiering | Konton och identitet (del) | leverantören | simulator i MVP:n |
| E-posttjänst (extern) | Skickar e-post | Notifieringar (del) | leverantören | simulator i MVP:n |

## Integration Patterns
<!-- One row per ordered context pair that exchanges data. Pattern names come from the 9-pattern catalog
     (Partnership, Shared Kernel, Customer/Supplier, Conformist, Anticorruption Layer, Open Host Service,
     Published Language, Separate Ways, Big Ball of Mud). Split a multi-channel pair into one row per channel;
     Channel stays empty for a single-channel pair. A symmetric pattern (Partnership, Shared Kernel,
     Separate Ways) names its peers in the two context columns, not an upstream and a downstream. -->

| Upstream / peer | Downstream / peer | Channel | Pattern | Notes |
|----------|------------|---------|---------|-------|
| Annonser | Affär | | Customer/Supplier | Reservera annons och lämna ut kod. Koden lämnas bara ut till Affär och bara när köparens betalning hålls kvar. Annonser lämnar aldrig ut koden direkt. |
| Betalleverantör | Affär | | Anticorruption Layer | Simulerad i MVP:n. Simulatorn efterliknar en marknadsplatslösning (kvarhållen betalning, utbetalning, återbetalning, asynkrona besked som kan komma flera gånger), så Affär hanterar besked idempotent. Signaturkontroll av webhooks krävs när en riktig leverantör kopplas in. |
| Betalleverantör | Konton | | Anticorruption Layer | Simulerad i MVP:n. Skyddslagret (modulen `Presentkort.PaymentProvider`, ADR-010) startar ansökan om mottagarkonto och översätter besked om mottagarkontot till Kontons publika funktioner, idempotent på besked-id och bara för den senaste ansökan. |
| BankID-leverantör | Konton | | Anticorruption Layer | Simulerad i MVP:n. Tunt lager: identitet och personnummer. |
| Konton | Annonser, Affär | | Open Host Service | Identitets-API i processen: inloggad användare och spärrstatus. Plattformsägaren spärrar manuellt i Konton. |
| ~~Affär~~ | ~~Reklamation~~ | synkront anrop: öppna reklamation | – | Upphörde 2026-12-03: Reklamation uppgick i Affär. Att öppna reklamation, besluta och påbörja utbetalning sker nu i samma transaktion i Affär. |
| ~~Affär~~ | ~~Reklamation~~ | integrationshändelse: beslut fattat | – | Upphörde 2026-12-03, samma skäl. |
| Affär, Konton | Notifieringar | | Conformist | Integrationshändelser byggda för ändamålet, publicerade efter commit och mottagna idempotent. Outbox väntar till live-temat. |
| E-posttjänst | Notifieringar | | Conformist | Simulerad i MVP:n (logg eller inkorg i appen). |
