# Handlarlista, lägga upp och bläddra

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S03

## Feature Overview and Goal

**Intent**: A seller can only get money for an unwanted presentkort once it is on offer, and a köpare can only trust the offer if it is for a handlare that allows vidareförsäljning, is not a duplicate of a kod already on offer or sold, and never exposes the kod before the betalning hålls kvar.

**Expected Outcomes**:

- [OC01] The plattformsägare keeps a handlarlista, and only handlare on it can be chosen in an annons.
- [OC02] A seller with an öppnat mottagarkonto lägger upp an annons in a few minutes; it is `aktiv` at once, and an annons breaking the pris, saldo, giltighetsdatum or duplicate-kod rules is refused with the reason at the field.
- [OC03] Anyone, logged in or not, browses the aktiva annonser newest first, filters on handlare and opens an annons, and nobody but the seller ever sees the kod or the seller's identity.
- [OC04] The seller sees their own annonser by status and the kod on their own aktiv annons.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr11-handlarlista` – the add criterion and the duplicate-name criterion this story delivers; removal and re-adding belong to story S09.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr3-lägga-upp-annons` – every criterion except the spärr criterion (story S09), and the description's end-of-giltighetsdatum and kod-equality rules.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr5-bläddra-bland-annonser` – the list, filter, empty-state and kod-visibility criteria; the automatic removal belongs to story S04.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the kod and personnummer Security rows, the 360 px Usability row and the 500-annonser Performance row bind this story.
- `docs/adrs/ADR-005-kod-encryption.md#decision` – AES-256-GCM with a key id per chiffertext, a separate HMAC key, the duplicate check on the HMAC column among the blocking statuses.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` – `sharedDecisions` "Normalisering av koden före HMAC" (what makes two koder the same, and the kod protector this story builds in story S01's shared project `Presentkort.Shared`), "Mottagarkonto i Konton; spärr och borttagen handlare via applikationstjänst" (the Konton query and the gate on `/listings/new`) and "Namn på miljöns inställningar" (the key setting names).
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `annonslista.html` (with the two-column grid above 768 px), `annonslista-tom.html`, `handlarfilter.html`, `annons.html` without its Köpknapp block (story S05), `lagg-upp-annons.html` (both variants), `mina-annonser.html` (variants A and B), `min-annons-aktiv.html` without ✎, Ändra and Ta bort (story S04), `handlarlista.html` without Ta bort (story S09), and `plattformsagare.html` with only its Handlarlista row (stories S08 and S09 add the others). Page chrome per `page-inventory.md#shared-navigation-and-page-chrome`.
- `docs/DECISIONS.md#still-current` – timestamps in UTC; Swedish time only for display and the end of giltighetsdatum.


## Acceptance Scenarios

- **S01 [OC02,OC03,OC04] [runtime] Säljaren lägger upp och annonsen syns för alla (walking skeleton)**
  - **Given** handlaren Stadens Bokhandel is on the handlarlista, reklamationstid is 7 days, Sara Säljare is logged in with an öppnat mottagarkonto, the app runs against a real PostgreSQL, and the browser is 360 px wide
  - **When** Sara chooses Sälj, then Lägg upp annons, picks Stadens Bokhandel, enters saldo 500, pris 420, giltighetsdatum 2027-03-31 and kod `QW7R-2K9M-XP4T`, and chooses Lägg upp; then a logged-out visitor opens Annonser and the annons
  - **Then** Sara's Min annons shows Aktiv, Stadens Bokhandel, 420 kr, Saldo 500 kr, Giltighetsdatum 2027-03-31 and the kod `QW7R-2K9M-XP4T`; the visitor's Annonser shows the annons first with 420 kr, Saldo 500 kr, Stadens Bokhandel and "Gäller t.o.m. 2027-03-31"; the annons page shows those values and "Koden lämnas ut först när betalningen hålls kvar"; and neither the list nor the annons page contains the kod, Sara's namn or her personnummer

- **S02 [OC01] Plattformsägaren lägger till en handlare**
  - **Given** a konto with the plattformsägarroll for the session and a handlarlista with Åhléns and Filmstaden
  - **When** it enters the plattformsägarlösenord, lands on Plattformsägare, opens Handlarlista, enters "Clas Ohlson" and chooses Lägg till
  - **Then** Handlarlista shows Clas Ohlson, Filmstaden, Åhléns in Swedish alphabetical order (Å last), each with its number of aktiva annonser; Plattformsägare's Handlarlista row shows "3 handlare"; and Clas Ohlson is offered in Lägg upp annons

- **S03 [OC01] Handlare med samma namn nekas**
  - **Given** Åhléns is on the handlarlista
  - **When** the plattformsägare adds " åhléns " or submits an empty name
  - **Then** the page shows "Det finns redan en handlare med det namnet." (or "Obligatoriskt" for the empty name) at the field, and the handlarlista still has one Åhléns

- **S04 [OC01] Plattformsägarens sidor kräver rollen**
  - **Given** a logged-in konto without the plattformsägarroll, and a logged-out visitor
  - **When** each requests Plattformsägare or Handlarlista, or posts a new handlare directly
  - **Then** the konto is refused, the visitor is sent to Logga in, and no handlare is added

- **S05 [OC02] Lägg upp kräver inloggning och öppnat mottagarkonto**
  - **Given** a logged-out visitor, and separately logged-in konton whose mottagarkonto is missing, `ansökt` or `nekat`
  - **When** each chooses Lägg upp annons from Mina annonser, opens Lägg upp annons by its address `/listings/new`, or posts an annons directly
  - **Then** the visitor is sent to Logga in and returns to Lägg upp annons after the login; each konto without an öppnat mottagarkonto is sent to story S02's mottagarkonto page; and no annons is stored

- **S06 [OC02] Ogiltiga fält nekas med orsak vid fältet**
  - **Given** a seller with an öppnat mottagarkonto on Lägg upp annons, and reklamationstid 7 days
  - **When** the seller chooses Lägg upp with, in turn: no handlare chosen and an empty kod; saldo 0; saldo 500 and pris 600; pris 0; giltighetsdatum two days ahead; a handlare id that is not on the handlarlista (a tampered post)
  - **Then** each time no annons is stored, the entered values remain, and the field shows respectively "Obligatoriskt"; a message that saldo must be greater than 0; "Priset ska vara större än 0 och högst lika med saldot (500 kr)."; the same pris message; "Kortet måste gälla minst hela reklamationstiden."; and "Obligatoriskt" at Handlare

- **S07 [OC02] Giltighetsdatumet gäller till slutet av dagen, svensk tid**
  - **Given** reklamationstid 10 minutes and a seller with an öppnat mottagarkonto
  - **When** the seller lägger upp an annons with giltighetsdatum 2026-12-04 at 23:45 Swedish time, and again at 23:55 Swedish time
  - **Then** the first is stored as `aktiv` (15 minutes remain until the end of 2026-12-04) and the second is refused with "Kortet måste gälla minst hela reklamationstiden." (5 minutes remain)

- **S08 [OC02] Samma kod hos samma handlare nekas**
  - **Given** an annons at Stadens Bokhandel with kod `abcd-1234 ` in status `aktiv`, and separately in `reserverad`, in `såld` and in `borttagen`
  - **When** a seller lägger upp an annons at Stadens Bokhandel with kod `ABCD1234`, and another at Åhléns with the same kod
  - **Then** the Stadens Bokhandel annons is refused with "Koden finns redan till salu eller är såld hos den här handlaren." while the existing annons is `aktiv`, `reserverad` or `såld`, and accepted while it is `borttagen`; the Åhléns annons is accepted

- **S09 [OC03] Annonslistan visar aktiva annonser, nyaste först**
  - **Given** three aktiva annonser laid up in the order A, B, C, and one annons in each of `reserverad`, `såld` and `borttagen`
  - **When** a logged-out visitor opens the start page
  - **Then** it shows "3 annonser · nyaste först" and C, B, A with handlare, pris, saldo and giltighetsdatum, and none of the other three

- **S10 [OC03] Filtrera på handlare**
  - **Given** aktiva annonser at Filmstaden (2) and Åhléns (1), and Bio & Bistro on the handlarlista without annonser
  - **When** the visitor opens the handlarfilter, chooses Filmstaden and Visa annonser, and then opens the filter again and closes it with ✕
  - **Then** the filter lists Alla handlare (3 aktiva annonser, preselected), Bio & Bistro (0), Filmstaden (2) and Åhléns (1) in Swedish order; the list shows only the two Filmstaden annonser with "Filmstaden" in the filter chip; and closing with ✕ leaves that selection unchanged

- **S11 [OC03] Inga annonser för urvalet**
  - **Given** no aktiva annonser at Filmstaden, and separately no aktiva annonser at all
  - **When** the visitor filters on Filmstaden, and separately opens the start page without filter
  - **Then** the first shows "Det finns inga annonser för Filmstaden just nu." with Visa alla handlare and the Sälj link; the second shows that there are no annonser with the Sälj link; neither shows an empty list heading

- **S12 [OC03,OC04] Koden och säljaren syns bara för säljaren**
  - **Given** Sara's aktiv annons with kod `QW7R-2K9M-XP4T`, and a second logged-in konto Karl Köpare
  - **When** Karl and a logged-out visitor open Annonser and the annons, and Karl requests Sara's Min annons page by its address
  - **Then** no page they get contains the kod, Sara's namn or her personnummer, and Min annons is refused to Karl; only Sara's Min annons shows the kod

- **S13 [OC04] Mina annonser per status**
  - **Given** Sara with two aktiva annonser and one in each of `såld` and `borttagen`, and separately Karl with no annonser
  - **When** each opens Sälj
  - **Then** Sara sees the tabs Aktiva (2), Reserverade (0), Sålda (1), Borttagna (1) with Aktiva selected and its rows, each tab lists its status's annonser in the same row format, an aktiv row opens Min annons, and + Lägg upp annons is offered; Karl sees "Du har inga annonser" with Lägg upp annons; a logged-out visitor is sent to Logga in


## Structural Criteria

- **SC01** The kod is stored only as AES-256-GCM chiffertext carrying its key id, plus `HMAC(handlare + normaliserad kod)` under a separate key; no column holds the kod or the normalized kod in plain text, and decryption with an earlier key id still works after the active key changes (ADR-005).
- **SC02** At most one annons in `aktiv`, `reserverad` or `såld` can hold the same HMAC, enforced by the database, so two simultaneous Lägg upp of the same kod at the same handlare store one annons and refuse the other with the duplicate message.
- **SC03** The app refuses to start when the kod key or the HMAC key is missing or is not a 256-bit key, naming the setting, as story S01's settings validation does.
- **SC04 [runtime]** Annonslistan answers with p95 under 1 s with 500 aktiva annonser, with and without a handlare filter (NFR Performance).
- **SC05** Annonser reads the konto and its right to lägga upp only through Konton's public functions, and Konton gains no dependency on Annonser (ADR-001's architecture test from story S01 covers the new types).


## Scope & Boundaries

### Work Areas
- Shared project `Presentkort.Shared` (story S01's): the kod protector (AES-GCM), so Affär can keep its own encrypted copy (story S05).
- Annonser module: handlare and annons persistence with migrations, the HMAC over the normalized kod, and the public functions for handlarlista, lägga upp and the queries the pages use.
- Web host: start page as Annonslista with the handlarfilter, Annons, Sälj (Mina annonser), Lägg upp annons (replacing story S02's placeholder at `/listings/new`), Min annons, Plattformsägare and Handlarlista pages; the plattformsägarlösenord's success target; kod key settings validation.
- Test projects: integration tests for Annonser and the kod protection; Playwright journeys at 360 px.

### What We're NOT Doing
- Köp on the annons page, the "Logga in för att köpa" and "Det här är din annons" variants, and the Köpknapp block – story S05.
- Ändra and Ta bort on Min annons, the ✎ action, and the automatic removal near the giltighetsdatum – story S04. Until then an aktiv annons with less than N left stays listed.
- Min annons for `såld`, `reserverad` and `borttagen` (`min-annons-sald.html`) – stories S04 and S05; their rows in Mina annonser link to the routes those stories build.
- Removing a handlare, re-adding a removed one, the "om handlaren finns på listan" flag and Ta bort on Handlarlista – story S09.
- The spärr gate on Lägg upp and the `sparrat-konto.html` page – story S09, which extends Konton's "får lägga upp" query that this story calls.
- The mottagarkonto page, Konton's mottagarkonto status and "får lägga upp" query, and the gate on `/listings/new` – story S02 builds them; this story replaces the placeholder behind the gate and asks the same query again in the post.
- Reklamationer and Konton och spärr rows on Plattformsägare – stories S08 and S09.
- The guard that searches mejl and logs for the kod – story S04, which sends the first mejl; this story still never logs the kod.
- Pagination or search in Annonslistan – prototype scale (`docs/PRODUCT.md#proportionality`, tiotals–hundratals annonser), and SC04 covers 500.
- Saldo or giltighetsdatum checks against the handlare – out of scope in the PRD (`prd.md#out-of-scope`).
- Renaming a handlare – FR11 offers only add and remove.


## Architecture Decision

**Approach**: Annonser (with Handlarlista) owns handlare and annons tables, computes the HMAC from the HMAC key over the handlare id and the normalized kod, and has a partial unique index on the HMAC column for the three blocking statuses that backs the duplicate check. The kod protector (`GiftCardCodeProtector`), which encrypts with the active AES-GCM key and tags each chiffertext with its key id, is built by this story in the shared project `Presentkort.Shared`, so Affär can use it for its own copy (story S05). Lägg upp annons at `/listings/new` sits behind story S02's gate on GET, and the post asks Konton's "får lägga upp" query again. All pages are static SSR (ADR-002); the handlarfilter is a bottom sheet driven by the query string, so the selected handlare is a bookmarkable address. Keys bind from `GiftCardCode:ActiveKeyId`, `GiftCardCode:EncryptionKeys:<id>` (base64, 32 bytes each) and `GiftCardCode:HmacKey` (base64, 32 bytes), the names in the plan's shared decision "Namn på miljöns inställningar" that story S10 sets as app settings. Routes and code names (ADR-011): the start page Annonslista at `/` with the handlarfilter as `?merchant={id}`, Annons at `/listings/{id}`, Mina annonser at `/my-listings` (story S01's navigation), Min annons at `/my-listings/{id}`, Plattformsägare at `/platform-owner` (the address story S01's Mer row "Plattformsägare (aktiv)" already links to, `Paths.PlatformOwner`, internal to `Presentkort.Accounts`) and Handlarlista at `/merchants`; tables `listings_merchant` and `listings_listing` in `Presentkort.Listings`; the annons status is stored as `Active`, `Reserved`, `Sold` or `Removed` (aktiv, reserverad, såld, borttagen).
**Why this over the floor**: The floor, storing the kod as text with an equality check, is ruled out by the NFR Security row ("Koden är en värdehandling och lagras krypterad") and ADR-005; a check-then-insert duplicate test alone is ruled out by FR3's duplicate criterion under concurrent posts, hence SC02's index.

ASSUMPTION: The HMAC input is the handlare's id and the normalized kod, so a handlare's identity, not its name, scopes the duplicate check – story S09 re-adding a removed handlare as a new row would let a kod from its old annonser be laid up again, which FR3 permits only if those annonser are `borttagen`, and story S09 decides whether re-adding reuses the row.


## Constraints & Gotchas

- **Constraint**: "Slutet av giltighetsdatumet, svensk tid" is the start of the next day in `Europe/Stockholm`, converted to UTC for comparison with the current time plus N; DST changes the offset between dates – Workaround: resolve the zone with `TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm")` (IANA ids work on Windows and Linux in .NET 10) and read now from story S02's injected `TimeProvider`, passed to the rule rather than read from the database, so scenario S07 can fix the clock.
- **Constraint**: Swedish alphabetical order (Å, Ä, Ö after Z) is wrong under invariant or ordinal sorting, and globalization-invariant mode breaks it – Workaround: sort handlare with an `sv-SE` culture comparer (or a PostgreSQL ICU `sv-SE` collation); do not enable invariant globalization.
- **Constraint**: The kod must not reach logs, exception messages, validation summaries or EF Core's parameter logging – Workaround: keep `EnableSensitiveDataLogging` off, and never put the kod in a log message or exception text; the duplicate error names the rule, not the kod.


## Implementation Plan

### Implementation Tasks

- **TI01** Annonser stores handlare (namn, unique case-insensitively after trimming) and offers public functions to add a handlare and list the handlarlista in Swedish order with each handlare's number of aktiva annonser. Follows story S01's per-module DbContext and migrations pattern.
  - **Verify**: `tests/Presentkort.Tests/Listings/MerchantListTests.cs#AddAndListMerchants` – adding gives scenario S02's order and counts, and " åhléns " beside Åhléns and an empty name are refused per scenario S03 with nothing stored.
  - **SATISFIES**: S02, S03

- **TI02** Plattformsägare (Handlarlista row with "N handlare") and Handlarlista (add form with the wireframe's hint, error at the field, list without Ta bort) exist behind story S01's plattformsägare policy, and a correct plattformsägarlösenord now lands on Plattformsägare instead of Mer. Plattformsägare's route is `/platform-owner`, so Mer's "Plattformsägare (aktiv)" row reaches it instead of the not-found page, and it replaces the test-only page `/test/platform-owner` (`PresentkortApp.PlatformOwnerTestPage`) in story S01's proofs `tests/Presentkort.Tests/Accounts/PlatformOwnerRoleTests.cs#RoleCannotBeReachedWithBankIdAlone` and `tests/Presentkort.E2E/PlatformOwnerTests.cs#CorrectAndWrongPassword`, after which the test host's startup filter for it is removed. Depends on TI01.
  - **Verify**: `tests/Presentkort.E2E/MerchantListTests.cs#PlatformOwnerAddsMerchant` – scenarios S02 and S03 at 360 px, entering Plattformsägare once after the password and once more from Mer's "Plattformsägare (aktiv)" row at `/platform-owner`; story S01's two proofs above pass against `/platform-owner`; `tests/Presentkort.Tests/Listings/MerchantListAccessTests.cs#PlatformOwnerPagesRequireRole` – scenario S04 for both pages and the direct post.
  - **SATISFIES**: S02, S03, S04

- **TI03** A kod protector in story S01's shared project `Presentkort.Shared` encrypts and decrypts the kod with AES-256-GCM tagged by key id, and Annonser computes the HMAC over the handlare id and the kod normalized per the plan's "Normalisering av koden före HMAC"; the keys are validated at startup. Tests use generated keys.
  - **Verify**: `tests/Presentkort.Tests/Listings/GiftCardCodeProtectionTests.cs#EncryptDecryptAndNormalizedHmac` – round trip, a chiffertext under an older key id still decrypts after the active id changes, `abcd-1234 ` and `ABCD1234` give the same HMAC at one handlare and different ones at two; `tests/Presentkort.Tests/Listings/GiftCardCodeProtectionTests.cs#RefusesToStartWithoutValidKeys` – each missing or wrong-length key fails host start naming the setting.
  - **SATISFIES**: SC01, SC03

- **TI04** Annonser stores annonser (säljare's konto id, handlare, saldo and pris in whole kronor, giltighetsdatum, encrypted kod, HMAC, status, created and changed in UTC) with a partial unique index on the HMAC for `Active`, `Reserved` and `Sold`, and a lägga-upp function that validates FR3's rules and maps a unique violation to the duplicate error. Depends on TI01, TI03.
  - ASSUMPTION: A kod that is empty after normalization counts as missing ("Obligatoriskt") – a source rule for minimum kod length would replace it.
  - ASSUMPTION: The saldo message is "Saldot ska vara större än 0." and a non-integer saldo or pris is refused with "Ange beloppet i hela kronor." – the PRD fixes whole kronor but no wording.
  - **Verify**: `tests/Presentkort.Tests/Listings/PublishTests.cs#ValidUntilLastsToEndOfDaySwedishTime` – scenario S07 with a fixed `TimeProvider`; `tests/Presentkort.Tests/Listings/PublishTests.cs#SameCodeAtSameMerchantRefused` – scenario S08 for each status, with the existing annons's status set through Annonser's persistence; `tests/Presentkort.Tests/Listings/PublishTests.cs#ConcurrentPublishOfSameCode` – SC02 with two parallel calls storing one annons; `tests/Presentkort.Tests/Listings/PublishTests.cs#CodeStoredOnlyEncrypted` – SC01: no text column of the annons table contains the kod or its normalized form.
  - **SATISFIES**: S07, S08, SC01, SC02

- **TI05** Lägg upp annons at `/listings/new` replaces story S02's placeholder behind story S02's gate, so a logged-out visitor goes to Logga in with the return address and a konto that the "får lägga upp" query refuses goes to the mottagarkonto page, on GET; the post applies the same refusals. Depends on TI04.
  - **Verify**: `tests/Presentkort.Tests/Listings/PublishGateTests.cs#RequiresLoginAndOpenedRecipientAccount` – scenario S05 for missing, `ansökt` and `nekat` mottagarkonto and the logged-out visitor, with no annons stored after a direct post; `cmd: dotnet test --project tests/Presentkort.Tests -- --filter-class "*.ModuleBoundaryTests"` – SC05 passes with `Presentkort.Listings`' new types.
  - **SATISFIES**: S05, SC05

- **TI06** Lägg upp annons offers only handlare on the handlarlista, shows the wireframe's hints with N in readable form, shows each error under its field with the entered values kept, and on success opens the seller's Min annons. Depends on TI05.
  - ASSUMPTION: N is shown in the largest whole unit that fits ("7 dagar", "10 minuter", "2 timmar", "5 sekunder") by one duration formatter, which stories S05 and S06 reuse for the reservationstid – a request for another format changes that formatter.
  - **Verify**: `tests/Presentkort.E2E/PublishListingTests.cs#InvalidFieldsRefusedWithReason` – each case of scenario S06 at 360 px, including the tampered handlare id posted outside the form.
  - **SATISFIES**: S06

- **TI07** The start page is Annonslista: aktiva annonser newest first with count line, the handlarfilter bottom sheet with Alla handlare preselected and counts, the filter chip naming the chosen handlare, the empty states, and a two-column grid above 768 px. Depends on TI04.
  - ASSUMPTION: The empty state without filter reads "Det finns inga annonser just nu." with the Sälj link – the wireframe shows only the filtered case.
  - ASSUMPTION: A filter address naming an unknown handlare id shows the unfiltered list – a request to show the empty state instead changes one branch.
  - **Verify**: `tests/Presentkort.E2E/BrowseListingsTests.cs#NewestFirstFilterAndEmptyState` – scenarios S09, S10 and S11 at 360 px, and the grid at 1280 px.
  - **SATISFIES**: S09, S10, S11

- **TI08** The Annons page shows handlare, pris, saldo, giltighetsdatum, Upplagd, the kod notice and the Tryggt köp box, never the kod or seller identity; an annons that is not `aktiv`, or does not exist, gives the app's not-found page to everyone but its seller. Depends on TI07.
  - ASSUMPTION: A non-aktiv annons is not found for others – story S05 shows `reserverad` as "går inte att köpa just nu" and may change this branch.
  - **Verify**: `tests/Presentkort.E2E/ListingTests.cs#CodeAndSellerVisibleOnlyToSeller` – scenario S12, asserting on the full HTML of each response for Karl and the logged-out visitor.
  - **SATISFIES**: S12

- **TI09** Sälj always opens Mina annonser, for every logged-in konto, with the four status tabs and counts, the empty state, + Lägg upp annons linking to `/listings/new`, and rows that open Min annons for an aktiv annons; Min annons shows the seller their own aktiv annons with the decrypted kod and refuses any other konto. Depends on TI04, TI06.
  - **Verify**: `tests/Presentkort.E2E/MyListingsTests.cs#MyListingsByStatus` – scenario S13, with the `såld` and `borttagen` annonser set through Annonser's persistence; `tests/Presentkort.E2E/ListingTests.cs#CodeAndSellerVisibleOnlyToSeller` – also covers Min annons refused to Karl.
  - **SATISFIES**: S12, S13

- **TI10** Annonslistan meets the NFR Performance threshold at 500 aktiva annonser. Depends on TI07.
  - **Verify**: `tests/Presentkort.Tests/Listings/BrowseListingsPerformanceTests.cs#Answers500ListingsUnderOneSecond` – against the Testcontainers PostgreSQL with 500 aktiva annonser over 6 handlare, 50 warm requests each with and without filter give p95 under 1 s.
  - **SATISFIES**: SC04

- **TI11** The Playwright suite runs scenario S01 end to end at 360 px on Kestrel with a Testcontainers PostgreSQL and nothing doubled; the öppnat mottagarkonto comes from story S02's betalsimulator flow or its public functions, and the handlare from TI01's function. Depends on TI06, TI08, TI09.
  - **Verify**: `tests/Presentkort.E2E/PublishListingTests.cs#SellerPublishesAndListingVisibleToAll` – every Then clause of scenario S01, with the full HTML of the visitor's pages searched for the kod, namn and personnummer.
  - **SATISFIES**: S01


## Discovered Requirements

- **Gate and placeholder from story S02** – The placeholder at `/listings/new` is `src/Presentkort.Web/Components/Pages/NewListingPage.razor`, whose GET gate asks `IAccounts.MayPublishAsync` and sends a logged-out visitor to Logga in and a konto without öppnat mottagarkonto to `/recipient-account`. Mottagarkonto's back arrow and active tab point to Mer because Mina annonser did not exist yet. Rationale: the FIS was written before story S02 placed them. Interpretation: replace the placeholder in place or move it with its gate; repointing Mottagarkonto's back arrow to `/my-listings` per the wireframe is optional. Traced from: S02/TI08. Date: 2026-12-04.


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
- ASSUMPTION: Min annons renders the seller's own listing in every status with its status badge, and shows the code only while the listing is `aktiv`, so the Sålda and Borttagna rows of Mina annonser lead somewhere until stories S04 and S05 build their variants – a request to show not-found for them instead changes one branch in `MyListingPage.razor`.
- ASSUMPTION: The code is stored as the seller wrote it, untrimmed ("säljarens text som den skrevs"); only the HMAC input is normalized – a request to trim it changes `ListingsService.PublishAsync`.
- ASSUMPTION: An unparseable date gives "Ange datumet som ÅÅÅÅ-MM-DD.", a merchant name over 100 characters "Namnet får vara högst 100 tecken." and a code over 200 characters "Koden får vara högst 200 tecken." – the PRD sets no wording or limits; a source rule replaces them.
- ASSUMPTION: The handlarfilter sheet opens with `?filter=1` beside `?merchant={id}`; "Alla handlare" counts the sum of the merchants' aktiva annonser – a request for another parameter name changes `Home.razor` only.
- The pages live in the Web host, which composes Konton's `IAccounts.MayPublishAsync` with Annonser's `IListings.PublishAsync`, so `Presentkort.Listings` references no other module (SC05).
- Lägg upp annons always renders its form element (empty for an account that may not publish), so a direct post reaches the gate's redirect instead of Blazor's error for an unknown form name; found by `PublishGateTests#RequiresLoginAndOpenedRecipientAccount`, which fails when the post's re-check is removed.
- Development keys for the code were added to `appsettings.Development.json`, like the development platform owner password; the test host generates new keys per run.
- Tidy (blocking a required check): `tests/Presentkort.E2E/MessageListTests.cs#ListFilterAndSendAgain` (story S02) failed under the full E2E suite's heavier parallel load with "expected Levererat, was Köat" for Karl's message: it asserted that message's status once after a reload that only waited for Sara's, and the static page never updates. It now reloads until Karl's message is delivered too; the full E2E suite then passed four runs in a row.
- NOTICED BUT NOT TOUCHING: Mottagarkonto's back arrow still leads to Mer; the wireframe's `/my-listings` is optional per the Discovered Requirement above.

- Tidy (defect surfaced mid-run, blocking a required check): `src/Presentkort.Accounts/Pages/More.razor` (stories S01/S02) set the account before awaiting its recipient account, so a render while it waited failed with a NullReferenceException and a 500 – seen intermittently in `MerchantListAccessTests#PlatformOwnerPagesRequireRole`. Both are now set together; regression test `tests/Presentkort.Tests/Accounts/MorePageTests.cs#RendersWhenAccountQueryCompletesFirst` failed first (500) and passes after the fix.

#### Review

- Reviewed: fresh reviewer, `andthen:review --quick --fix` (code lens) against this FIS – no verdict-level defect; OC01–OC04 attestation held. Fixed: F1 (LOW) `SwedishFormat.EndOfDay` threw for giltighetsdatum 9999-12-31, giving a 500 – now the last date never ends, regression test `PublishTests#LastRepresentableValidUntilAccepted`. Open: F2 (LOW, Note, `ambiguous-intent`) `Merchant.Normalize` trims and lower-cases only, so Unicode-equivalent forms (precomposed vs combining é) or doubled inner spaces count as different merchant names – suggested `NormalizationForm.FormC` and whitespace collapsing; location `src/Presentkort.Listings/ListingsDbContext.cs`. Visual validation (fresh reviewer, `andthen:visual-validation`, 360 px and 1280 px, screenshots in `.agent_temp/visual-s03/`): every required view passes, no P1/P2. P3s open: one-word merchant initials ("FI" for Filmstaden); price and merchant weight lighter than the wireframe; no ⚲ in the 1280 px app bar (the chip opens the filter); the empty state's Sälj link wraps with a large line gap; no illustration placeholders; no drag handle on the sheet; detail labels sit 2–3 px above values; field errors render below the hint for Pris and Kod; Mina annonser's tab bar overhangs the cards by 16 px at 1280 px; Min annons's amount card is left-aligned rather than centred; Plattformsägare's row has no icon. Gap: `docs/design/Presentkortsapp.pdf` could not be rendered, so style was judged against its PRD description only. Routing: Note.
