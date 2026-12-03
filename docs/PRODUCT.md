# Product Vision: Presentkort

> **Source**: inline:sha256:cc5feaca00d4

## Vision
Presentkort är en marknadsplats där privatpersoner säljer digitala presentkort som de inte vill ha till andra privatpersoner. Varje kort gäller hos en viss handlare. Säljaren får pengar i stället för ett kort som annars blir liggande oanvänt, och köparen handlar hos sin butik till rabatt. Handlaren deltar inte på plattformen. Förtroendet bygger på att köparens betalning hålls kvar tills reklamationstiden efter att koden lämnats ut har gått ut utan reklamation, och på att säljare identifieras med BankID.

## Problem Statement
Många sitter på presentkort de aldrig använder: kortet gäller i fel butik, i en stad de inte bor i, eller går ut innan det blir av. Värdet försvinner. Idag går det att sälja vidare via allmänna köp- och säljsajter, men där har köparen inget skydd mot kort som redan har använts eller saknar saldo. Därför säljs korten sällan, och då till dåligt pris.

## Target Users & Personas
- **Säljare** – privatperson med ett oönskat digitalt presentkort. Vill få pengar för det snabbt och tryggt. Identifieras med BankID.
- **Köpare** – privatperson som ändå handlar hos en viss butik och vill göra det billigare. Behöver kunna lita på att koden fungerar och har det saldo som utlovats.
- **Plattformsägare** – godkänner vilka handlare som finns på listan och avgör reklamationer manuellt.

## Value Propositions
- Säljaren kan lägga upp ett kort på några minuter och få pengar för ett kort som annars inte används.
- Köparen riskerar inte sina pengar: utbetalning till säljaren sker först när reklamationstiden efter att koden lämnats ut har gått ut utan reklamation, eller tidigare om köparen själv bekräftar att koden fungerar. Vid godkänd reklamation får köparen tillbaka hela priset.
- Säljare som fuskar går att spåra, eftersom de identifieras med BankID och kan spärras.

## Product Principles
- **Säkerhet och korrekta saldon går före bekvämlighet** – vid krock väljer vi det som skyddar köparens pengar och kortets värde, även om det ger ett extra steg eller längre väntan för säljaren.
- **Betalningar går alltid via en betalleverantör** – plattformen hanterar aldrig kortuppgifter eller kundmedel själv. Kvarhållen betalning och utbetalningar sker i leverantörens marknadsplatslösning.

## Non-Goals
- **Native-appar** – webben räcker för säljare och köpare. (2026-12-03, första produktintervjun)
- **Egen betalhantering** – plattformen är aldrig betalningsförmedlare och håller aldrig kundmedel själv. Kvarhållen betalning och utbetalningar går via betalleverantörens marknadsplatslösning. (2026-12-03, första produktintervjun; bekräftat vid pivoten till andrahandsmarknad)

## Proportionality
<!-- Facts, not philosophy – preserve any answers already written; `unknown` beats an empty line. -->
- **Stage**: prototype
- **Scale**: ett fåtal säljare och köpare · låg datavolym (tiotals–hundratals annonser) · en driftmiljö · en utvecklare
- **Standing technical non-goals**: native-appar; egen betalhantering eller hantering av kortdata; riktiga pengar och riktig BankID före live-temat på roadmappen

## Success Metrics
### North Star
- Genomförda affärer utan reklamation per månad, alltså affärer som har avslutats med utbetalning till säljaren utan att köparen har reklamerat.
### Leading Indicators
- Antal upplagda kort per månad.
- Sålt värde (SEK) per månad.
- Andel affärer med reklamation (ska vara låg).

## Strategic Constraints
- **Business**: prototyp som drivs av en person. Plattformen tar på sikt en procentavgift från säljaren, som dras innan utbetalning. Avgiften börjar gälla med live-temat.
- **Regulatory**: bara handlare vars villkor tillåter vidareförsäljning av presentkort får finnas på listan. Pengar mellan privatpersoner ska gå via betalleverantörens marknadsplatslösning, så att plattformen inte tar emot kundmedel. GDPR gäller för kontouppgifter, BankID-identitet och koder. Koder är värdehandlingar och lämnas bara ut till köparen, i samma ögonblick som betalningen hålls kvar.
- **Technical**: svenskt gränssnitt, bara SEK. Alla externa tjänster (BankID, betalleverantör med kvarhållen betalning, e-post) simuleras tills live-temat. Bara digitala koder; ingen frakt.

## Roadmap Themes
<!-- Themes, not features; features are decided downstream in a feature-scope PRD. -->
- **MVP: tryggt köp och sälj i testläge** – säljaren lägger upp ett kort (handlare ur godkänd lista, saldo och pris), köparen betalar, betalningen hålls kvar och koden lämnas ut i samma ögonblick, reklamationstiden går ut (eller köparen bekräftar tidigare) och säljaren får betalt. Reklamationer avgörs manuellt: godkänd eller avslagen. Visar att förtroendemodellen håller hela vägen.
- **Live-pengar och riktig BankID** – riktiga betalningar och utbetalningar, och avgiften från säljaren börjar gälla. Gör marknadsplatsen till en riktig affär.

## Open Questions
- Vilken betalleverantör (marknadsplatslösning med kvarhållen betalning) och vilken BankID-leverantör ska användas? Avgörs inför live-temat; MVP:n kör simulatorer.
- Hur hög ska säljarens avgift vara, i procent av försäljningspriset?
- Hur många dagar (N) ska reklamationstiden vara, räknat från att koden lämnas ut? Den måste räcka för att köparen hinner kontrollera koden. Tidigare förslag: 7 dagar efter köparens bekräftelse.
- Area to revisit: juridiska krav inför live – förmedling av pengar, konsumentskydd mellan privatpersoner och handlares villkor för vidareförsäljning. Avgörs med juridisk bedömning före live-temat.
- Area to revisit: saldokontroll mot handlare och säljarbetyg – tas upp igen om reklamationsandelen visar att förtroendemodellen inte räcker.

## Decisions Log
| Decision | Rationale | Date |
|----------|-----------|------|
| **Pivot:** andrahandsmarknad där privatpersoner säljer presentkort de redan äger och som gäller hos en viss handlare. Handlaren deltar inte. | Användaren valde modellen där säljaren är en privatperson. Ersätter plattformsmodellen där handlare sålde nya kort. | 2026-12-03 |
| Säljarens problem är det primära: ett oönskat kort ska bli pengar | Säljaren står för utbudet och har det tydligaste problemet. Köparen lockas av rabatt. | 2026-12-03 |
| ~~Köparens betalning hålls kvar och släpps efter bekräftelse plus reklamationstid~~ | Ersatt av en enda reklamationstid från att koden lämnas ut. | 2026-12-03 |
| Köparens betalning hålls kvar, och utbetalning sker automatiskt när reklamationstiden (N dagar från att koden lämnas ut) har gått ut utan reklamation. Köparen kan bekräfta tidigare, och då sker utbetalningen direkt. | Köparen kan inte kontrollera kortet i förväg, så den kvarhållna betalningen ger skyddet. En enda klocka tar bort fallet att köparen aldrig bekräftar. Priset är att köparen måste kontrollera koden inom N dagar. | 2026-12-03 |
| Säljare identifieras med BankID; vid fusk spärras säljaren och kan polisanmälas | Säljaren känner fortfarande koden och kan använda den efter försäljningen. Identifiering gör fusk spårbart. | 2026-12-03 |
| Konto för både säljare och köpare | Kvarhållen betalning, reklamation och utbetalning kräver att båda parter kan nås. | 2026-12-03 |
| Säljaren sätter priset fritt | Enklast. Alternativen att plattformen köper in kortet eller budgivning valdes bort. | 2026-12-03 |
| Bara digitala koder | Ingen frakt. Fysiska kort valdes bort för nu. | 2026-12-03 |
| Bara handlare på en lista som plattformen godkänt | Handlarens villkor måste tillåta vidareförsäljning. Handlaren är bara data på plattformen. | 2026-12-03 |
| Procentavgift från säljaren | Säljaren är den som har problemet. Avgiften gäller från live-temat. | 2026-12-03 |
| North Star: genomförda affärer utan reklamation | Mäter både värdet och att förtroendet håller. | 2026-12-03 |
| ~~Prototyp; BankID, betalning och kvarhållna pengar i testläge~~ | Ersatt av beslutet att simulera alla externa tjänster. | 2026-12-03 |
| Alla externa tjänster (betalleverantör, BankID, e-post) simuleras i prototypen, bakom skyddslager (ACL) | Hela flödet kan visas utan att välja leverantör; bytet till riktiga leverantörer i live-temat ska inte påverka kärnan. | 2026-12-03 |
| Reklamationer avgörs manuellt av plattformsägaren i MVP:n | Rimligt i prototypskala. | 2026-12-03 |
| Reklamationsbeslutet har två utfall: godkänd (köparen får hela priset tillbaka) eller avslagen (utbetalning till säljaren). Inga delåterbetalningar, inget svarssteg för säljaren, bara fritext som underlag. | Förenklar reklamationen till ett tillstånd och ett beslut i affären. | 2026-12-03 |
| Spärr av säljare är en separat manuell åtgärd, inte en del av reklamationsbeslutet | Håller beslutet om pengarna enkelt; plattformsägaren spärrar när ett mönster syns. | 2026-12-03 |
| Svenska och SEK | Svensk målgrupp. (Gäller fortfarande från den första intervjun.) | 2026-12-03 |
| ~~Plattform för många handlare som själva säljer nya kort~~ | Ersatt av pivoten till andrahandsmarknad. | 2026-12-03 |
| ~~Handlare registrerar sig själva; inlösen-API; förvalda belopp; handlaren väljer giltighetstid; e-postleverans av nyutfärdade kort; gästköp; publik katalog över handlare~~ | Ersatt av pivoten: handlaren deltar inte och köpare har konto. | 2026-12-03 |
| ~~Icke-mål: kort som går att lösa in hos flera handlare~~ | Borttaget: plattformen ger inte ut några kort, så frågan om e-pengar uppstår inte. | 2026-12-03 |
