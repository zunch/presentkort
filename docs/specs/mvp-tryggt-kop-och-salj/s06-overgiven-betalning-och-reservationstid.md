# Övergiven betalning och reservationstid

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S06

## Feature Overview and Goal

**Intent**: A buyer who leaves a betalning unfinished must not hold an annons for good, and the platform must never release an annons while the betalleverantör can still hold the buyer's money, so that path 5 through the affär (övergiven betalning makes the annons aktiv igen) works without ever losing a betalning or creating an affär for a reservation that has ended.

**Expected Outcomes**:

- [OC01] An annons whose betalning gets no besked within the reservationstid becomes aktiv igen once the betalleverantör has confirmed the avbrott, and the buyer sees that the betalning took too long.
- [OC02] A buyer who chose lyckas before the avbrott gets the affär as usual, and a betalning the platform has avbrutit can never be held afterwards: never both.
- [OC03] Repeated avbrott requests, re-sent or late besked, and a restart change nothing twice and still end the reservation within 1 minute of when it should.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr6-köpa-och-betala` – the reservationstid criteria (the last three before "samma besked") and the "besked för en reservation som har upphört" criterion this story extends to the new besked.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr14-testläge-simulatorer-och-inställningar` – the simulator's avbrott criterion.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#edge-cases` – the row "Köparen väljer lyckas i betalsimulatorn medan plattformen avbryter betalningen" and the row on a late besked after another buyer has reserved.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the two Reliability rows (idempotens, tidsgränser after a restart within 1 minute) and the Consistency row "Högst en reservation per annons".
- `docs/adrs/ADR-004-deadline-poller.md#decision` – one transaction per row, conditional UPDATE or `FOR UPDATE SKIP LOCKED`, the avbrott may be sent twice; its Implementation Notes ask for an index on the deadline column.
- `docs/adrs/ADR-006-payment-simulator-webhook.md#decision` – the avbrott is queued as a besked in the simulator's table and delivered over the webhook; besked id and reservation referens per its Implementation Notes.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` `sharedDecisions` "Betalleverantörens skyddslager och besked" (Affär's port, the reservation reference as idempotency key, the avbrott without a betalning) and "Tidsgränser i en gemensam poller" (the clock seam and on-demand pass).
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `betalning-ej-genomford.html` Variant C (reservationstiden löpte ut), `betalsimulator-besked.html` row type "Avbrott bekräftat" under the filter Betalning, and the refusal of Lyckas noted on `betalsimulator-betalning.html`.


## Acceptance Scenarios

- **S01 [OC01] [runtime] Övergiven betalning gör annonsen aktiv igen**
  - **Given** Sara Säljare's aktiv annons hos Stadens Bokhandel (saldo 500 kr, pris 420 kr), the environment's reservationstid set to 5 seconds and the poller interval to about a second, and Karl Köpare who chose Köp and reached the betalsimulator's betalning page
  - **When** Karl chooses no outcome and returns to the app's Väntar på besked page
  - **Then** after the reservationstid the betalsimulator's Besked till plattformen lists "Avbrott bekräftat" with Karl's reservation as referens (also under the filter Betalning); once it is delivered Karl's page shows "Betalningen genomfördes inte" with "Betalningen tog för lång tid och avbröts efter 5 sekunder" (the reservationstid in story S03's duration formatter) and "Inga pengar har dragits."; the reservation has ended with utfall utgången, no affär exists, and the annons is aktiv in the annonslista with Köp offered to another buyer

- **S02 [OC01] Annonsen förblir reserverad tills avbrottet är bekräftat**
  - **Given** Karl's reservation whose reservationstid has passed, the platform has requested the avbrott, and the "Avbrott bekräftat" besked is still Köat in the simulator
  - **When** Lisa Köpare chooses Köp on the annons
  - **Then** the annons is still reserverad for Karl, Lisa sees that the annons inte går att köpa just nu, and Karl's Väntar på besked page keeps waiting

- **S03 [OC02] Köparen hann välja lyckas före avbrottet**
  - **Given** Karl chose Lyckas in the betalsimulator, and the "Betalning kvarhållen" besked has not been delivered when the reservationstid passes
  - **When** the platform requests the avbrott
  - **Then** the simulator answers that the betalning already hålls kvar (no "Avbrott bekräftat" besked exists for it), the affär is created in kod utlämnad with the kod lämnad ut to Karl and the annons såld as for any held betalning, and the "betalningen hålls kvar" mejl reaches Karl and Sara once each

- **S04 [OC02] Plattformen hann avbryta först**
  - **Given** the platform has requested the avbrott of Karl's betalning before Karl chose an outcome, and Karl still has the betalning page open
  - **When** Karl chooses Lyckas
  - **Then** the simulator refuses it and says the betalning has been avbruten by the platform and no money has been drawn, no "Betalning kvarhållen" besked is queued, no affär exists, and back in the app Karl sees scenario S01's "tog för lång tid" message once the avbrott is confirmed

- **S05 [OC02] [runtime] Lyckas och avbrott samtidigt**
  - **Given** 20 reservations whose reservationstid has passed, each with a betalning that has no outcome
  - **When** for each, the buyer's Lyckas and the platform's avbrott reach the simulator at the same time
  - **Then** every betalning ends either held – an affär exists, the annons is såld, no "Avbrott bekräftat" besked – or avbruten – Lyckas refused, the reservation ended as utgången, the annons aktiv – and none ends both ways or neither

- **S06 [OC03] Avbrott och besked behandlas en gång**
  - **Given** a reservation past its reservationstid, and separately a reservation that Karl's "Betalning misslyckad" besked already ended before Lisa reserved the same annons
  - **When** the platform requests the avbrott of the first betalning twice and the tester uses Skicka igen on its "Avbrott bekräftat" besked, and for the second, the platform's avbrott of Karl's old betalning is confirmed after Lisa's reservation started
  - **Then** the simulator holds one "Avbrott bekräftat" besked per betalning (Skickat counts up on Skicka igen), the first reservation ends once and its annons changes once, and Lisa's reservation and the annons stay as they were

- **S07 [OC03] [runtime] Tidsgränsen behandlas efter omstart eller ett misslyckat anrop**
  - **Given** a reservation whose reservationstid passed while the app was stopped, a reservation whose avbrott request to the betalleverantör failed, and a reservation whose betalning was never created at the betalleverantör
  - **When** the app runs again, and the poller keeps running after the failed request
  - **Then** within 1 minute the avbrott is requested (again for the failed one), and each reservation ends as utgången once the avbrott is confirmed; for the reservation without a betalning, a later attempt to create its betalning is refused

- **S08 [OC03] Reservationer som inte ska avbrytas lämnas i fred**
  - **Given** a reservation still inside its reservationstid, a reservation ended by a "Betalning avbruten" besked, and a reservation ended by a held betalning
  - **When** the poller runs
  - **Then** no avbrott is requested for any of them and none of them or their annonser changes


## Structural Criteria

- **SC01** The avbrott reaches the betalsimulator only through Affär's betalleverantör port (story S05), which the skyddslager implements, and the new besked type plugs into story S02's skyddslager and poller: no module other than the skyddslager's simulator adapter references the betalsimulator module, and no second background service or webhook endpoint exists (ADR-001, ADR-006).
- **SC02** The poller's query for reservations past their reservationstid uses an index, and the schema has no pending model changes (ADR-004 Implementation Notes).


## Scope & Boundaries

### Work Areas
- Betalsimulator module: avbrott keyed on the reservation reference (also when no betalning exists, refusing a later create for it), the "Avbrott bekräftat" besked type in its queue and Besked till plattformen, refusal of Lyckas after an avbrott, serialization of outcome and avbrott per reservation reference.
- Betalleverantörens skyddslager: its implementation of the port's "avbryt betalning" through its simulator adapter; inbound "Avbrott bekräftat" besked translated to ending the reservation.
- The module story S05 gives the reservation: the port's "avbryt betalning" operation, the reservationstid deadline handler registered in story S02's poller, the "avbrott begärt" and "avbrott kvitterat" state on the reservation, the utfall utgången, and the migration with its index.
- Story S05's betalning pages: Variant C of Betalningen genomfördes inte, reached from Väntar på besked.
- Test projects: integration tests in `tests/Presentkort.Tests`, the E2E journey in `tests/Presentkort.E2E`.

### What We're NOT Doing
- A mejl when a reservation ends – FR13's table has no such event.
- A spärrad seller or a removed handlare making the annons borttagen instead of aktiv when the reservation ends – story S09 owns that edge case for every way a reservation ends.
- Re-checking the giltighetsdatum when the reservation ends – the PRD checks it only when the annons is reserved (Edge Cases).
- An Avbryt button for the buyer in the app – the buyer avbryter only in the betalsimulator (story S05).
- Signature checks on the webhook – live-temat (ADR-006).


## Architecture Decision

**Approach**: The reservation gets "avbrott begärt" and "avbrott kvitterat" timestamps. A deadline handler in story S02's poller claims each reservation without utfall whose start plus reservationstid has passed, with now read from the injected `TimeProvider` (registered by story S01's host) and passed to the query (conditional UPDATE or `FOR UPDATE SKIP LOCKED`, one transaction per row), records avbrott begärt, commits, and only then calls Affär's betalleverantör port (story S05) with the reservation reference as idempotency key, because a real betalleverantör is never inside the platform's transaction; the skyddslager implements the call. The simulator answers every avbrott with a besked over the webhook: "Avbrott bekräftat" when it avbryter – also when no betalning exists for the reference, after which it refuses to create one for it – or a re-delivery of the betalning's own "Betalning kvarhållen" besked (same besked id) when the buyer already chose lyckas, so the platform handles both answers through the besked handling it already has and the reservation, still open, yields the affär as in story S05.
**Why this over the floor**: The floor, ending the reservation when the reservationstid passes, is ruled out by FR6: "en reservation upphör först när betalningen har avbrutits hos betalleverantören" and "Om betalleverantören svarar att betalningen redan hålls kvar … skapa affären som vanligt".
**Flow**:
1. Poller tick: claim an overdue reservation without utfall whose avbrott is not requested, or was requested more than 1 minute ago and not kvitterat by the betalleverantör; set avbrott begärt; commit.
2. Affär's port → skyddslager → simulator adapter → betalsimulator: avbryt betalning keyed on the reservation reference (idempotent, locked per reference); on acknowledgement Affär records avbrott kvitterat.
3. Simulator: no betalning → record the reference as avbruten av plattformen (refusing a later create) and queue one "Avbrott bekräftat"; no outcome, misslyckad or avbruten → mark avbruten av plattformen once and queue one "Avbrott bekräftat"; kvarhållen → queue the existing "Betalning kvarhållen" besked again.
4. Poller delivers the besked to the webhook; the skyddslager dedupes on besked id.
5. "Avbrott bekräftat" for an open reservation → reservation ends as utgången and the annons is released through story S05's "släpp reservation"; for an ended reservation → ignored.
6. "Betalning kvarhållen" for an open reservation, avbrott begärt or not → affär as in story S05.

ASSUMPTION: The answer "betalningen hålls redan kvar" is the re-delivered "Betalning kvarhållen" besked rather than a synchronous reply – a betalleverantör API whose avbrott call returns the state synchronously would move the affär creation for this case into the deadline handler.
ASSUMPTION: An avbrott the betalleverantör has not acknowledged is requested again after 1 minute, matching the NFR's 1-minute bound – a different retry interval from the user changes one value.


## Constraints & Gotchas

- **Constraint**: The buyer's Lyckas and the platform's avbrott race inside the betalsimulator – Workaround: both lock the simulator's betalning row for the reservation reference (`SELECT … FOR UPDATE`) and decide on its current outcome, so exactly one wins (scenario S05); an avbrott for a reference without a betalning, and a create for the same reference, serialize the same way.
- **Constraint**: Story S05's handling of "Betalning kvarhållen" may accept only a reservation in its plain pending state – Workaround: a reservation with avbrott begärt is still open and must yield the affär (TI04).
- **Constraint**: The wireframe `betalning-ej-genomford.html` notes that the reservation is released when the page is shown, which contradicts FR6 – Workaround: showing the page never changes a reservation; only an ending besked does.


## Implementation Plan

### Implementation Tasks

- **TI01** The betalsimulator avbryter a betalning idempotently on the reservation reference under a per-reference lock: no betalning → the reference is avbruten av plattformen with one "Avbrott bekräftat" besked and a later create for it is refused; no outcome, misslyckad or avbruten → avbruten av plattformen with one "Avbrott bekräftat" besked referencing the reservation; kvarhållen → its "Betalning kvarhållen" besked is queued again; a later Lyckas is refused with a message and queues nothing. Besked till plattformen shows the new type under Betalning.
  - ASSUMPTION: The refusal reads "Betalningen har avbrutits av plattformen. Inga pengar har dragits." with Tillbaka till appen – the wireframe gives no text, and the user's wording replaces it.
  - **Verify**: `tests/Presentkort.Tests/Simulators/PaymentCancellationTests.cs#CancellationIsIdempotentAndRefusesLaterSuccess` – two avbrott give one "Avbrott bekräftat"; Lyckas after avbrott is refused and queues nothing; avbrott after Lyckas queues the same "Betalning kvarhållen" besked id again and no "Avbrott bekräftat"; an avbrott for a reference with no betalning queues one "Avbrott bekräftat" and a later create for that reference is refused.
  - **SATISFIES**: S04, S06, S07

- **TI02** Affär's betalleverantör port (story S05) gains "avbryt betalning" keyed on the reservation reference, which the skyddslager implements through its simulator adapter; the skyddslager translates a delivered "Avbrott bekräftat" besked into ending an open reservation as utgången with the annons released through story S05's "släpp reservation", once per besked id, and ignores it for an ended reservation. Depends on TI01.
  - **Verify**: `tests/Presentkort.Tests/Deals/CancellationConfirmedTests.cs#MessageEndsReservationOnce` – posting the besked twice to the webhook ends the reservation once and changes the annons once; a besked for Karl's ended reservation leaves Lisa's reservation and the annons unchanged; `tests/Presentkort.Tests/Architecture/ModuleBoundaryTests.cs#ModulesDependOnlyOnEachOthersPublicFunctions` – still passes, only the simulator adapter references the betalsimulator module, and Affär references no skyddslager type.
  - **SATISFIES**: S06, SC01

- **TI03** The reservationstid deadline handler, registered in story S02's poller, claims overdue reservations without utfall (now from the injected `TimeProvider`, passed to the query), records avbrott begärt, commits, then requests the avbrott through the port and records avbrott kvitterat on acknowledgement; it requests again after 1 minute while unacknowledged and leaves young or ended reservations alone. The migration adds the avbrott begärt and kvitterat columns (`CancellationRequestedAt`, `CancellationAcknowledgedAt`), the utfall utgången (`Expired`) and an index for the query. Depends on TI02.
  - **Verify**: `tests/Presentkort.Tests/Deals/ReservationTimeoutTests.cs#CancellationRequestedAfterTimeoutAndAgainAfterFailure` – with a `FakeTimeProvider` past the reservationstid and a poller pass run on demand, one avbrott is requested and the annons stays reserverad until confirmation (another buyer's reservation is refused); a failing port call is retried after 1 minute; a reservation overdue at host start is handled within 1 minute; a reservation without a created betalning ends as utgången once its avbrott is confirmed; `tests/Presentkort.Tests/Deals/ReservationTimeoutTests.cs#OpenAndEndedReservationsAreLeftAlone` – scenario S08's three reservations get no avbrott and no change; `cmd: dotnet ef migrations has-pending-model-changes --project src/Presentkort.Deals --startup-project src/Presentkort.Web` – no pending changes, with the index on the deadline query visible in the migration.
  - **SATISFIES**: S02, S07, S08, SC02

- **TI04** A "Betalning kvarhållen" besked for a reservation with avbrott begärt creates the affär exactly as in story S05, including its mejl. Depends on TI03.
  - **Verify**: `tests/Presentkort.Tests/Deals/ReservationTimeoutTests.cs#SuccessBeforeCancellationGivesDeal` – Lyckas chosen, besked held back, reservationstid passed, avbrott requested: one affär in kod utlämnad, annons såld, kod lämnad ut, no "Avbrott bekräftat", one "betalningen hålls kvar" mejl each to buyer and seller.
  - **SATISFIES**: S03

- **TI05** Väntar på besked leads to Betalningen genomfördes inte Variant C when the reservation ended as utgången, with the reservationstid from the setting, and the simulator's refusal page leads back to it. Depends on TI03.
  - Follow story S05's Variants A and B of the same page.
  - ASSUMPTION: The wireframe's "15 minuter" is the configured reservationstid shown with story S03's duration formatter (largest whole unit), so a test with seconds shows "5 sekunder" – a fixed text from the user would drop the setting from the copy.
  - **Verify**: `tests/Presentkort.E2E/AbandonedPaymentTests.cs#PlatformCancelledFirst` – at 360 px, scenario S04's refusal, then Variant C after confirmation.
  - **SATISFIES**: S04

- **TI06** Simultaneous Lyckas and avbrott on the same betalning end exactly one way. Depends on TI04.
  - **Verify**: `tests/Presentkort.Tests/Simulators/PaymentCancellationTests.cs#SuccessAndCancellationAtOnce` – 20 betalningar on a real PostgreSQL with both calls started together; each ends held with an affär or avbruten with the reservation utgången and the annons aktiv, never both or neither.
  - **SATISFIES**: S05

- **TI07** The abandoned-betalning journey runs end to end at 360 px against the app on Kestrel with short reservationstid and poller interval, the besked travelling over the real webhook, nothing doubled. Depends on TI05.
  - **Verify**: `tests/Presentkort.E2E/AbandonedPaymentTests.cs#AbandonedPaymentMakesListingActiveAgain` – every Then clause of scenario S01, the reservation's utfall checked through its module's public function.
  - **SATISFIES**: S01


## Discovered Requirements

- **Poller API from story S02** – A module registers a deadline handler with `services.AddPollerHandler<THandler>()` (`Presentkort.Shared.Polling`); the handler implements `IPollerHandler.RunAsync(DateTimeOffset now, CancellationToken ct)`, receives the pass's now from the injected `TimeProvider` and claims each row in its own unit of work. Integration tests run a pass with `app.RunPollerPassAsync()` (`tests/Presentkort.Tests/TestHost/PaymentProviderSteps.cs`); `PresentkortApp` sets `Settings:PollerInterval` to one hour, so a test that needs passes in real time sets it itself, and the E2E host runs it every second. Rationale: the FIS was written before story S02 named the seam. Interpretation: use these names; the shared decision "Tidsgränser i en gemensam poller" is unchanged. Traced from: S02/TI01. Date: 2026-12-04.
- **Besked types in the skyddslager and simulator from story S02** – The webhook (`src/Presentkort.PaymentProvider/ProviderMessageWebhook.cs`) rejects a besked type it does not know with 400, so each new besked type is added both to its parser and to the simulator's `ProviderMessageType` with its wire name, display name and list category (`Payment`, `Payout`, `Refund` filter chips already exist). Deduplication on besked-id (`payment_provider_processed_message`) and the unit of work around the module call are in place. In integration tests the simulator's webhook calls go to the test server and can be failed or delayed through `PresentkortApp.Webhook`. Rationale: the FIS was written before story S02 chose to reject unknown types. Interpretation: extend the existing classes rather than add a second endpoint. Traced from: S02/TI04. Date: 2026-12-04.


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
