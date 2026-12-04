# Köpa med kvarhållen betalning

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S05

## Feature Overview and Goal

**Intent**: The kvarhållen betalning with the kod lämnad ut in the same moment is the trust model the MVP exists to prove; until a buyer can pay and get the kod this way, none of the five paths through an affär can be walked.

**Expected Outcomes**:

- [OC01] A logged-in buyer chooses Köp on an aktiv annons, pays in the betalsimulator, and when the betalning hålls kvar finds the affär in kod utlämnad with the kod and reklamationstidens slut, while the annons is såld.
- [OC02] A misslyckad or avbruten betalning makes the annons aktiv again (path 5), and no besked – late, repeated, or for an ended reservation – creates a second affär, a second mejl, or a change to another reservation.
- [OC03] A buyer who cannot buy the annons right now – it is not aktiv, it has changed, its kort does not last the reklamationstid, or it is their own – is told why and never reaches the betalning.
- [OC04] Buyer and seller each see the affär's tillstånd and reklamationstidens slut and get a mejl, and the kod is shown only to the buyer.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr6-köpa-och-betala` – the acceptance criteria this story delivers, except the two reservationstid criteria (story S06).
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr7-affären-och-koden` – affärssidan and its access rule; the Bekräfta and Reklamera actions are stories S07 and S08.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr13-notifieringar` – the "Betalningen hålls kvar" row for both parties, and the no-kod and once-only criteria.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr14-testläge-simulatorer-och-inställningar` – the betalsimulator's payment criterion and its besked sent more than once.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#edge-cases` – the rows on two concurrent buyers, the late besked after a new reservation, the seller changing the annons, and giltighetsdatum passing N while reserverad.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the kod and personnummer Security rows, the Reliability idempotency row, the one-reservation Consistency row and the 360 px Usability row.
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `annons.html` (all three Köp variants), `annons-inte-kopbar.html` (variants A, B, C), `betalsimulator-betalning.html`, `vantar-pa-besked.html`, `betalning-ej-genomford.html` (variants A and B; C is story S06), `mina-kop.html` (both variants), `affar.html` without Bekräfta and Reklamera, and `min-annons-sald.html` (main Såld variant in kod utlämnad; the Reserverad variant is story S04's). Page chrome per `page-inventory.md#shared-navigation-and-page-chrome`.
- `docs/adrs/ADR-001-modular-monolith.md#decision` – the kvarhållen change spans Annonser and Affär in one transaction; the boundary is set in the application service.
- `docs/adrs/ADR-002-dotnet-blazor.md#consequences` – the page the buyer returns to waits for a besked; this story settles how (Architecture Decision).
- `docs/adrs/ADR-005-kod-encryption.md#decision` – the kod stays encrypted at rest on both sides of the hand-over.
- `docs/adrs/ADR-006-payment-simulator-webhook.md#decision` – the besked path this story adds three besked types to.
- `docs/adrs/ADR-008-no-outbox-in-mvp.md#decision` – mejl after commit with a dedupliceringsnyckel.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` `sharedDecisions` "Betalleverantörens skyddslager och besked" (the outgoing port, idempotency keys and retry), "Notifieringar efter commit med dedupliceringsnyckel" and "Normalisering av koden före HMAC" (Affär's own encrypted copy of the kod) – the seams stories S01–S04 build and this story extends.


## Acceptance Scenarios

- **S01 [OC01,OC04] [runtime] Köp med kvarhållen betalning lämnar ut koden (walking path)**
  - **Given** seller Sara has an aktiv annons for Stadens Bokhandel with saldo 500 kr, pris 420 kr, giltighetsdatum 90 days ahead and kod `QW7R-2K9M-XP4T`, reklamationstid is 10 minutes, and buyer Bo is logged in on a 360 px browser against the app on a real PostgreSQL
  - **When** Bo opens the annons, chooses Köp för 420 kr, sees saldo 500 kr and Att betala 420 kr in the betalsimulator, chooses Lyckas, and waits on Väntar på besked
  - **Then** the annons is reserverad for Bo while he pays; after the poller delivers the besked over HTTP to the app's webhook, Väntar på besked moves on by itself to the affär, which shows the kod `QW7R-2K9M-XP4T`, Stadens Bokhandel, saldo 500 kr, Betalt 420 kr (hålls kvar), the giltighetsdatum, tillstånd Kod utlämnad and reklamationstidens slut 10 minutes after the kvarhållen besked was handled, as date and time in Swedish time; the annons is såld and no longer in the annonslista

- **S02 [OC01] Inloggning före köp**
  - **Given** a logged-out visitor on an aktiv annons
  - **When** the visitor chooses Logga in med BankID för att köpa and completes the BankID login
  - **Then** the visitor is back on the same annons with Köp offered, and no reservation exists until Köp is chosen

- **S03 [OC03] Egen annons går inte att köpa**
  - **Given** Sara is logged in and opens her own aktiv annons from the annonslista
  - **When** the page is shown, and a Köp request for it is sent anyway
  - **Then** the page shows "Det här är din annons" with Visa din annons and no Köp, and the request is refused without a reservation

- **S04 [OC01] Köparen har redan reservationen**
  - **Given** Bo chose Köp and left the betalsimulator without choosing an outcome, and separately Bo chose Köp but the betalning could not be created at the betalleverantör
  - **When** Bo opens the annons and chooses Köp again (in the second case after the error, through Försök igen)
  - **Then** in the first case Bo is sent back to the same betalning in the betalsimulator; in the second Bo first sees an error with Försök igen, and Försök igen creates the betalning once and sends him to it; in both the annons still has exactly one reservation, his

- **S05 [OC02,OC03] [runtime] Två köpare samtidigt**
  - **Given** an aktiv annons and two logged-in buyers
  - **When** both choose Köp at the same time, and in a separate case a buyer chooses Köp on a såld annons
  - **Then** exactly one reservation exists; the other buyer, and the buyer of the såld annons, see "Annonsen går inte att köpa just nu." (variant A) with Tillbaka till annonserna and are not sent to the betalsimulator

- **S06 [OC03] Annonsen har ändrats sedan köparen öppnade den**
  - **Given** Bo opened an annons at pris 420 kr, and Sara then changed the pris to 450 kr and the giltighetsdatum
  - **When** Bo chooses Köp för 420 kr
  - **Then** no reservation is made, and Bo sees variant B: the new pris and giltighetsdatum each marked "ändrat från …" with the old value, the unchanged saldo shown plainly, and Köp för 450 kr; choosing that reserves the annons

- **S07 [OC03] Kortet gäller inte hela reklamationstiden**
  - **Given** an aktiv annons whose giltighetsdatum ends, at the end of that day in Swedish time, less than reklamationstiden from now
  - **When** a buyer chooses Köp
  - **Then** no reservation is made and the buyer sees "Kortet gäller inte hela reklamationstiden och går inte att köpa." (variant C)

- **S08 [OC02] Misslyckad eller avbruten betalning gör annonsen aktiv igen (path 5)**
  - **Given** Bo has the reservation and is in the betalsimulator
  - **When** Bo chooses Misslyckas, and in a second purchase Avbryt, and the besked is delivered
  - **Then** Väntar på besked moves on to Betalningen genomfördes inte with "Betalningen misslyckades" or "Du avbröt betalningen" respectively and "Inga pengar har dragits."; the reservation has ended with that utfall, the annons is aktiv in the annonslista again, no affär exists, and Bo can buy it again

- **S09 [OC02] [runtime] Samma besked två gånger**
  - **Given** a kvarhållen besked has been handled for Bo's reservation, and a misslyckad besked for another buyer's reservation
  - **When** the tester chooses Skicka igen for each in the betalsimulator's besked list
  - **Then** there is still one affär for the annons, one "koden har lämnats ut" mejl to Bo and one "annonsen är såld" mejl to Sara, and the second annons is still aktiv with its state unchanged

- **S10 [OC02] Sent besked för en reservation som har upphört**
  - **Given** Bo's reservation ended with a misslyckad besked, and Cecilia has since reserved the same annons
  - **When** an avbruten or misslyckad besked for Bo's betalning arrives (a new besked id for the old reservation)
  - **Then** it is ignored: Cecilia's reservation and the annons's status are unchanged, and Cecilia's kvarhållen besked later creates her affär as usual

- **S11 [OC01] Giltighetsdatumet passerar N under reservationen**
  - **Given** Bo reserved an annons while its kort lasted more than reklamationstiden, and before the besked arrives less than reklamationstiden remains
  - **When** the kvarhållen besked arrives
  - **Then** the affär is created and the kod lämnas ut as in scenario S01; the annons is never set to borttagen while reserverad

- **S12 [OC04] Affären och vem som får öppna den**
  - **Given** Bo's affär in kod utlämnad
  - **When** Bo, Sara, a logged-in plattformsägare, a third logged-in konto, and a logged-out visitor each open its address
  - **Then** Bo sees the affär page of scenario S01 with Kopiera and no seller identity; Sara and the plattformsägare see the affär's details, tillstånd and reklamationstidens slut without the kod; the third konto is refused without any affär detail; the logged-out visitor is sent to Logga in

- **S13 [OC04] Mina köp**
  - **Given** Bo has two affärer in kod utlämnad with different reklamationstidens slut, and Cecilia has none
  - **When** each opens Mina köp
  - **Then** Bo sees both, newest first, each with handlare, saldo, betalt pris, Kod utlämnad and "Reklamationstiden går ut" with date and time, the one whose reklamationstid ends first marked "Kontrollera koden" and lifted to the top, each row opening its affär; Cecilia sees "Du har inga köp ännu" with Bläddra bland annonser

- **S14 [OC04] Säljaren ser sin reserverade och sålda annons**
  - **Given** Sara's annons is first reserverad by Bo and then såld to him
  - **When** Sara opens it from Mina annonser at each point
  - **Then** while reserverad she sees "En köpare håller på att betala." with no Ändra or Ta bort; once såld she sees Såld, the affär's tillstånd Kod utlämnad and reklamationstidens slut, and never Bo's namn or personnummer

- **S15 [OC04] Mejl till köpare och säljare när betalningen hålls kvar**
  - **Given** Bo's betalning hålls kvar for Sara's annons
  - **When** the change has been saved
  - **Then** Bo's Inkorg gets one mejl that the kod has been lämnad ut, linking to the affär, and Sara's Inkorg gets one mejl that the annons is såld, linking to her annons; neither mejl contains the kod in any form


## Structural Criteria

- **SC01** Annonser hands out the kod only through its markera-såld function for the reserving reservation, called only by Affär; no other public function of Annonser returns a sold annons's kod, and no module but Affär calls that one (ADR-001, `docs/DOMAIN-MAP.md` Annonser→Affär).
- **SC02** The kvarhållen change is one transaction: when any step after the annons is set to såld fails, the annons stays reserverad, no affär exists and the besked is not marked handled, so a redelivery can complete it.
- **SC03** The kod appears in no mejl and no log line written during this story's flows, checked by story S04's guard extended with them (NFR Security).
- **SC04** Affär reaches the betalleverantör only through a port Affär defines: the skyddslager (`Presentkort.PaymentProvider`) implements it and the host wires it, Affär never references the skyddslager project, and the architecture test allows the skyddslager to reference Affär's and Konton's public types and forbids Affär → skyddslager (ADR-001, `plan.json#sharedDecisions`).


## Scope & Boundaries

### Work Areas
- Annonser: public reservation functions (reservera, släpp reservation, markera såld och lämna ut koden), the annons page's Köp variants and the inte-köpbar variants, the seller's min annons in reserverad and såld.
- Affär: reservation and affär persistence with migrations, the Köp application service, the betalleverantör port and the recorded "betalning skapad" request with its poller retry, kvarhållen and misslyckad/avbruten handling, the affär page, Mina köp, and a public affär-for-annons function for the seller's page.
- Betalsimulator: create betalning deduplicated on the reservation reference, the payment page with outcomes, the three besked types in its queue and besked list.
- Betalleverantörens skyddslager: its implementation of Affär's port (create betalning), the host's wiring of it, and translation of the three besked types into Affär with deduplication.
- Notifieringar: the "betalningen hålls kvar" events for buyer and seller.
- Web host: Väntar på besked and Betalningen genomfördes inte pages; Mina köp tab target.
- Tests: integration suite and Playwright suite.

### What We're NOT Doing
- The reservationstid timeout, the platform's avbrott of a betalning, and the simulator refusing Lyckas after an avbrott – story S06, including variant C of Betalningen genomfördes inte.
- Bekräfta and Reklamera on the affär page, and the affär states after kod utlämnad – stories S07 and S08 add them with their actions.
- The kod shown to the plattformsägare – story S08 shows it on the reklamation page only.
- A spärrat seller or a removed handlare during a reservation ending as borttagen – story S09.
- Avgift – the full pris is held; avgift starts in the live theme (PRD Out of Scope).
- Real-time push (SignalR) to the waiting page – the refresh in the Architecture Decision is enough at prototype scale (`docs/PRODUCT.md#proportionality`).


## Architecture Decision

**Approach**: Affär owns the Köp application service and the reservation record (köpare, start, betalning skapad begärd and kvitterad, utfall, tidpunkt) and the affär; Annonser owns the annons status and exposes reservera, släpp and markera-såld as conditional updates keyed on the reservation id, so a besked for an ended reservation changes nothing. Affär reaches the betalleverantör through a port it defines and the skyddslager implements (SC04): it records the request in its transaction, calls after commit, and the poller retries a request the betalleverantör has not acknowledged; creating a betalning carries the reservation reference as idempotency key, which the simulator dedups on, and besked refer to that reference. On kvarhållen, the skyddslager calls Affär, which in one transaction marks the annons såld, receives the kod from Annonser, stores its own copy encrypted with the kod protector in the shared project `Presentkort.Shared`, which story S03 builds there (ADR-005), sets kod utlämnad and reklamationstidens slut = handled-time + reklamationstid; mejl go after commit. Väntar på besked is a static SSR page that refreshes every 3 seconds until the reservation has an utfall.
**Why this over the floor**: The floor – Annonser selling its own annons and keeping the kod – is ruled out by the Domain Map's Annonser→Affär relationship ("Koden lämnas bara ut till Affär") and by later stories reading the kod from the affär (story S08); an interactive page for waiting is ruled out by ADR-002 ("Interactive Server används bara på sidor som tydligt vinner på det") and by the buyer arriving from an external redirect; Affär calling the skyddslager directly is ruled out by the shared decision "Affär refererar aldrig skyddslagret", and calling inside the transaction by a real betalleverantör never being inside the platform's transaction.
**Flow**:
1. Annons page posts Köp with the pris, saldo and giltighetsdatum it showed → Affär's Köp service: same buyer's open reservation → step 2 for its betalning; else Annonser.reservera (aktiv, not the seller, shown fields unchanged, giltighet ≥ reklamationstid) creates the reservation and records "betalning skapad" as begärd in the same transaction.
2. After commit, Affär calls its port to create the betalning keyed on the reservation reference (saldo, pris, return address); the skyddslager creates it at the betalsimulator, which returns the existing betalning for a known reference; Affär marks the request kvitterad and the buyer is redirected to the simulator. A failed call leaves the reservation and shows the buyer an error with Försök igen, which repeats Köp; the poller also retries the unacknowledged request. A reservation whose betalning is never created ends through story S06's timeout like any other.
3. The simulator queues the chosen besked and redirects to Väntar på besked; the poller (story S02) POSTs it to the webhook.
4. The skyddslager dedupes on besked id, resolves the reservation by its reference, and calls Affär: kvarhållen → step above; misslyckad/avbruten → reservation utfall + Annonser.släpp, in one transaction; a reservation with an utfall → ignore.
5. Waiting page: affär exists → affär page; utfall misslyckad/avbruten → Betalningen genomfördes inte.

ASSUMPTION: Affär owns the reservation record and Annonser only the reserverad status with the reservation id – a decision placing reservations in Annonser would move the Köp service's persistence and story S06's timeout query.


## Constraints & Gotchas

- **Constraint**: Story S04's ändra and ta bort and this story's reservera race on the same annons row – Workaround: reservera is a single conditional UPDATE on status aktiv and the shown pris, saldo and giltighetsdatum, never read-then-write; if story S04's ändra is not itself conditional on aktiv, record it as `NOTICED BUT NOT TOUCHING:`.
- **Constraint**: "Slutet av giltighetsdatumet" is the end of that day in Swedish time (FR3, `docs/DECISIONS.md#still-current`) – Workaround: use the same rule function stories S03 and S04 use for upplägg and automatic removal, so the three checks never disagree.
- **Constraint**: The kod is plaintext only in memory at the hand-over and on the buyer's affär page – Workaround: never put the affär entity or the hand-over result in a log statement or exception message; scenario S15 and SC03 check mejl and logs.
- **Constraint**: The webhook and the poller's delivery are story S02's; the integration and E2E hosts need the poller interval short and the app's own base URL set, as story S02's tests do.


## Implementation Plan

### Implementation Tasks

- **TI01** Annonser offers Affär reservera, släpp reservation and markera såld och lämna ut koden (`Reserve`, `ReleaseReservation`, `MarkSoldAndHandOutCode`), each a conditional update on the annons and the reservation id, refusing with a reason (inte aktiv, ändrad with the current values, giltighet för nära, egen annons).
  - ASSUMPTION: "Ändrad sedan köparen öppnade den" compares the buyer-visible pris, saldo and giltighetsdatum the annons page showed, so a kod-only change does not refuse the buyer – a ruling that any change counts would compare the ändrad tidpunkt instead.
  - **Verify**: `tests/Presentkort.Tests/Listings/ReservationTests.cs#ReserveReleaseAndMarkSold` – each refusal reason, release and såld only for the matching reservation id, and markera såld returning the kod once; `tests/Presentkort.Tests/Listings/ReservationTests.cs#ConcurrentBuysGiveOneReservation` – 10 parallel reservera calls on one annons give exactly one success on a real PostgreSQL.
  - **SATISFIES**: S05, S06, S07, S10

- **TI02** Affär stores reservations and affärer through its own migrations and defines the betalleverantör port, which the skyddslager implements and the host wires; its Köp service reserves for a logged-in buyer and records "betalning skapad" as begärd in the same transaction, then after commit creates the betalning through the port keyed on the reservation reference and marks it kvitterad; the poller retries an unacknowledged request; a repeated Köp by the same buyer on their own open reservation returns its betalning, creating it when missing; a failed creation shows the buyer an error with Försök igen. Depends on TI01.
  - ASSUMPTION: The error reads "Betalningen kunde inte startas." with Försök igen – no wireframe gives the text, and the user's wording replaces it.
  - **Verify**: `tests/Presentkort.Tests/Deals/BuyTests.cs#BuyReservesAndStartsPayment` – a reservation with its betalning kvitterad, annons reserverad, the simulator betalning holding saldo and pris; a second Köp by the same buyer returns the same betalning and no new reservation; the seller's own Köp is refused; a failing port call leaves the reservation with the request unacknowledged and the error shown, and both a repeated Köp and a poller pass then create exactly one betalning for the reservation reference; `tests/Presentkort.Tests/Architecture/ModuleBoundaryTests.cs#ModulesDependOnlyOnEachOthersPublicFunctions` – passes with the skyddslager referencing Affär's public port, and a temporary reference from Affär to `Presentkort.PaymentProvider` makes it fail (checked once, then removed).
  - **SATISFIES**: S03, S04, SC04

- **TI03** The betalsimulator creates one betalning per reservation reference (a repeated create returns the existing one); its payment page shows saldo, Att betala and how long the reservation holds, offers Lyckas, Misslyckas and Avbryt once per betalning, queues the matching besked with a unique id and the reservation reference, lists it in the besked list with Skicka igen, and returns the buyer to Väntar på besked. Pattern: story S02's mottagarkonto simulator page and besked.
  - ASSUMPTION: A betalning accepts one outcome; a second choice shows that the outcome is already chosen – story S06 adds the refusal after an avbrott on top.
  - ASSUMPTION: The reservationstid is shown with story S03's duration formatter (largest whole unit), so a test with seconds shows "5 sekunder" – a fixed text from the user would drop the setting from the copy.
  - **Verify**: `tests/Presentkort.Tests/Simulators/PaymentTests.cs#OutcomeQueuesOneMessagePerPayment` – two creates with one reservation reference give one betalning, each outcome queues one besked of its type, a second choice queues nothing, and Skicka igen queues the same besked id again.
  - **SATISFIES**: S01, S08, S09

- **TI04** The skyddslager translates kvarhållen into Affär's one-transaction hand-over (annons såld, affär in kod utlämnad with the encrypted kod, utlämnad tidpunkt and reklamationstidens slut), misslyckad and avbruten into the reservation's utfall and a released annons, ignores a besked whose reservation already has an utfall, and handles a besked id once. Depends on TI02, TI03.
  - **Verify**: `tests/Presentkort.Tests/Deals/PaymentMessageTests.cs#HeldPaymentCreatesDealOnce` – one affär with reklamationstidens slut = handled time + reklamationstid, annons såld, also when less than reklamationstid remains to giltighetsdatum, and a redelivered besked id changes nothing; `tests/Presentkort.Tests/Deals/PaymentMessageTests.cs#FailedCancelledAndLateMessage` – each gives an aktiv annons and no affär, and a late besked for an ended reservation leaves a newer reservation untouched; `tests/Presentkort.Tests/Deals/PaymentMessageTests.cs#FaultAfterSoldRollsBackEverything` – a fault injected after the annons is set såld leaves it reserverad, no affär, and the besked unhandled.
  - **SATISFIES**: S08, S09, S10, S11, SC02

- **TI05** After the kvarhållen commit, Notifieringar gets the buyer's and the seller's events with dedupliceringsnyckel affär + händelsetyp, linking to the affär and the seller's annons. Depends on TI04. Pattern: story S04's "annons borttagen" event.
  - ASSUMPTION: Subjects are "Koden har lämnats ut" and "Din annons är såld", each body naming handlare, saldo and pris – the user's wording replaces the text only.
  - **Verify**: `tests/Presentkort.Tests/Notifications/PaymentHeldTests.cs#OneEmailEachToBuyerAndSellerWithoutCode` – after the besked is handled twice, each Inkorg holds one mejl with the right link and neither contains the kod raw or normalized.
  - **SATISFIES**: S15, S09

- **TI06** The annons page shows the Köp variant for the viewer (Köp för {pris}, Logga in med BankID för att köpa with return to the annons, or Det här är din annons) and posts Köp with the shown values; a refusal renders variant A, B or C of annons-inte-köpbar. Depends on TI02.
  - **Verify**: `tests/Presentkort.E2E/BuyTests.cs#BuyVariantsAndRefusedBuy` – scenario S02's login and return, scenario S03's page, and variants A, B and C of scenarios S05, S06 and S07 including "ändrat från" on the changed fields and Köp för 450 kr reserving.
  - **SATISFIES**: S02, S03, S05, S06, S07

- **TI07** Väntar på besked refreshes every 3 seconds and moves on to the affär or to Betalningen genomfördes inte (variants misslyckad and avbruten), both refusing any konto but the reservation's buyer. Depends on TI04.
  - **Verify**: `tests/Presentkort.E2E/BuyTests.cs#FailedAndCancelledPayment` – scenario S08 end to end at 360 px through the real webhook, including the annons back in the annonslista and bought again.
  - **SATISFIES**: S08

- **TI08** The affär page shows scenario S12's views per role, the kod with Kopiera only to the buyer, and refuses everyone else; dates show in Swedish time. Depends on TI04.
  - ASSUMPTION: A refused konto gets the app's not-found page, so the address reveals nothing about the affär – a request for an explicit "Du har inte behörighet" page changes only the response.
  - **Verify**: `tests/Presentkort.Tests/Deals/DealPageTests.cs#WhoSeesDealAndCode` – the five viewers of scenario S12 over HTTP, the kod only in the buyer's response, and no personnummer or seller namn in any.
  - **SATISFIES**: S12

- **TI09** Mina köp lists the logged-in buyer's affärer per scenario S13, with its empty state. Depends on TI04.
  - **Verify**: `tests/Presentkort.Tests/Deals/MyPurchasesTests.cs#ListOrderAndCheckTheCode` – order, the single "Kontrollera koden" row lifted first, row links, another buyer's affärer absent, and the empty state.
  - **SATISFIES**: S13

- **TI10** The seller's Min annons, which story S04 built with its Reserverad variant, gains the Såld variant from Affär's public affär-for-annons function, with no Ändra or Ta bort and no buyer identity; this task extends story S04's page rather than rebuilding it. Depends on TI04.
  - **Verify**: `tests/Presentkort.Tests/Listings/MyListingSoldTests.cs#ReservedAndSoldShowDealState` – scenario S14 over HTTP, including the absence of the buyer's namn and personnummer.
  - **SATISFIES**: S14

- **TI11** The kod never leaves Annonser except through markera såld to Affär, and this story's flows add no kod to mejl or logs. Depends on TI04, TI05.
  - **Verify**: `tests/Presentkort.Tests/Architecture/ModuleBoundaryTests.cs#CodeIsHandedOutOnlyToDeals` – fails if a module other than Affär references Annonser's markera-såld function or if another public Annonser function returns a sold annons's kod; story S04's kod guard test runs over scenario S01's and S08's flows with no hit in mejl or captured logs.
  - **SATISFIES**: SC01, SC03

- **TI12** The Playwright suite buys an annons end to end at 360 px on Kestrel with a Testcontainers PostgreSQL, the poller delivering besked over HTTP to the webhook, with nothing doubled. Depends on TI06, TI07, TI08.
  - **Verify**: `tests/Presentkort.E2E/BuyTests.cs#BuyWithHeldPaymentHandsOutCode` – every Then clause of scenario S01, then Skicka igen on the kvarhållen besked leaving one affär and one mejl per party (scenario S09's first case).
  - **SATISFIES**: S01, S09


## Discovered Requirements

- **Poller API from story S02** – A module registers a deadline handler with `services.AddPollerHandler<THandler>()` (`Presentkort.Shared.Polling`); the handler implements `IPollerHandler.RunAsync(DateTimeOffset now, CancellationToken ct)`, receives the pass's now from the injected `TimeProvider` and claims each row in its own unit of work. Integration tests run a pass with `app.RunPollerPassAsync()` (`tests/Presentkort.Tests/TestHost/PaymentProviderSteps.cs`); `PresentkortApp` sets `Settings:PollerInterval` to one hour, so a test that needs passes in real time sets it itself, and the E2E host runs it every second. Rationale: the FIS was written before story S02 named the seam. Interpretation: use these names; the shared decision "Tidsgränser i en gemensam poller" is unchanged. Traced from: S02/TI01. Date: 2026-12-04.
- **Besked types in the skyddslager and simulator from story S02** – The webhook (`src/Presentkort.PaymentProvider/ProviderMessageWebhook.cs`) rejects a besked type it does not know with 400, so each new besked type is added both to its parser and to the simulator's `ProviderMessageType` with its wire name, display name and list category (`Payment`, `Payout`, `Refund` filter chips already exist). Deduplication on besked-id (`payment_provider_processed_message`) and the unit of work around the module call are in place. In integration tests the simulator's webhook calls go to the test server and can be failed or delayed through `PresentkortApp.Webhook`. Rationale: the FIS was written before story S02 chose to reject unknown types. Interpretation: extend the existing classes rather than add a second endpoint. Traced from: S02/TI04. Date: 2026-12-04.

- **Annons page and Min annons from story S03** – The Annons page is `src/Presentkort.Web/Components/Pages/ListingPage.razor` at `/listings/{id}`: a listing that is not `Active` gives the app's not-found page to everyone but its seller (`NavigationManager.NotFound()`), and it has no Köp block yet. Min annons (`MyListingPage.razor`, `/my-listings/{id}`) renders a `Sold` or `Reserved` listing with its badge but without the code. The code protector `GiftCardCodeProtector` (`Presentkort.Shared.GiftCardCodes`, `Encrypt`/`Decrypt`, keys `GiftCardCode:*`) is ready for Affär's own copy; the reservationstid text can use `SwedishFormat.Duration`. Rationale: this FIS was written before S03 placed them. Interpretation: S05 replaces the not-found branch for `Reserved` with "går inte att köpa just nu" and adds the Köp variants on ListingPage, and adds the sold variant on MyListingPage. Traced from: S03/TI08, S03/TI09. Date: 2026-12-04.


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
