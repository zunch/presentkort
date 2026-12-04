# Product Requirements Document: Presentkort MVP – tryggt köp och sälj i testläge

> **Source**: inline:sha256:21762b4725f3
> **Context**: Roadmap-temat "MVP: tryggt köp och sälj i testläge" i `docs/PRODUCT.md`
> **Related Assets**: `docs/design/Presentkortsapp.pdf` (skisser av en presentkortsplånbok från 2021; stil och mönster, inte marknadsplatsens skärmar) · `docs/UBIQUITOUS_LANGUAGE.md` · `docs/DOMAIN-MAP.md`


## Executive Summary

- **Problem**: Förtroendemodellen – kvarhållen betalning, en reklamationstid från att koden lämnas ut, manuella reklamationsbeslut och BankID – har aldrig körts. Ingen av de 5 vägarna genom en affär har gåtts igenom av någon, och leverantörsval och riktiga pengar skulle i dag bygga på ett obeprövat antagande.
- **Vision**: Du och några inbjudna testare säljer och köper presentkort hela vägen i testläge, och varje väg genom affären har gåtts igenom minst en gång. Att gå live innebär sedan att byta simulatorerna mot riktiga tjänster, inte att ändra affären.
- **Target Users**: Säljare och köpare (inbjudna testare; samma konto kan ha båda rollerna) och plattformsägaren (du).
- **Success Metrics**: Vägar genom affären som testare har gått igenom: 5 av 5 före arbetet med live-temat.

### Capabilities at a Glance

> **Summary-not-source contract**: every line here derives from a canonical row below, and the inline priority tag agrees with the FR block's `**Priority**:` line; on conflict the canonical line wins.

**Konto**
- **FR1: Inloggning med BankID** _(Must / P0)_ – alla konton loggar in med simulerat BankID och kontot skapas vid första inloggningen; plattformsägarrollen kräver dessutom ett eget lösenord.
- **FR2: Ansökan om mottagarkonto** _(Must / P0)_ – säljaren ansöker hos den simulerade betalleverantören, som öppnar eller nekar mottagarkontot.

**Annonser**
- **FR3: Lägga upp annons** _(Must / P0)_ – handlare, saldo, pris, giltighetsdatum och kod, med regler för pris, giltighet och dubbletter.
- **FR4: Ändra och ta bort annons** _(Should / P1)_ – pris, saldo, giltighetsdatum och kod går att ändra, och annonsen går att ta bort, medan den är aktiv.
- **FR5: Bläddra bland annonser** _(Must / P0)_ – öppen lista över aktiva annonser med filter på handlare.

**Affär**
- **FR6: Köpa och betala** _(Must / P0)_ – reservation och simulerad betalning; koden lämnas ut när betalningen hålls kvar.
- **FR7: Affären och koden** _(Must / P0)_ – köparen ser koden och när reklamationstiden går ut, och kan bekräfta eller reklamera.
- **FR8: Reklamationstid, bekräftelse och utbetalning** _(Must / P0)_ – utbetalning när reklamationstiden går ut utan reklamation eller när köparen bekräftar.
- **FR9: Påminnelse före reklamationstidens slut** _(Should / P1)_ – ett mejl till köparen en inställbar tid före slutet.
- **FR10: Reklamation och reklamationsbeslut** _(Must / P0)_ – köparen reklamerar med fritext; plattformsägaren beslutar `godkänd` eller `avslagen`.

**Plattformsägare**
- **FR11: Handlarlista** _(Must / P0)_ – lägga till och ta bort handlare; en borttagen handlares aktiva annonser tas bort.
- **FR12: Spärr** _(Must / P0)_ – spärra och häva spärr; spärren tar bort säljarens aktiva annonser.

**Gemensamt**
- **FR13: Notifieringar** _(Must / P0)_ – e-post till parterna när något händer i annonsen eller affären; koden skickas aldrig med e-post.
- **FR14: Testläge: simulatorer och inställningar** _(Must / P0)_ – BankID- och betalsimulatorer där testaren väljer utfall och e-post till en inkorg i appen; reklamationstid, påminnelsetid och reservationstid är inställningar.

### Scope Highlights
- **In scope**: hela kedjan från BankID-inloggning och ansökan om mottagarkonto, via annons, reservation och kvarhållen betalning, till utbetalning eller återbetalning; reklamation, handlarlista och spärr; simulatorer för alla externa tjänster; drift i Azure så att testarna når appen.
- **Out of scope**: plånboksfunktionerna i skisserna (ge bort, markera som använt, bjud in en vän), saldokontroll och säljarbetyg, avgift, riktiga pengar och riktigt BankID.
- **MVP boundary**: hela kedjan i testläge, med en simulator bakom varje extern tjänst, så att varje väg genom affären kan gås igenom av testare.

### Key Constraints, Assumptions & Dependencies
- *Constraint:* Alla externa tjänster (BankID, betalleverantör, e-post) simuleras bakom skyddslager (ACL) fram till live-temat, och simulatorerna beter sig som riktiga tjänster: beskeden kommer i efterhand och kan komma flera gånger.
- *Constraint:* Prototyp med en utvecklare och ännu ingen vald teknikstack; stackvalet registreras som beslut innan bygget. → Avgjort i ADR-001–ADR-009 (`docs/DECISIONS.md`).
- *Assumption:* Testarna använder påhittade personnummer, namn och e-postadresser, så MVP:n innehåller inga riktiga personuppgifter. Den som har adressen kan logga in som vilken testidentitet som helst, men plattformsägarrollen kräver ett eget lösenord.
- *Dependency:* `docs/UBIQUITOUS_LANGUAGE.md` – kraven använder dess termer, och koden ska göra det också.


## Problem Definition

### Problem Statement
Många sitter på presentkort de aldrig använder, och på allmänna köp- och säljsajter har köparen inget skydd mot kort som redan har använts eller saknar saldo (`docs/PRODUCT.md`, Problem Statement). Presentkorts svar är förtroendemodellen: köparens betalning hålls kvar, koden lämnas ut i samma ögonblick, och pengarna går till säljaren först när reklamationstiden har gått ut utan reklamation eller köparen har bekräftat. Reklamationer avgörs manuellt, och alla parter är identifierade med BankID.

Den modellen har aldrig körts. Ingen har sett en köpare få koden, kontrollera den och antingen bekräfta, låta reklamationstiden gå ut eller reklamera, med pengarna på rätt sida i varje fall. Om kedjan inte visas hela vägen före live-temat bygger valet av betalleverantör och övergången till riktiga pengar på ett obeprövat antagande, och fel i kedjan drabbar riktiga människors pengar.

### Target Users
- **Säljare** – en inbjuden testare med ett presentkort hen inte vill ha. Vill lägga upp det på några minuter och få betalt utan att behöva lita på köparen.
- **Köpare** – en inbjuden testare som handlar hos en viss handlare och vill göra det billigare. Behöver kunna lita på att koden fungerar och har det saldo som utlovats, och få tillbaka pengarna om den inte gör det.
- **Plattformsägare** – du. Sköter handlarlistan, beslutar om reklamationer och spärrar säljare som fuskar.

### Desired Outcome
Testarna kan sälja och köpa presentkort hela vägen i testläge, och pengarna (simulerade) följer reglerna i varje väg genom affären. Du har sett varje väg hända minst en gång med någon annan än dig själv. Det som finns kvar är en fungerande marknadsplats i testläge där övergången till live innebär att byta simulatorerna bakom skyddslagren, inte att ändra affären. Det gamla sättet – allmänna köp- och säljsajter – finns kvar för användarna; inget behöver flyttas över.

### Evidence & Context
- Problemet och förtroendemodellen kommer från `docs/PRODUCT.md` (Vision, Problem Statement, Decisions Log).
- Domänanalysen 2026-12-03 visade tre saker som kraven måste hantera: betalleverantörens besked kommer i efterhand och kan komma flera gånger, så affären behandlar dem idempotent; en reservation måste upphöra när betalningen misslyckas eller avbryts; och en reklamation strax före reklamationstidens slut måste avgöras i samma ändring som utgången, så att pengarna aldrig betalas ut medan en reklamation är öppen.
- Skisserna i `docs/design/Presentkortsapp.pdf` (2021) visar en presentkortsplånbok för mobil. De ger stil och mönster men täcker inte marknadsplatsens skärmar.


## Success Metrics

| Metric | Baseline | Target | How observed |
|--------|----------|--------|--------------|
| Vägar genom affären som testare har gått igenom minst en gång, där köparen inte är plattformsägarens konto: (1) utbetalning efter att reklamationstiden har gått ut, (2) tidig bekräftelse, (3) godkänd reklamation med återbetalning, (4) avslagen reklamation med utbetalning, (5) misslyckad eller avbruten betalning som gör annonsen aktiv igen | 0 av 5 | 5 av 5, innan arbetet med live-temat börjar | Fråga mot lagrade affärer, reservationer och annonser; väg 5 räknas på den köpare som reserverade |

North Star och de ledande indikatorerna i `docs/PRODUCT.md` går att räkna fram ur samma data (se Data Requirements), men MVP:n sätter inga målnivåer för dem.


## Scope

### In Scope
- Inloggning med simulerat BankID för alla konton.
- Ansökan om mottagarkonto hos den simulerade betalleverantören.
- Lägga upp, ändra och ta bort annonser med obligatoriskt giltighetsdatum.
- Öppen lista över aktiva annonser med filter på handlare.
- Köpa med reservation och simulerad betalning; koden lämnas ut när betalningen hålls kvar.
- Reklamationstid, bekräftelse, påminnelse, reklamation, reklamationsbeslut, utbetalning och återbetalning.
- Handlarlista och spärr för plattformsägaren, och ett eget lösenord för plattformsägarrollen.
- Notifieringar via simulerad e-post.
- Inställningar för reklamationstid (N), påminnelsetid och reservationstid.
- Drift enligt ADR-007 (Azure App Service och Azure Database for PostgreSQL Flexible Server i Sweden Central, driftsättning med GitHub Actions), så att inbjudna testare når appen. Den första riktiga driftsättningen mot Azure-prenumerationen görs av utvecklaren.

### Out of Scope
- Plånboksfunktionerna i skisserna: Mina presentkort som plånbok, ge bort till ett mobilnummer, skickade gåvor, markera som använt och bjud in en vän. Ingår inte i MVP:n.
- Inloggning med mobilnummer och sms-kod, som i skisserna. Ersatt av BankID för alla.
- Saldokontroll mot handlaren och säljarbetyg. Tas upp igen om reklamationsandelen visar att förtroendemodellen inte räcker (`docs/PRODUCT.md`, Open Questions).
- Kontroll av giltighetsdatum mot handlaren.
- Delåterbetalning och svarssteg för säljaren (`docs/PRODUCT.md`, Decisions Log).
- Avgift. Gäller från live-temat; i MVP:n betalas hela priset ut.
- Riktiga pengar, riktigt BankID och riktig e-post. Live-temat.
- Statistiksida. Siffrorna tas fram med frågor mot datan.
- Native-appar (`docs/PRODUCT.md`, Non-Goals).

### MVP Boundary
Hela kedjan ovan i testläge, med en simulator bakom varje extern tjänst – den minsta versionen där testare kan gå igenom alla fem vägarna genom affären.


## Functional Requirements

### User Stories

| ID | Story | Acceptance Criteria | Priority |
|----|-------|---------------------|----------|
| US01 | Som säljare vill jag lägga upp mitt oönskade presentkort på några minuter, så att jag får pengar för ett kort som annars inte används. | Med öppnat mottagarkonto blir en giltig annons `aktiv` direkt och syns i listan (FR2, FR3, FR5). | Must / P0 |
| US02 | Som säljare vill jag få betalt automatiskt när reklamationstiden har gått ut, så att jag inte behöver vänta på köparen. | Utan reklamation sker utbetalning till säljaren när reklamationstiden har gått ut, och säljaren får mejl (FR8, FR13). | Must / P0 |
| US03 | Som säljare vill jag att köpare är identifierade med BankID, så att falska reklamationer avskräcks. | Alla konton loggar in med BankID; ingen kan köpa utan att vara inloggad (FR1, FR6). | Must / P0 |
| US04 | Som köpare vill jag se saldo, pris och giltighetsdatum innan jag köper, så att jag vet vad jag får. | Listan och annonsen visar dem; koden syns aldrig innan köparen har betalat (FR5). | Must / P0 |
| US05 | Som köpare vill jag få koden direkt när jag har betalat, så att jag kan kontrollera den hos handlaren. | Koden finns på affären i samma ögonblick som betalningen hålls kvar (FR6, FR7). | Must / P0 |
| US06 | Som köpare vill jag kunna bekräfta att koden fungerar, så att säljaren får betalt direkt. | En bekräftelse under reklamationstiden ger utbetalning direkt (FR8). | Must / P0 |
| US07 | Som köpare vill jag kunna reklamera om koden eller saldot inte stämmer, så att jag inte förlorar pengarna. | En reklamation under reklamationstiden stoppar reklamationstiden; vid `godkänd` får köparen tillbaka hela priset (FR10). | Must / P0 |
| US08 | Som köpare vill jag bli påmind innan reklamationstiden går ut, så att jag hinner kontrollera koden. | Ett mejl påminnelsetiden före slutet, om affären varken är bekräftad eller reklamerad (FR9). | Should / P1 |
| US09 | Som köpare vill jag bara kunna köpa kort som gäller minst hela reklamationstiden, så att jag hinner kontrollera koden innan kortet slutar gälla. | En annons vars giltighetsdatum ligger närmare än N går inte att köpa (FR3, FR5, FR6). | Must / P0 |
| US10 | Som plattformsägare vill jag besluta om reklamationer, så att pengarna hamnar rätt. | `godkänd` ger återbetalning, `avslagen` ger utbetalning, och båda parter får mejl (FR10, FR13). | Must / P0 |
| US11 | Som plattformsägare vill jag spärra en säljare som fuskar, så att fler köpare inte drabbas. | Ett spärrat konto kan inte lägga upp annonser, och dess aktiva annonser tas bort (FR12). | Must / P0 |
| US12 | Som plattformsägare vill jag att bara presentkort hos handlare vars villkor tillåter vidareförsäljning går att sälja, så att plattformen följer reglerna. | Bara handlare på handlarlistan går att välja; en borttagen handlares aktiva annonser tas bort (FR11). | Must / P0 |
| US13 | Som plattformsägare vill jag att testarna själva kan välja utfall i simulatorerna, så att varje väg genom affären kan gås igenom i testläge. | BankID, betalning och mottagarkonto har valbara utfall (FR14). | Must / P0 |

### Feature Specifications

#### FR1: Inloggning med BankID
**Description**: Alla konton loggar in med (simulerat) BankID. Vid första inloggningen skapas kontot med namn och personnummer från BankID och en e-postadress som användaren anger, eftersom notifieringar skickas med e-post. Samma konto kan vara säljare och köpare. Plattformsägaren är ett konto med plattformsägarroll, och rollen kräver dessutom ett eget lösenord ur miljöns inställningar, så att den inte går att nå genom att ange en identitet i BankID-simulatorn. I övrigt är testsajten öppen för den som har adressen.

**Acceptance Criteria**:
- [ ] När en användare loggar in med BankID för första gången, ska plattformen skapa ett konto med namn och personnummer från BankID och kräva en e-postadress innan kontot kan användas.
- [ ] När en användare som redan har ett konto loggar in med BankID, ska plattformen logga in användaren på kontot med samma personnummer.
- [ ] Om BankID-inloggningen avbryts eller misslyckas, ska plattformen visa att inloggningen inte genomfördes och låta användaren försöka igen.
- [ ] Om e-postadressen inte har ett giltigt format, ska plattformen neka den och visa varför.
- [ ] Om kontot är spärrat, ska plattformen ändå tillåta inloggning och köp.
- [ ] När ett inloggat konto anger rätt plattformsägarlösenord, ska plattformen ge kontot plattformsägarrollen för sessionen.
- [ ] Om plattformsägarlösenordet är fel, ska plattformen neka rollen och låta kontot fortsätta som ett vanligt konto.

**Inputs / Outputs**:
- **Inputs**: besked från BankID-simulatorn (personnummer, namn, utfall), e-postadress, plattformsägarlösenord.
- **Outputs**: konto, inloggad session.

**Priority**: Must / P0

#### FR2: Ansökan om mottagarkonto
**Description**: Innan sin första annons ansöker säljaren om ett mottagarkonto hos den simulerade betalleverantören och anger där ett bankkonto. Betalleverantören öppnar eller nekar mottagarkontot, och i testläge väljer testaren utfallet. Mottagarkontot har statusen ansökt, öppnat eller nekat; en avbruten ansökan lämnar inget mottagarkonto.

**Acceptance Criteria**:
- [ ] Medan kontot inte är spärrat och saknar mottagarkonto eller har ett nekat, när säljaren väljer att lägga upp en annons, ska plattformen skicka säljaren till ansökan om mottagarkonto.
- [ ] Medan en ansökan har status ansökt, ska plattformen visa att ansökan pågår och inte erbjuda en ny ansökan.
- [ ] Om kontot är spärrat, ska plattformen neka innan säljaren skickas till ansökan.
- [ ] När betalleverantören meddelar att mottagarkontot är öppnat, ska plattformen låta säljaren lägga upp annonser.
- [ ] Om betalleverantören nekar mottagarkontot, ska plattformen visa att ansökan nekades och låta säljaren ansöka igen.
- [ ] Om säljaren avbryter ansökan hos betalleverantören, ska plattformen visa att inget mottagarkonto finns och låta säljaren börja om.
- [ ] Om ett besked gäller en äldre ansökan än den senaste, ska plattformen ignorera det.
- [ ] Om samma besked från betalleverantören kommer flera gånger, ska plattformen behandla det som ett enda besked.

**Inputs / Outputs**:
- **Inputs**: bankkonto (anges hos betalleverantörens simulator), betalleverantörens besked.
- **Outputs**: mottagarkontots status.

**Priority**: Must / P0

#### FR3: Lägga upp annons
**Description**: Säljaren väljer en handlare ur handlarlistan och anger saldo, pris, giltighetsdatum och kod. Annonsen blir `aktiv` direkt. En annons går bara att köpa så länge kortet gäller minst hela reklamationstiden (N), så att köparen alltid hinner kontrollera koden. Kortet gäller till och med slutet av giltighetsdatumet, svensk tid, och det är den tidpunkten som jämförs med N. Vid dubblettkontrollen räknas två koder som samma kod när de är lika efter att mellanslag och bindestreck har tagits bort, utan hänsyn till stora och små bokstäver: "abcd-1234 " och "ABCD1234" är samma kod.

**Acceptance Criteria**:
- [ ] Medan kontot har ett öppnat mottagarkonto och inte är spärrat, när säljaren skickar en giltig annons, ska plattformen skapa annonsen med status `aktiv`.
- [ ] Om kontot är spärrat, ska plattformen neka och visa att kontot inte får lägga upp annonser.
- [ ] Om saldot inte är större än 0, ska plattformen neka och visa varför.
- [ ] Om priset inte är större än 0 eller är större än saldot, ska plattformen neka och visa regeln att priset ska vara större än 0 och högst lika med saldot.
- [ ] Om giltighetsdatumet ligger närmare i tiden än reklamationstiden (N), ska plattformen neka och visa att kortet måste gälla minst hela reklamationstiden.
- [ ] Om samma kod hos samma handlare redan finns i en annons med status `aktiv`, `reserverad` eller `såld`, där koderna jämförs utan mellanslag och bindestreck och utan hänsyn till stora och små bokstäver, ska plattformen neka och visa att koden redan finns till salu eller är såld.
- [ ] Om ett obligatoriskt fält saknas, ska plattformen neka och markera fältet.
- [ ] Plattformen ska bara erbjuda handlare som finns på handlarlistan.

**Inputs / Outputs**:
- **Inputs**: handlare, saldo (SEK), pris (SEK), giltighetsdatum, kod.
- **Outputs**: annons med status `aktiv`; felmeddelanden.

**Priority**: Must / P0

#### FR4: Ändra och ta bort annons
**Description**: Medan annonsen är `aktiv` kan säljaren ändra pris, saldo, giltighetsdatum och kod och ta bort annonsen. Handlaren går inte att ändra; säljaren tar då bort annonsen och lägger upp en ny.

**Acceptance Criteria**:
- [ ] Medan annonsen är `aktiv`, när säljaren ändrar pris, saldo, giltighetsdatum eller kod, ska plattformen spara ändringen efter samma kontroller som i FR3.
- [ ] Medan annonsen är `aktiv`, när säljaren tar bort den, ska plattformen sätta status `borttagen`.
- [ ] Om annonsen är `reserverad`, `såld` eller `borttagen`, ska plattformen inte tillåta ändring eller borttagning.
- [ ] Plattformen ska inte erbjuda att byta handlare på en annons.

**Inputs / Outputs**:
- **Inputs**: ändrade fält eller borttagning.
- **Outputs**: uppdaterad annons eller status `borttagen`.

**Priority**: Should / P1

#### FR5: Bläddra bland annonser
**Description**: Vem som helst, inloggad eller inte, kan bläddra bland aktiva annonser och filtrera på handlare. Koden syns aldrig i listan. En aktiv annons vars kort inte längre gäller hela reklamationstiden tas bort automatiskt.

**Acceptance Criteria**:
- [ ] När någon öppnar annonslistan, ska plattformen visa alla annonser med status `aktiv` med handlare, saldo, pris och giltighetsdatum, nyaste först.
- [ ] När besökaren väljer en handlare i filtret, ska plattformen bara visa den handlarens aktiva annonser.
- [ ] När det är mindre än reklamationstiden (N) kvar till en aktiv annons giltighetsdatum, ska plattformen sätta annonsen till `borttagen` och meddela säljaren.
- [ ] Plattformen ska aldrig låta koden synas i listan eller på annonsen för någon annan än säljaren.
- [ ] Om det inte finns några aktiva annonser för urvalet, ska plattformen visa att det inte finns några.

**Inputs / Outputs**:
- **Inputs**: valt handlarfilter.
- **Outputs**: lista över aktiva annonser.

**Priority**: Must / P0

#### FR6: Köpa och betala
**Description**: En inloggad köpare väljer att köpa en aktiv annons. Annonsen blir `reserverad` för köparen, och köparen betalar i betalleverantörens simulator. När betalleverantören meddelar att betalningen hålls kvar skapas affären, och koden lämnas ut i samma ögonblick. En betalning som misslyckas, avbryts eller överges gör annonsen `aktiv` igen. Varje besked gäller en viss reservation, och en reservation upphör först när betalningen har avbrutits hos betalleverantören, så att inget sent besked kan skapa en affär eller ändra annonsen för en reservation som har upphört.

**Acceptance Criteria**:
- [ ] Medan annonsen är `aktiv` och köparen är inloggad, när köparen väljer att köpa, ska plattformen sätta annonsen till `reserverad` för köparen och skicka köparen till betalsimulatorn.
- [ ] Om köparen inte är inloggad, ska plattformen be köparen logga in med BankID och sedan föra tillbaka köparen till annonsen, där köparen väljer Köp igen.
- [ ] Om köparen är säljaren av annonsen, ska plattformen inte erbjuda köp.
- [ ] Om köparen själv redan har reservationen, ska plattformen skicka köparen tillbaka till betalningen.
- [ ] Om annonsen inte längre är `aktiv`, ska plattformen neka och visa att annonsen inte går att köpa just nu.
- [ ] Om annonsen har ändrats sedan köparen öppnade den, ska plattformen neka reservationen och visa de nya uppgifterna.
- [ ] Om det är mindre än reklamationstiden (N) kvar till slutet av giltighetsdatumet, ska plattformen neka reservationen.
- [ ] När betalleverantören meddelar att betalningen hålls kvar, ska plattformen i en och samma ändring sätta annonsen till `såld`, skapa affären i `kod utlämnad`, lämna ut koden till köparen och starta reklamationstiden.
- [ ] Om betalleverantören meddelar att betalningen misslyckades eller avbröts, ska plattformen låta reservationen upphöra och sätta annonsen till `aktiv` igen.
- [ ] Om ett besked gäller en reservation som redan har upphört, ska plattformen ignorera det.
- [ ] Om inget besked har kommit när reservationstiden (15 minuter) har gått, ska plattformen först avbryta betalningen hos betalleverantören och, när avbrottet är bekräftat, låta reservationen upphöra och sätta annonsen till `aktiv` igen.
- [ ] Om betalleverantören svarar att betalningen redan hålls kvar när plattformen försöker avbryta den, ska plattformen skapa affären som vanligt.
- [ ] Om betalningen inte kan påbörjas hos betalleverantören efter att annonsen har reserverats, ska plattformen visa att betalningen inte kunde påbörjas och erbjuda Försök igen, där ett nytt Köp på köparens egen reservation påbörjar betalningen; påbörjas ingen betalning upphör reservationen som vanligt när reservationstiden har gått, och avbrottet hos betalleverantören gäller då reservationen även om ingen betalning finns.
- [ ] Om samma besked från betalleverantören kommer flera gånger, ska plattformen behandla det som ett enda besked.

**Inputs / Outputs**:
- **Inputs**: köparens val, betalleverantörens besked (betalning kvarhållen, misslyckad, avbruten) och svar när plattformen avbryter en betalning.
- **Outputs**: annonsstatus `reserverad`, `såld` eller `aktiv`; affär i `kod utlämnad`; notifieringar.

**Priority**: Must / P0

#### FR7: Affären och koden
**Description**: Köparen ser sin affär med koden och när reklamationstiden går ut, och kan bekräfta eller reklamera. Säljaren ser affärens tillstånd på sin sålda annons.

**Acceptance Criteria**:
- [ ] När köparen öppnar sin affär, ska plattformen visa affärssidan med koden, handlare, saldo, pris, giltighetsdatum, affärens tillstånd och reklamationstidens slut som datum och klockslag.
- [ ] Medan affären är i `kod utlämnad`, reklamationstiden inte har gått ut och ingen utbetalning eller återbetalning har begärts, ska plattformen erbjuda köparen att bekräfta eller reklamera.
- [ ] När säljaren öppnar sin annons med status `såld`, ska plattformen visa affärens tillstånd och reklamationstidens slut.
- [ ] Om någon annan än köparen, säljaren eller plattformsägaren försöker öppna affären, ska plattformen neka.

**Inputs / Outputs**:
- **Inputs**: köparens eller säljarens begäran att se affären.
- **Outputs**: affärssidan.

**Priority**: Must / P0

#### FR8: Reklamationstid, bekräftelse och utbetalning
**Description**: Reklamationstiden är N från att koden lämnades ut. Går den ut utan reklamation, eller bekräftar köparen tidigare, sker utbetalning av hela priset till säljarens mottagarkonto. Affären blir `utbetald` när betalleverantören meddelar att utbetalningen är genomförd.

**Acceptance Criteria**:
- [ ] När reklamationstiden går ut utan reklamation och utan bekräftelse, ska plattformen begära utbetalning till säljarens mottagarkonto.
- [ ] Medan affären är i `kod utlämnad` och reklamationstiden inte har gått ut, när köparen bekräftar, ska plattformen avsluta reklamationstiden och begära utbetalning direkt.
- [ ] När utbetalningen har begärts, ska plattformen inte längre erbjuda köparen att bekräfta eller reklamera.
- [ ] Om en bekräftelse tas emot efter den sparade reklamationstidens slut, ska plattformen inte behandla den som en bekräftelse; affären går vidare som efter en utgången reklamationstid.
- [ ] När betalleverantören meddelar att utbetalningen är genomförd, ska plattformen sätta affären till `utbetald` och meddela säljaren.
- [ ] Om samma besked om utbetalningen kommer flera gånger, ska plattformen behandla det som ett enda besked.

**Inputs / Outputs**:
- **Inputs**: reklamationstidens utgång, köparens bekräftelse, betalleverantörens besked.
- **Outputs**: begärd utbetalning, affär i `utbetald`, notifiering.

**Priority**: Must / P0

#### FR9: Påminnelse före reklamationstidens slut
**Description**: Köparen får ett mejl påminnelsetiden före reklamationstidens slut, om affären varken är bekräftad eller reklamerad. Påminnelsetiden är en inställning (FR14).

**Acceptance Criteria**:
- [ ] Medan affären är i `kod utlämnad` utan reklamation och utan bekräftelse, när påminnelsetiden före reklamationstidens slut nås, ska plattformen skicka en påminnelse till köparen med e-post.
- [ ] Om köparen har bekräftat eller reklamerat innan dess, ska plattformen inte skicka påminnelsen.
- [ ] Plattformen ska skicka högst en påminnelse per affär.

**Inputs / Outputs**:
- **Inputs**: reklamationstidens slut, påminnelsetiden.
- **Outputs**: notifiering till köparen.

**Priority**: Should / P1

#### FR10: Reklamation och reklamationsbeslut
**Description**: Under reklamationstiden kan köparen reklamera med en fritext om att koden eller saldot inte stämmer. Reklamationen stoppar reklamationstiden. Plattformsägaren beslutar manuellt: `godkänd` ger återbetalning av hela priset till köparen och `avslagen` ger utbetalning till säljaren. Säljaren har inget svarssteg, och beslutet är slutligt.

**Acceptance Criteria**:
- [ ] Medan reklamationstiden inte har gått ut och affären varken är bekräftad eller reklamerad, när köparen reklamerar med en fritext, ska plattformen stoppa reklamationstiden, sätta affären i `reklamation öppen` och meddela säljaren.
- [ ] Om fritexten är tom eller längre än 2000 tecken, ska plattformen neka och visa varför.
- [ ] Om reklamationen tas emot efter den sparade reklamationstidens slut, ska plattformen neka den, även om utbetalningen ännu inte har begärts; reklamationen och utgången avgörs i samma ändring, så att bara en av dem gäller.
- [ ] När plattformsägaren öppnar reklamationerna, ska plattformen visa alla öppna reklamationer, äldsta först, med affärens uppgifter, kod och fritext.
- [ ] När plattformsägaren beslutar `godkänd`, ska plattformen meddela båda parter beslutet, begära återbetalning av hela priset till köparen och sätta affären till `återbetald` när betalleverantören bekräftar.
- [ ] När plattformsägaren beslutar `avslagen`, ska plattformen meddela båda parter beslutet, begära utbetalning till säljaren och sätta affären till `utbetald` när betalleverantören bekräftar.
- [ ] Om ett reklamationsbeslut redan har fattats, ska plattformen inte tillåta ett nytt beslut.
- [ ] Om samma besked om återbetalning eller utbetalning kommer flera gånger, ska plattformen behandla det som ett enda besked.

**Inputs / Outputs**:
- **Inputs**: köparens fritext, plattformsägarens beslut, betalleverantörens besked.
- **Outputs**: affär i `reklamation öppen`, `återbetald` eller `utbetald`; notifieringar.

**Priority**: Must / P0

#### FR11: Handlarlista
**Description**: Plattformsägaren lägger till handlare vars villkor tillåter vidareförsäljning och tar bort handlare. När en handlare tas bort tas handlarens aktiva annonser bort, medan påbörjade affärer fortsätter.

**Acceptance Criteria**:
- [ ] När plattformsägaren lägger till en handlare med namn, ska plattformen göra den valbar i nya annonser.
- [ ] När plattformsägaren tar bort en handlare, ska plattformen sluta erbjuda den i nya annonser, sätta handlarens annonser med status `aktiv` till `borttagen` och meddela säljarna.
- [ ] När en handlare tas bort, ska plattformen låta påbörjade affärer för handlarens annonser fortsätta som vanligt.
- [ ] Om en handlare med samma namn redan finns på listan, ska plattformen neka.
- [ ] Om en borttagen handlare läggs till igen, ska plattformen låta tidigare borttagna annonser förbli `borttagen`.

**Inputs / Outputs**:
- **Inputs**: handlarens namn, plattformsägarens val att lägga till eller ta bort.
- **Outputs**: handlarlistan, borttagna annonser, notifieringar.

**Priority**: Must / P0

#### FR12: Spärr
**Description**: Plattformsägaren spärrar ett konto som en separat manuell åtgärd, skild från reklamationsbeslutet, och kan häva spärren. Spärren hindrar kontot från att lägga upp annonser och tar bort kontots aktiva annonser. Köp och påbörjade affärer påverkas inte.

**Acceptance Criteria**:
- [ ] När plattformsägaren spärrar ett konto från en annons, en affär eller en reklamation, ska plattformen hindra kontot från att lägga upp annonser, sätta kontots annonser med status `aktiv` till `borttagen` och meddela säljaren.
- [ ] När ett konto spärras, ska plattformen låta kontots påbörjade affärer fortsätta som vanligt, både som säljare och som köpare.
- [ ] När plattformsägaren häver en spärr, ska plattformen låta kontot lägga upp annonser igen och låta tidigare borttagna annonser förbli `borttagen`.
- [ ] Om kontot redan är spärrat, ska plattformen inte erbjuda att spärra det igen.

**Inputs / Outputs**:
- **Inputs**: plattformsägarens val att spärra eller häva spärr.
- **Outputs**: kontots spärrstatus, borttagna annonser, notifiering.

**Priority**: Must / P0

#### FR13: Notifieringar
**Description**: Plattformen skickar e-post (simulerad) till parterna när något har hänt i en annons eller affär. Koden skickas aldrig med e-post; mejlet länkar till affären.

| Händelse | Köparen får | Säljaren får |
|----------|-------------|--------------|
| Betalningen hålls kvar | Koden har lämnats ut (länk till affären) | Annonsen är såld |
| Påminnelsetiden nås (FR9) | Påminnelse om reklamationstidens slut | – |
| Reklamation öppnad | – | Reklamation öppnad |
| Reklamationsbeslut fattat | Beslutet | Beslutet |
| Utbetalning genomförd | – | Utbetalning har skett |
| Återbetalning genomförd | Återbetalning har skett | – |
| Annons borttagen av plattformen (spärr, borttagen handlare, giltighetsdatum) | – | Annonsen har tagits bort och varför |

**Acceptance Criteria**:
- [ ] När en händelse i tabellen inträffar, ska plattformen skicka e-post till mottagarna i tabellen efter att ändringen har sparats.
- [ ] Plattformen ska aldrig ta med koden i ett mejl.
- [ ] Om samma händelse behandlas flera gånger, ska plattformen skicka mejlet en gång.

**Inputs / Outputs**:
- **Inputs**: händelser från annonser och affärer.
- **Outputs**: mejl i den simulerade e-posttjänsten.

**Priority**: Must / P0

#### FR14: Testläge: simulatorer och inställningar
**Description**: Alla externa tjänster är simulatorer, så att varje väg genom affären kan gås igenom. Testaren väljer utfall i BankID-simulatorn och betalsimulatorn. Bara betalsimulatorn beter sig som en asynkron tjänst: dess besked kommer i efterhand och kan komma flera gånger. BankID-simulatorn svarar direkt, och e-postsimulatorn levererar alltid till en inkorg per konto i appen. Reklamationstiden (N), påminnelsetiden och reservationstiden är inställningar per miljö; i testläge kan N vara minuter.

**Acceptance Criteria**:
- [ ] När en användare loggar in, ska BankID-simulatorn låta användaren välja eller ange en testidentitet (personnummer och namn) och välja utfallet lyckas, avbryts eller misslyckas.
- [ ] När köparen betalar, ska betalsimulatorn visa annonsens saldo och priset och låta köparen välja lyckas, misslyckas eller avbryts, och skicka beskedet till plattformen i efterhand.
- [ ] När säljaren ansöker om mottagarkonto, ska betalsimulatorn låta säljaren ange ett bankkonto och låta testaren välja öppnat, nekat eller avbryt.
- [ ] När plattformen begär utbetalning eller återbetalning, ska betalsimulatorn bekräfta den i efterhand.
- [ ] Betalsimulatorn ska kunna skicka samma besked mer än en gång, så att idempotensen prövas.
- [ ] När plattformen avbryter en betalning, ska betalsimulatorn bekräfta avbrottet och sedan neka ett senare val av lyckas för den betalningen, eller svara att betalningen redan hålls kvar om köparen hann välja lyckas.
- [ ] När plattformen skickar ett mejl, ska e-postsimulatorn lägga det i mottagarens inkorg i appen.
- [ ] Plattformen ska läsa N, påminnelsetiden och reservationstiden (standard 15 minuter) ur miljöns inställningar utan kodändring.
- [ ] Om påminnelsetiden inte är kortare än N, ska plattformen vägra starta och visa varför.
- [ ] Plattformen ska visa i gränssnittet att den kör i testläge utan riktiga pengar, att mejl bara hamnar i inkorgen i appen och att personnummer, namn och e-postadress ska vara påhittade.

**Inputs / Outputs**:
- **Inputs**: testarens val i simulatorerna, miljöns inställningar.
- **Outputs**: besked till plattformen, simulerad e-post.

**Priority**: Must / P0

### User Flows
1. **Säljare, huvudflöde**: loggar in med BankID (första gången: anger e-post) → väljer Lägg upp → ansöker om mottagarkonto (första gången) → betalleverantören öppnar det → fyller i handlare, saldo, pris, giltighetsdatum och kod → annonsen är `aktiv` → får mejl när den är såld → reklamationstiden går ut eller köparen bekräftar → utbetalning, och säljaren får mejl.
2. **Köpare, huvudflöde**: bläddrar och filtrerar på handlare → öppnar en annons → väljer Köp (loggar först in med BankID om det behövs, kommer tillbaka till annonsen och väljer Köp igen) → annonsen blir `reserverad` → betalar i simulatorn → affären visar koden och reklamationstidens slut → kontrollerar koden hos handlaren → bekräftar (utbetalning direkt) eller låter reklamationstiden gå ut.
3. **Reklamation**: köparen reklamerar med fritext under reklamationstiden → säljaren får mejl → plattformsägaren beslutar → `godkänd`: återbetalning av hela priset till köparen; `avslagen`: utbetalning till säljaren → båda får mejl.
4. **Misslyckad, avbruten eller övergiven betalning**: betalningen misslyckas eller avbryts, eller inget besked kommer inom reservationstiden och plattformen avbryter betalningen → annonsen blir `aktiv` igen.
5. **Nekat mottagarkonto**: betalleverantören nekar → säljaren ser att ansökan nekades → ansöker igen.
6. **Spärr eller borttagen handlare**: plattformsägaren spärrar en säljare eller tar bort en handlare → de aktiva annonserna blir `borttagen` och säljarna får mejl → påbörjade affärer fortsätter.

### UI Wireframes
- `docs/design/Presentkortsapp.pdf` – skisser av en presentkortsplånbok för mobil (2021). De gäller som stil och mönster: mörk bakgrund, flikar, nedre navigering, kortlista med summa, kortdetalj, formulär för att lägga till och redigera ett kort, bekräftelsedialog för radering. I MVP:n heter fältet "Värde" i skisserna **Saldo**, och "Butik" väljs ur handlarlistan. Marknadsplatsens skärmar finns inte i skisserna och tas fram under bygget i samma stil.

### Data Requirements
- **Konto**: personnummer, namn, e-postadress, plattformsägarroll, spärr (tidpunkt, hävd eller inte).
- **Mottagarkonto**: status (ansökt, öppnat, nekat) och betalleverantörens referens per ansökan. Bankkontot finns hos betalleverantören, inte hos plattformen.
- **Handlare**: namn och om handlaren finns på listan.
- **Annons**: säljare, handlare, saldo, pris, giltighetsdatum, kod (krypterad), status, när den skapades och ändrades.
- **Reservation**: annons, köpare, start, betalleverantörens betalningsreferens, utfall (kvarhållen, misslyckad, avbruten, utgången) och tidpunkt.
- **Affär**: annons, köpare, tillstånd, tidpunkt då koden lämnades ut, reklamationstidens slut, om påminnelsen har skickats, bekräftelse (tidpunkt), reklamation (fritext, tidpunkt), reklamationsbeslut (utfall, tidpunkt), utbetalning eller återbetalning (begärd, genomförd).
- **Notifiering**: mottagare, händelse, tidpunkt.
- De lagrade tidpunkterna ska räcka för att räkna fram Success Metrics och `docs/PRODUCT.md`:s North Star och ledande indikatorer med frågor mot datan.
- Testdata får raderas helt. MVP:n innehåller inga riktiga personuppgifter, eftersom testarna använder påhittade personnummer, namn och e-postadresser.


## Non-Functional Requirements

| Category | Requirement | Threshold / Target |
|----------|-------------|--------------------|
| Security | Koden är en värdehandling och lagras krypterad. Den syns bara för säljaren på den egna annonsen, för köparen när den har lämnats ut och för plattformsägaren vid en reklamation. | 0 förekomster av koden i mejl, loggar eller andra vyer, kontrollerat med test som söker igenom dem. |
| Security | Personnummer visas aldrig för andra konton; bara plattformsägaren ser dem. | 0 vyer där ett annat kontos personnummer syns för en säljare eller köpare. |
| Security | Plattformsägarrollen går bara att nå med plattformsägarlösenordet. | 0 sätt i test att nå rollen med enbart en identitet i BankID-simulatorn. |
| Reliability | Besked från betalleverantören behandlas idempotent. | 0 dubbla affärer, utbetalningar, återbetalningar eller mejl i test där varje besked skickas två gånger, och 0 ändringar av en annons från besked som hör till en reservation som har upphört. |
| Reliability | Tidsgränser (reklamationstid, påminnelse, reservation, giltighetsdatum) behandlas även efter en omstart. | Behandlas senast 1 minut efter att tiden har gått ut, eller senast 1 minut efter start om plattformen var nere då. |
| Consistency | En reklamation och reklamationstidens utgång kan aldrig båda gälla. | 0 affärer med både begärd utbetalning och öppen reklamation, i test där de sker samtidigt. |
| Consistency | Högst en reservation per annons. | 0 annonser med två samtidiga reservationer i test med samtidiga köp. |
| Usability | Webben fungerar i mobilens webbläsare, på svenska och med saldo och pris i SEK. | Alla sex användarflöden går att genomföra på en skärm som är 360 px bred. |
| Performance | Prototypskala: tiotals till hundratals annonser (`docs/PRODUCT.md`, Proportionality). | p95 svarstid under 1 s med upp till 500 annonser. |


## Edge Cases

| Scenario | Expected Behavior | Recovery Path |
|----------|-------------------|---------------|
| Två köpare väljer att köpa samma annons samtidigt | Den första reserverar annonsen; den andra ser att annonsen inte går att köpa just nu. | Den andra kan köpa om annonsen blir `aktiv` igen. |
| Köparen väljer lyckas i betalsimulatorn medan plattformen avbryter betalningen efter reservationstiden | Hann betalningen hållas kvar skapas affären som vanligt. Annars nekar simulatorn betalningen, reservationen upphör och ingen affär skapas. | Köparen börjar om från annonsen om den är `aktiv`. |
| Ett sent besked om misslyckad eller avbruten betalning kommer efter att reservationen har upphört och en annan köpare har reserverat annonsen | Beskedet ignoreras, och den nya reservationen påverkas inte. | – |
| Betalningen kan inte påbörjas hos betalleverantören efter att annonsen har reserverats | Köparen ser att betalningen inte kunde påbörjas och erbjuds Försök igen. Påbörjas ingen betalning upphör reservationen när reservationstiden har gått, och annonsen blir `aktiv` igen (FR6). | Köparen väljer Försök igen; ett nytt Köp på den egna reservationen påbörjar betalningen. |
| Säljaren ändrar annonsen medan en köpare tittar på den | Köparens försök att köpa nekas, och köparen ser de nya uppgifterna (FR6). | Köparen väljer Köp igen om de nya uppgifterna duger. |
| Säljaren spärras eller handlaren tas bort medan annonsen är `reserverad` | Hålls betalningen kvar fortsätter affären som vanligt. Misslyckas eller avbryts betalningen blir annonsen `borttagen` i stället för `aktiv`. | Säljaren får mejl om att annonsen har tagits bort. |
| Det blir mindre än N kvar till giltighetsdatumet medan annonsen är `reserverad` | Betalningen fullföljs; giltigheten kontrolleras när annonsen reserveras. | – |
| Köparen reklamerar i samma ögonblick som reklamationstiden går ut | Bara en reklamation som tas emot före den sparade reklamationstidens slut gäller; annars gäller utgången (FR10). | Köparen ser utfallet på affären. |
| Köparen bekräftar och reklamerar nästan samtidigt, före reklamationstidens slut | Det som sparas först gäller. | Köparen ser utfallet på affären. |
| Säljaren ändrar koden till en kod som redan finns hos samma handlare i en annan annons, även om den bara skiljer sig i mellanslag, bindestreck eller stora och små bokstäver | Ändringen nekas som vid upplägg (FR3). | Säljaren rättar koden. |
| Köparens konto spärras under en affär | Affären fortsätter; spärren gäller bara att lägga upp annonser. | – |
| Plattformen startas om under en reservation eller reklamationstid | Tidsgränserna behandlas när plattformen är igång igen, inom 1 minut. | – |


## Constraints & Assumptions

### Constraints
- Svenskt gränssnitt, bara SEK, bara digitala koder (`docs/PRODUCT.md`, Technical).
- Alla externa tjänster simuleras bakom skyddslager (ACL) fram till live-temat (`docs/PRODUCT.md`; `docs/DOMAIN-MAP.md`, Integration Patterns).
- Betalningar går bara via betalleverantören; plattformen håller aldrig kundmedel (`docs/PRODUCT.md`, Non-Goals).
- Bara handlare vars villkor tillåter vidareförsäljning får finnas på handlarlistan (`docs/PRODUCT.md`, Regulatory).
- GDPR gäller för kontouppgifter, BankID-identitet och koder (`docs/PRODUCT.md`, Regulatory).
- Prototyp, en utvecklare, modulär monolit med kontexterna i `docs/DOMAIN-MAP.md`; ingen teknikstack vald, och stackvalet registreras som beslut före bygget (`CLAUDE.md`). → Avgjort i ADR-001–ADR-009 (`docs/DECISIONS.md`).
- Ingen avgift i MVP:n; utbetalningen är hela priset (`docs/PRODUCT.md`, Business).
- Bara webb; inga native-appar (`docs/PRODUCT.md`, Non-Goals).

### Assumptions
Alla antaganden nedan är bekräftade av användaren:
- Vem som helst kan bläddra bland annonser, men inloggning krävs för att köpa, och säljaren kan inte köpa sin egen annons.
- Koden skickas aldrig med e-post.
- Testaren väljer utfall i BankID-simulatorn och betalsimulatorn.
- Plattformsägaren har vyer för handlarlistan, reklamationer och spärr.
- Notifieringarna är de i FR13.
- E-postadressen anges vid första inloggningen, eftersom BankID inte ger någon och notifieringar är e-post.
- Säljare och köpare ser inte varandras identitet; bara plattformsägaren ser personnummer.
- Dubblettkontrollen gäller samma kod hos samma handlare, jämförd utan mellanslag och bindestreck och utan hänsyn till stora och små bokstäver.
- Saldo och pris anges i hela kronor.
- Fritexten i en reklamation är högst 2000 tecken.
- Bankkontot stannar hos betalleverantören; plattformen lagrar bara mottagarkontots status.
- Säljaren kan ansöka om mottagarkonto igen efter ett nekande.
- Utbetalning och återbetalning lyckas alltid i simulatorn.
- Den simulerade e-posten hamnar i en inkorg per konto i appen.
- Testarna använder påhittade personnummer, namn och e-postadresser.
- Den som har adressen kan logga in som vilken testidentitet som helst; bara plattformsägarrollen är skyddad.

### Dependencies

| Dependency | Why It Matters |
|------------|----------------|
| `docs/UBIQUITOUS_LANGUAGE.md` | Kraven och koden använder dess termer. |
| `docs/DOMAIN-MAP.md` | Kontexterna och integrationerna som kraven placeras i. |
| `docs/design/Presentkortsapp.pdf` | Stil och mönster för skärmarna. |
| Simulatorerna för BankID, betalleverantör och e-post | Byggs i MVP:n; hela flödet och alla fem vägarna hänger på dem. |


## Open Questions

- Vilken avgränsad kontext äger säljarens mottagarkonto och dess status, och hur får Annonser veta om en spärr så att säljarens aktiva annonser tas bort? `docs/DOMAIN-MAP.md` har bara en fråga om spärrstatus från Konton. → Avgjort i [ADR-010](../../adrs/ADR-010-mottagarkonto-sparr-och-skyddslager.md): Konton äger mottagarkontots status, och betalleverantörens skyddslager (ACL) översätter beskeden och anropar Konton. Annonser frågar Konton om ett konto får lägga upp (öppnat mottagarkonto och inte spärrat). Spärr och borttagen handlare körs av en applikationstjänst som anropar Konton (eller Handlarlista) och Annonser i samma databastransaktion (ADR-001), så att Konton aldrig beror på Annonser.
- Ska påminnelsen före reklamationstidens slut levereras med säker leverans (transaktionell outbox) redan i MVP:n, eftersom den skyddar köparens pengar? `docs/DOMAIN-MAP.md` väntar annars med outbox till live-temat. → Avgjort i [ADR-008](../../adrs/ADR-008-no-outbox-in-mvp.md): ingen outbox; påminnelsen och dess flagga i samma transaktion.
- Hur många dagar ska N vara, och hur lång ska påminnelsetiden vara, i skarpt läge? (`docs/PRODUCT.md`, Open Questions; avgörs före live-temat.)
- Area to revisit: misslyckad utbetalning eller återbetalning hos en riktig betalleverantör – skärps när leverantören väljs inför live-temat.
- Area to revisit: att avbryta en pågående betalning hos en riktig betalleverantör, som FR6 bygger på – skärps av vilka anrop och besked leverantören erbjuder.


## Decisions Log

| Decision | Rationale | Alternatives Considered |
|----------|-----------|-------------------------|
| MVP:n används av dig och några inbjudna testare. | Förtroendemodellen ska visas med andra människor än utvecklaren. | Bara du som demo; öppen testsajt. |
| Framgång är att testare har gått igenom alla fem vägarna minst en gång. | Visar att kedjan håller i varje utfall. | Minst 10 genomförda affärer på 4 veckor; att testarna säger att de skulle lita på tjänsten; låg reklamationsandel. |
| Alla konton loggar in med BankID. | Identifierade köpare avskräcks från falska reklamationer, på samma sätt som identifierade säljare avskräcks från fusk. | E-post och lösenord med BankID bara för säljare; inloggningslänk via e-post; mobilnummer och sms-kod som i skisserna. |
| Före första annonsen ansöker säljaren om mottagarkonto hos betalleverantören med ett bankkonto, och testaren väljer öppnat eller nekat. | Liknar en riktig marknadsplatslösning, och vägen med nekat mottagarkonto går att visa. | Skapas automatiskt vid BankID; bara bekräfta utan bankkonto; bankkonto som alltid godtas. |
| Reklamationstiden (N), påminnelsetiden och reservationstiden är inställningar per miljö; i testläge kan N vara minuter. | Utgången går att visa utan att vänta dagar, och inga demoverktyg behövs. | Knapp som spolar fram en simulerad klocka; bara riktiga dagar. |
| Spärr tar bort säljarens aktiva annonser; påbörjade affärer fortsätter. | Köparens pengar går före bekvämlighet (`docs/PRODUCT.md`, Product Principles). | Bara nya annonser blockeras. |
| Samma kod får inte finnas i en annons som är `aktiv`, `reserverad` eller `såld`. | Hindrar att samma kort säljs två gånger. | Tillåta och lita på reklamation. |
| Priset ska vara större än 0 och högst lika med saldot. | Ingen annons kostar mer än kortets saldo; priset är fritt inom ramen. | Helt fritt pris över 0. |
| En påminnelse till köparen före reklamationstidens slut. | Köparens pengar går före bekvämlighet. | Ingen påminnelse. |
| Reservationen upphör efter 15 minuter utan besked. | Balans mellan långsamma betalare och annonser som låses. | 30 minuter; ingen tidsgräns. |
| Pris, saldo, giltighetsdatum och kod går att ändra medan annonsen är `aktiv`; handlaren går inte att ändra. | `docs/DOMAIN-MAP.md` säger att säljaren ändrar annonser; ingen köpare har sett annonsen som köpbar med andra uppgifter. | Bara priset; ingen ändring alls. |
| En borttagen handlares aktiva annonser tas bort. | Bara handlare på listan får säljas (`docs/PRODUCT.md`, Regulatory). | Annonserna ligger kvar. |
| Giltighetsdatum är obligatoriskt, och en annons går bara att köpa om kortet gäller minst hela reklamationstiden. | Skisserna har giltighetsdatum, och köparen ska alltid hinna kontrollera koden. Ersätter svaret "inte i MVP:n" som gavs innan skisserna fanns med. | Frivilligt fält; inte i MVP:n; köpbar fram till datumet. |
| Gränssnittet säger Saldo, inte Värde som i skisserna. | Samma ord i gränssnittet som i modellen; ordlistan undviker "kortets värde". | Värde. |
| Skisserna gäller som stil och mönster; plånboksfunktionerna ingår inte. | MVP:n handlar om förtroendemodellen, och skisserna saknar marknadsplatsens skärmar. | Plånboken som grund där säljaren väljer Sälj på ett kort; skisserna bara som inspiration. |
| Inga nya skisser före planeringen; marknadsplatsens skärmar tas fram under bygget i skissernas stil. | Snabbaste vägen för en utvecklare. | Skissa de viktigaste skärmarna först. |
| Siffrorna tas fram med frågor mot datan; ingen statistiksida. | Minsta alternativet för en utvecklare i prototypskala. | Statistiksida för plattformsägaren. |
| E-postadress krävs vid första inloggningen. | Notifieringar är e-post och BankID ger ingen adress. | Mobilnummer och sms. |
| Testsajten är öppen för den som har adressen; plattformsägarrollen kräver ett eget lösenord ur miljöns inställningar. | Ingen ska kunna bli plattformsägare genom att ange en identitet i BankID-simulatorn. Testidentiteterna är påhittade, så resten får vara öppet. | Inbjudningskod för att skapa konto; helt öppet med risken nedskriven. |
| Varje betalbesked gäller en viss reservation, och reservationen upphör först när betalningen har avbrutits hos betalleverantören. | Inget sent besked kan göra en annons `aktiv` under en annan köpares reservation eller skapa en affär för en reservation som har upphört, och ingen ny pengarörelse behövs. | Ett sent besked om kvarhållen betalning ger pengarna tillbaka utan affär, vilket kräver en ny term. |
| Reservationen nekas om annonsen har ändrats sedan köparen öppnade den. | Köparen ska veta vad hen får; korrekta saldon går före bekvämlighet. | Reservera med de nya uppgifterna utan att visa dem. |
| Kortet gäller till och med slutet av giltighetsdatumet, svensk tid. | Giltighetsdatumet är ett datum men N kan vara minuter i testläge. | Början av giltighetsdatumet. |
| Två koder räknas som samma kod när de är lika efter att mellanslag och bindestreck har tagits bort, utan hänsyn till stora och små bokstäver ("abcd-1234 " och "ABCD1234" är samma kod). | Blockerar fler dubbletter; säkerhet först. | Bara ta bort mellanslag runt koden och bortse från stora och små bokstäver; exakt likhet efter att mellanslag runt koden har tagits bort. |
| Appen driftsätts enligt ADR-007 (Azure App Service och Azure Database for PostgreSQL Flexible Server i Sweden Central, GitHub Actions) inom MVP:n; den första riktiga driftsättningen görs av utvecklaren. | Testarna måste nå appen för att Success Metrics ska kunna uppnås. | Driften utanför planen. |
