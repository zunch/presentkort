# Reklamationstid, bekräftelse och utbetalning

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S07

## Feature Overview and Goal

**Intent**: The seller only trusts the platform if the kvarhållen betalning reliably becomes an utbetalning once the buyer has had the reklamationstid to check the kod, and the buyer only trusts it if they are reminded before that time runs out; this story makes paths 1 and 2 through the affär happen.

**Expected Outcomes**:

- [OC01] A buyer who has checked the kod bekräftar during the reklamationstid, and utbetalning to the seller is begärd directly; after that the affär offers neither Bekräfta nor Reklamera.
- [OC02] When the reklamationstid går ut without reklamation or bekräftelse, utbetalning is begärd automatically within 1 minute, also after a restart, and never more than once per affär.
- [OC03] When the betalleverantör confirms the utbetalning, the affär becomes `utbetald`, the seller gets one mejl, and buyer and seller both see the end state.
- [OC04] The buyer gets exactly one påminnelse the påminnelsetid before the reklamationstid ends, unless the affär is already bekräftad, reklamerad or has utbetalning begärd.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr8-reklamationstid-bekräftelse-och-utbetalning` – the acceptance criteria this story delivers.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr9-påminnelse-före-reklamationstidens-slut` – the påminnelse criteria.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr13-notifieringar` – the "Påminnelsetiden nås" and "Utbetalning genomförd" rows of the event table; the kod is never in a mejl.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr14-testläge-simulatorer-och-inställningar` – the betalsimulator confirms an utbetalning afterwards and can send the same besked again.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the Reliability rows (each besked twice gives 0 double utbetalningar or mejl; deadlines within 1 minute, also after restart) bind this story.
- `docs/adrs/ADR-004-deadline-poller.md#decision` – deadline handlers in the shared poller, one transaction per row, conditional UPDATE or `FOR UPDATE SKIP LOCKED`, an index per deadline column.
- `docs/adrs/ADR-008-no-outbox-in-mvp.md#decision` – the påminnelse's inkorg row and the affär's flag in one transaction; other mejl after commit with a deduplication key.
- `docs/adrs/ADR-006-payment-simulator-webhook.md#decision` – the utbetalning request queues a besked that the poller posts to the webhook.
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `affar.html` (Bekräfta offered and its hiding rule), `bekrafta-dialog.html`, `affar-avslutad.html` (the Utbetalning begärd status with both texts, the Utbetald variant, the kod and the Händelser timeline; the Återbetald and Reklamation avslagen variants are story S08's), `min-annons-sald.html` (the Såld main variant with its timeline and the Utbetald variant), and the Utbetalning row type and filter in `betalsimulator-besked.html`. Mejl subjects and texts follow the Påminnelse and Utbetalning har skett rows of `inkorg.html`.
- `docs/DECISIONS.md#still-current` – timestamps in UTC, shown in Swedish time.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` `sharedDecisions` "Betalleverantörens skyddslager och besked" (Affär's port, the idempotency key affär + rörelse, the poller's retry) and "Tidsgränser i en gemensam poller" (the clock seam).


## Acceptance Scenarios

- **S01 [OC01,OC03] [runtime] Köparen bekräftar och säljaren får betalt (path 2, end to end)**
  - **Given** Karl's affär for Sara's annons (Stadens Bokhandel, saldo 500 kr, pris 420 kr) is in `kod utlämnad` with the reklamationstid running, the app runs on a real PostgreSQL with the poller and the betalsimulator, and the browser is 360 px wide
  - **When** Karl opens the affär, chooses Koden fungerar – bekräfta, checks "Jag har kontrollerat koden och saldot hos handlaren" and chooses Bekräfta
  - **Then** the affär shows Utbetalning begärd with "Du har bekräftat koden" and no Bekräfta or Reklamera; the betalsimulator's besked list shows one Utbetalning genomförd besked for the affär; once the poller has posted it to the webhook, Karl's affär and Sara's annons show Utbetald, and Sara's Inkorg has one "Utbetalning har skett" mejl saying 420 kr has been paid to her mottagarkonto, linking to the annons and without the kod

- **S02 [OC01] Bekräfta kräver ikryssad ruta och kan avbrytas**
  - **Given** Karl's affär in `kod utlämnad` with the reklamationstid running
  - **When** Karl opens the Bekräfta dialog and chooses Bekräfta without checking the box, and then chooses Avbryt
  - **Then** nothing is bekräftat, no utbetalning is begärd, and the affär still offers Bekräfta

- **S03 [OC02] [runtime] Reklamationstiden går ut och utbetalning begärs (path 1)**
  - **Given** an affär in `kod utlämnad`, neither bekräftad nor reklamerad, whose stored reklamationstidens slut has passed, once while the app runs and once while it was stopped
  - **When** the poller runs, and in the second case the app starts again
  - **Then** within 1 minute of the end, or of the start, utbetalning of the full price to the seller's mottagarkonto is begärd once, the affär shows Utbetalning begärd with "Reklamationstiden har gått ut" and no Bekräfta or Reklamera, and the betalsimulator's confirmation makes it `utbetald` as in scenario S06

- **S04 [OC01,OC02] Bekräftelse efter den sparade reklamationstidens slut**
  - **Given** an affär whose stored reklamationstidens slut has passed but where the poller has not yet begärt utbetalning, and Karl still has the affär page with Bekräfta open
  - **When** Karl bekräftar
  - **Then** no bekräftelse is stored, utbetalning is begärd once as after an utgången reklamationstid, and the affär shows "Reklamationstiden har gått ut"

- **S05 [OC02] Bekräftelse och utgång samtidigt ger en enda utbetalning**
  - **Given** an affär whose reklamationstid ends now
  - **When** Karl's bekräftelse and the poller's expiry handling run concurrently, repeated many times, and with two poller instances running at once
  - **Then** every affär has exactly one utbetalning begärd and the betalsimulator holds exactly one utbetalning request for it

- **S06 [OC03] Bekräftad utbetalning, och samma besked två gånger**
  - **Given** an affär with utbetalning begärd and its Utbetalning genomförd besked queued in the betalsimulator
  - **When** the poller delivers the besked, and the tester then chooses Skicka igen on it
  - **Then** the affär is `utbetald` with the time of the utbetalning, the seller has exactly one "Utbetalning har skett" mejl, and the second delivery changes nothing

- **S07 [OC01] Ingen bekräftelse eller reklamation efter begärd utbetalning**
  - **Given** an affär with utbetalning begärd or `utbetald`
  - **When** the buyer opens it, and a stale form posts Bekräfta for it
  - **Then** the page shows the kod, the affär's uppgifter and the Händelser timeline with dates and no action buttons, and the stale bekräftelse is refused without a second utbetalning request

- **S08 [OC04] Påminnelsen skickas en gång**
  - **Given** a reklamationstid of 10 minutes, a påminnelsetid of 2 minutes, and an affär in `kod utlämnad` whose kod was utlämnad at 14:20
  - **When** the poller runs at and after 14:28, also with two poller instances at once
  - **Then** Karl's Inkorg has exactly one mejl "Påminnelse: reklamationstiden går ut" with the end date and time 14:30 in Swedish time, saying to check the kod at the handlare, linking to the affär and without the kod, and the affär records that the påminnelse has been sent

- **S09 [OC04] Ingen påminnelse efter bekräftelse eller utgång**
  - **Given** one affär that Karl bekräftade before the påminnelsetid, and one whose reklamationstid had already gone out while the app was stopped
  - **When** the poller runs past their påminnelsetid
  - **Then** neither buyer gets a påminnelse

- **S10 [OC03] Säljaren ser affärens tillstånd på sin sålda annons**
  - **Given** Sara's såld annons whose affär is first in `kod utlämnad`, then has utbetalning begärd, then is `utbetald`
  - **When** Sara opens her annons at each step
  - **Then** she sees Kod utlämnad with "Reklamationstiden går ut" and its date and time, then that the utbetalning is on its way, then Utbetald with "420 kr har betalats ut till ditt mottagarkonto" and the date, each with the timeline Såld · Reklamationstid · Utbetalning marking the current step, and never the buyer's identity

- **S11 [OC01] Bara köparen kan bekräfta**
  - **Given** Karl's affär in `kod utlämnad`
  - **When** Sara (the seller), another logged-in konto, and the plattformsägare each post a bekräftelse for it
  - **Then** each is refused, nothing is bekräftat and no utbetalning is begärd


## Structural Criteria

- **SC01** The affär's deadline columns that the poller queries (reklamationstidens slut, and the påminnelse's due time) are indexed, the schema change comes only from Affär's EF Core migration with no pending model changes, and the architecture test still passes with Affär reaching the betalsimulator only through its betalleverantör port (story S05), which the skyddslager implements, never referencing the skyddslager project, and Notifieringar only through its public function.


## Scope & Boundaries

### Work Areas
- Affär module: bekräftelse, utbetalning begärd (the recorded request) and kvitterad and genomförd, påminnelse flag, their migration, the port's utbetalning operation, the expiry, påminnelse and utbetalning-retry handlers registered in the poller.
- Betalleverantör skyddslager: its implementation of the port's utbetalning request and the translation of the Utbetalning genomförd besked.
- Betalsimulator module: accepting an utbetalning request deduplicated on affär + utbetalning and queueing its Utbetalning genomförd besked, shown with type Utbetalning in the besked list.
- Notifieringar: the påminnelse written in the caller's transaction and the Utbetalning har skett mejl.
- Web pages: the affär page (Bekräfta dialog, Utbetalning begärd and Utbetald states, Händelser timeline), the seller's såld annons, and the state shown in Mina köp.
- Test projects: integration tests and the Playwright journey for scenario S01.

### What We're NOT Doing
- Reklamera, reklamation öppen, reklamationsbeslut, återbetalning and the Återbetald and Reklamation avslagen variants – story S08, which also guards the race between a reklamation and the expiry and between a reklamation and a bekräftelse; this story's conditions must leave room for its reklamation flag.
- A failed or refused utbetalning at the betalleverantör – revisited before the live theme (`docs/specs/mvp-tryggt-kop-och-salj/prd.md#open-questions`); the simulator always confirms.
- Avgift on the utbetalning – applies from the live theme (`docs/UBIQUITOUS_LANGUAGE.md`); the full price is paid out.
- Changes to the reservation, payment or avbrott flows – stories S05 and S06.
- A mejl to the buyer when utbetalning is begärd or when the reklamationstid has gone out – FR13's table has no such row.
- A countdown or live refresh on the affär page – the state updates when the page loads (`min-annons-sald.html`'s note).


## Architecture Decision

**Approach**: Affär records bekräftelse and utbetalning begärd with one conditional UPDATE on the affär row (`kod utlämnad`, no reklamation, no utbetalning begärd, now from the injected `TimeProvider` passed to the query), so bekräfta, expiry and påminnelse are each decided by whichever change commits first; that recorded utbetalning begärd is the request. After commit Affär calls its betalleverantör port (story S05), which the skyddslager implements, with the idempotency key affär + utbetalning; the simulator dedups on the key and only queues an Utbetalning genomförd besked in its own table, and Affär records the acknowledgement. A poller handler retries every utbetalning begärd not yet acknowledged, and the shared webhook path from story S02 carries the confirmation back. Utbetalning begärd is a timestamp on the affär and its cause (bekräftad or utgången; in code `Confirmed` or `Expired`), not a new tillstånd: the tillstånd stays `kod utlämnad` (`CodeHandedOut`) until `utbetald` (`PaidOut`) (`docs/DOMAIN-MAP.md`).
**Why this over the floor**: The floor, leaving expiry and payout to a manual action, is ruled out by FR8 ("När reklamationstiden går ut … ska plattformen begära utbetalning") and the Reliability row's 1-minute deadline; calling the betalleverantör inside the transaction is ruled out because a real betalleverantör is never inside the platform's transaction and Affär never references the skyddslager (plan shared decision), so the request recorded in the transaction, the poller's retry and the simulator's deduplication on affär + utbetalning keep it from being lost or doubled on a crash or a concurrent bekräftelse, as the Reliability row requires.

ASSUMPTION: Utbetalning begärd is a timestamp plus cause on the affär rather than a tillstånd – a decision to model it as its own tillstånd changes Affär's state machine and the Domain Map.
ASSUMPTION: The simulator confirms every utbetalning automatically through its queue with no tester choice of outcome – a request to simulate a failed utbetalning adds an outcome and a recovery path the PRD has not specified.


## Constraints & Gotchas

- **Constraint**: Scenarios S03, S05, S08 and S09 depend on time passing – Workaround: Affär and its handlers read now from the injected `TimeProvider` (registered by story S01's host) and pass it as a parameter to every deadline and race query, never `now()` or `CURRENT_TIMESTAMP` in SQL; integration tests advance a `FakeTimeProvider` and run a poller pass on demand through story S02's test-only trigger.
- **Constraint**: The påminnelse must be written in the poller's transaction (ADR-008), while story S04's Notifieringar function is called after commit – Workaround: the påminnelse calls Notifieringar's public function inside the poller handler's unit of work, so the inkorg row and the affär's flag commit together. ASSUMPTION: story S04's function enlists in the ambient unit of work – if it opens its own transaction, add a public overload that takes the caller's unit of work.
- **Constraint**: The utbetalning goes to the seller's mottagarkonto, owned by Konton (plan shared decision "Mottagarkonto i Konton") – ASSUMPTION: Konton's public functions from story S02 return the betalleverantör's reference for a konto's öppnat mottagarkonto – if not, add that read-only public query to Konton.
- **Constraint**: Times are stored in UTC and shown in Swedish time, including the end in the påminnelse mejl (`docs/DECISIONS.md#still-current`).


## Implementation Plan

### Implementation Tasks

- **TI01** Affär's migration adds bekräftelse time, utbetalning begärd time and cause, utbetalning kvitterad time, utbetalning genomförd time and the påminnelse-skickad flag, with indexes for the poller's deadline queries.
  - **Verify**: `cmd: dotnet ef migrations has-pending-model-changes --project src/Presentkort.Deals --startup-project src/Presentkort.Web` – no pending changes; `tests/Presentkort.Tests/Architecture/ModuleBoundaryTests.cs#ModulesDependOnlyOnEachOthersPublicFunctions` – passes after this story's changes; `tests/Presentkort.Tests/Persistence/MigrationTests.cs#DealDeadlinesAreIndexed` – on an empty database migrated at startup, PostgreSQL's catalog lists an index covering each deadline column the poller queries.
  - **SATISFIES**: SC01

- **TI02** After the commit that records utbetalning begärd, Affär requests utbetalning of the full price to the seller's mottagarkonto through its betalleverantör port with the idempotency key affär + utbetalning and records the acknowledgement; a handler registered in the poller retries every unacknowledged request; the betalsimulator queues one Utbetalning genomförd besked per key, listed with type Utbetalning; the skyddslager turns the delivered besked into `utbetald` once per besked-id, and the seller gets one Utbetalning har skett mejl after commit. Depends on TI01.
  - Follow the besked handling and deduplication story S02 built for Mottagarkonto öppnat, and story S05's port call and retry for creating a betalning.
  - **Verify**: `tests/Presentkort.Tests/Deals/PayoutTests.cs#ConfirmedPayoutGivesPaidOutAndOneEmail` – over the real webhook, delivering the besked twice leaves one `utbetald` affär with its time, one seller mejl with the price, handlare and annons link and no kod; `tests/Presentkort.Tests/Deals/PayoutTests.cs#UnacknowledgedRequestIsRetriedWithoutDuplication` – a port call failing after commit leaves the request unacknowledged, a poller pass run on demand sends it again, and a request sent twice with one key gives one utbetalning request in the simulator.
  - **SATISFIES**: S05, S06

- **TI03** Affär's bekräfta function accepts only the affär's buyer, records bekräftelse and utbetalning begärd in one conditional change while the affär is in `kod utlämnad`, before its stored end and without reklamation or utbetalning begärd; after the stored end it applies the expiry instead, and otherwise it refuses without side effects. Depends on TI02.
  - ASSUMPTION: A bekräftelse received after the stored end begärs utbetalning itself as an utgången reklamationstid, rather than waiting for the poller – leaving it to the poller would only delay the same outcome by up to 1 minute.
  - **Verify**: `tests/Presentkort.Tests/Deals/ConfirmationTests.cs#ConfirmationBeforeAfterAndWithoutRight` – scenarios S04, S07's stale post and S11 each leave the stated bekräftelse, cause and exactly one or zero utbetalning requests.
  - **SATISFIES**: S04, S07, S11

- **TI04** The expiry handler registered in the poller begär utbetalning for each affär past its stored end without reklamation, bekräftelse or utbetalning begärd, one affär per transaction, using the same conditional change as TI03. Depends on TI03.
  - **Verify**: `tests/Presentkort.Tests/Deals/ComplaintPeriodExpiryTests.cs#PayoutRequestedWithinOneMinuteAlsoAfterRestart` – scenario S03 with a fake clock, including a host started after the end; `tests/Presentkort.Tests/Deals/ComplaintPeriodExpiryTests.cs#ConfirmationAndExpiryAtOnceGiveOnePayout` – scenario S05 run concurrently many times against PostgreSQL with two poller instances.
  - **SATISFIES**: S03, S05

- **TI05** The påminnelse handler registered in the poller writes the påminnelse mejl and sets the affär's flag in one transaction for each affär in `kod utlämnad` whose påminnelse time has come, before its stored end, with no bekräftelse, reklamation, utbetalning begärd or earlier påminnelse. Depends on TI01.
  - ASSUMPTION: No påminnelse is sent once the stored end has passed, such as after a restart – a request to remind even then contradicts its purpose of warning before the end.
  - **Verify**: `tests/Presentkort.Tests/Deals/ReminderTests.cs#OneReminderAtReminderLeadTime` – scenario S08's mejl subject, Swedish end time, link and no kod, exactly once with two poller instances; `tests/Presentkort.Tests/Deals/ReminderTests.cs#NoReminderAfterConfirmationOrExpiry` – scenario S09.
  - **SATISFIES**: S08, S09

- **TI06** The affär page offers Bekräfta through the dialog of `bekrafta-dialog.html`, which confirms only with the box checked, and shows the Utbetalning begärd status with the cause's text and the Utbetald variant, with the kod, uppgifter and dated Händelser timeline of `affar-avslutad.html` and no action buttons. Depends on TI03.
  - ASSUMPTION: The server also refuses a Bekräfta post without the box checked, so the rule holds under static SSR without script – a request for client-side-only enforcement drops that check.
  - **Verify**: `tests/Presentkort.E2E/DealTests.cs#ConfirmRequiresCheckedBoxAndCanBeCancelled` – scenario S02 at 360 px; `tests/Presentkort.E2E/DealTests.cs#ClosedDealShowsCodeAndNoActions` – scenario S07's page for both causes and `utbetald`.
  - **SATISFIES**: S02, S07

- **TI07** The seller's såld annons and the buyer's Mina köp show the affär's current state: kod utlämnad with the end, utbetalning begärd, and utbetald with amount and date, per `min-annons-sald.html`. Depends on TI02.
  - **Verify**: `tests/Presentkort.E2E/MyListingTests.cs#SoldListingShowsDealState` – scenario S10's three steps, the timeline's current step, and no buyer identity.
  - **SATISFIES**: S10

- **TI08** The Playwright suite runs path 2 end to end at 360 px on Kestrel with a Testcontainers PostgreSQL, the real poller and the real webhook, with nothing doubled. Depends on TI06, TI07.
  - **Verify**: `tests/Presentkort.E2E/DealTests.cs#BuyerConfirmsAndSellerGetsPaid` – every Then clause of scenario S01, waiting for the poller rather than calling the webhook directly.
  - **SATISFIES**: S01


## Discovered Requirements

- **Poller API from story S02** – A module registers a deadline handler with `services.AddPollerHandler<THandler>()` (`Presentkort.Shared.Polling`); the handler implements `IPollerHandler.RunAsync(DateTimeOffset now, CancellationToken ct)`, receives the pass's now from the injected `TimeProvider` and claims each row in its own unit of work. Integration tests run a pass with `app.RunPollerPassAsync()` (`tests/Presentkort.Tests/TestHost/PaymentProviderSteps.cs`); `PresentkortApp` sets `Settings:PollerInterval` to one hour, so a test that needs passes in real time sets it itself, and the E2E host runs it every second. Rationale: the FIS was written before story S02 named the seam. Interpretation: use these names; the shared decision "Tidsgränser i en gemensam poller" is unchanged. Traced from: S02/TI01. Date: 2026-12-04.
- **Besked types in the skyddslager and simulator from story S02** – The webhook (`src/Presentkort.PaymentProvider/ProviderMessageWebhook.cs`) rejects a besked type it does not know with 400, so each new besked type is added both to its parser and to the simulator's `ProviderMessageType` with its wire name, display name and list category (`Payment`, `Payout`, `Refund` filter chips already exist). Deduplication on besked-id (`payment_provider_processed_message`) and the unit of work around the module call are in place. In integration tests the simulator's webhook calls go to the test server and can be failed or delayed through `PresentkortApp.Webhook`. Rationale: the FIS was written before story S02 chose to reject unknown types. Interpretation: extend the existing classes rather than add a second endpoint. Traced from: S02/TI04. Date: 2026-12-04.


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
