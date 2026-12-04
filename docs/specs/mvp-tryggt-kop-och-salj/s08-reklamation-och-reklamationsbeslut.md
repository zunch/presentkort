# Reklamation och reklamationsbeslut

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S08

## Feature Overview and Goal

**Intent**: A buyer whose kod or saldo does not hold up must be able to get the full price back, and the platform must never pay the seller while a reklamation is open, so that paths 3 and 4 of the affär (the PRD's Success Metrics) can be walked through and the trust model holds when the kod fails.

**Expected Outcomes**:

- [OC01] During the reklamationstid the buyer reklamerar with a fritext; the reklamationstid stops, the affär is in `reklamation öppen`, and the seller is told.
- [OC02] A reklamation and the reklamationstid's expiry, or a bekräftelse, never both apply: whichever is saved first decides, and a reklamation received after the stored end is refused.
- [OC03] The plattformsägare sees the open reklamationer oldest first with the affär's uppgifter, kod, fritext and parterna, and decides once: `godkänd` ends with återbetalning of the full price (affär `återbetald`), `avslagen` with utbetalning (affär `utbetald`).
- [OC04] Both parties are told the reklamationsbeslut, the buyer is told when the återbetalning is genomförd, and a repeated besked from the betalleverantör changes nothing and sends no second mejl.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr10-reklamation-och-reklamationsbeslut` – the acceptance criteria this story delivers.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr13-notifieringar` – the rows Reklamation öppnad, Reklamationsbeslut fattat and Återbetalning genomförd; the kod never in a mejl.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr14-testläge-simulatorer-och-inställningar` – the betalsimulator confirms an återbetalning afterwards and can send the same besked again.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#edge-cases` – the rows "Köparen reklamerar i samma ögonblick som reklamationstiden går ut" and "Köparen bekräftar och reklamerar nästan samtidigt".
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the Consistency row (reklamation and expiry never both apply), the Reliability idempotency row, and the Security rows on the kod and personnummer.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#data-requirements` – the Affär's reklamation (fritext, tidpunkt), reklamationsbeslut (utfall, tidpunkt) and återbetalning (begärd, genomförd), which the Success Metrics query reads.
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `reklamera.html` (standard and the three error variants), `affar-reklamation-oppen.html`, `affar-avslutad.html` (variants Återbetald and Reklamation avslagen, and Utbetald with the reklamation in the tidslinje), `reklamationer.html` (variants A and B, mobile rows and desktop table), `reklamation.html` without the Spärra säljaren action (story S09), `reklamationsbeslut-dialog.html` (both variants), the Reklamationer row of `plattformsagare.html`, the Reklamation öppen variant of `min-annons-sald.html`, and the Reklamation öppen row of `mina-kop.html`.
- `docs/adrs/ADR-004-deadline-poller.md#decision` – the conditional UPDATE that lets the expiry and a reklamation race safely.
- `docs/adrs/ADR-006-payment-simulator-webhook.md#decision` – the återbetalning confirmation is a queued besked delivered to the webhook.
- `docs/adrs/ADR-008-no-outbox-in-mvp.md#decision` – mejl after commit, deduplicated on affär + händelsetyp.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` `sharedDecisions` "Betalleverantörens skyddslager och besked" (Affär's port, the idempotency key affär + rörelse, the poller's retry) and "Tidsgränser i en gemensam poller" (the clock seam).


## Acceptance Scenarios

- **S01 [OC01,OC03,OC04] [runtime] Godkänd reklamation ger återbetalning (väg 3)**
  - **Given** an affär in `kod utlämnad` where Karl Köpare bought Sara Säljare's annons for Stadens Bokhandel, saldo 500 kr, pris 420 kr, with the reklamationstid still running, the app on a real PostgreSQL with the poller running, and a 360 px browser
  - **When** Karl opens the affär, chooses Reklamera, writes "Koden fungerar inte i kassan." and chooses Skicka reklamation; then the plattformsägare opens Reklamationer, opens that reklamation, chooses Godkänn – återbetala hela priset and confirms Godkänn
  - **Then** Karl's affär first shows Reklamation öppen with his fritext and no Bekräfta or Reklamera, Sara's Inkorg gets a Reklamation öppnad mejl; after the decision the plattformsägare is back on Reklamationer without it, both Inkorgar get a mejl with the beslut `godkänd`, the betalsimulator's besked list shows an Återbetalning genomförd besked for the affär, the affär becomes `återbetald` showing "Reklamationen godkändes. 420 kr har betalats tillbaka" with the date, Karl gets an Återbetalning har skett mejl, and no utbetalning is ever begärd for the affär

- **S02 [OC03,OC04] Avslagen reklamation ger utbetalning (väg 4)**
  - **Given** an affär in `reklamation öppen` for pris 420 kr
  - **When** the plattformsägare chooses Avslå – betala ut till säljaren and confirms Avslå
  - **Then** both parties get a mejl with the beslut `avslagen`, the affär shows Reklamation avslagen with "Säljaren får betalt", utbetalning of 420 kr is begärd as story S07 begär it, and when the betalsimulator's confirmation arrives the affär becomes `utbetald` with the reklamation and beslut in its tidslinje and Sara gets story S07's Utbetalning har skett mejl; no återbetalning is ever begärd

- **S03 [OC01] Reklamationen stoppar reklamationstiden**
  - **Given** an affär where Karl reklamerade before the stored reklamationstidens slut, and no reklamationsbeslut has been made
  - **When** the stored reklamationstidens slut and its påminnelsetid pass with the poller running
  - **Then** no utbetalning is begärd, no påminnelse is sent, the affär stays in `reklamation öppen`; Karl's affär shows "Reklamationstiden är stoppad" with the reklamation's tidpunkt and fritext, Mina köp shows it as Reklamation öppen, and Sara's sold annons shows Reklamation öppen with "Köparen har reklamerat. Plattformsägaren beslutar."

- **S04 [OC01] Tom eller för lång fritext nekas**
  - **Given** Karl on Reklamera for an affär in `kod utlämnad` within the reklamationstid
  - **When** he sends an empty text, then only blanksteg, then 2001 characters, and finally exactly 2000 characters
  - **Then** the first two show "Skriv vad som inte stämmer.", the third shows "Högst 2000 tecken." with his text kept, none of the three changes the affär or sends a mejl, and the 2000-character text is accepted as the reklamation

- **S05 [OC02] Reklamation efter reklamationstidens slut nekas**
  - **Given** an affär in `kod utlämnad` whose stored reklamationstidens slut has passed but where the poller has not yet begärt utbetalning
  - **When** Karl sends a valid reklamation
  - **Then** Reklamera shows "Reklamationstiden har gått ut, så reklamationen kunde inte tas emot." with Visa affären and no form, no reklamation is stored and no Reklamation öppnad mejl is sent, and in the same change the affär goes on as after an expired reklamationstid, with utbetalning begärd exactly once even when the poller then runs

- **S06 [OC02] [runtime] Reklamation och utgång samtidigt – bara en gäller**
  - **Given** many affärer in `kod utlämnad` on a real PostgreSQL, each with its reklamationstidens slut at the moment of the test
  - **When** for each affär a reklamation and the poller's expiry handling run concurrently
  - **Then** each affär ends with exactly one of: reklamation öppen with no utbetalning begärd, or utbetalning begärd with no reklamation stored; no affär has both, and a reklamation stored has a tidpunkt before the stored end

- **S07 [OC02] Bekräftelse och reklamation nästan samtidigt – det som sparas först gäller**
  - **Given** an affär in `kod utlämnad` within the reklamationstid
  - **When** Karl's bekräftelse (story S07) and his reklamation are sent concurrently, repeated over many affärer
  - **Then** each affär is either bekräftad with utbetalning begärd and no reklamation, or in `reklamation öppen` with no bekräftelse and no utbetalning; the losing action is refused and Karl sees the affär's actual state

- **S08 [OC01] Bara köparen kan reklamera, och bara medan det går**
  - **Given** an affär in `kod utlämnad` within the reklamationstid, and separately an affär where utbetalning is begärd after a bekräftelse and one already in `reklamation öppen`
  - **When** Sara (the seller) or a third logged-in konto submits a reklamation for the first affär, and Karl submits one for each of the other two
  - **Then** the seller and the third konto are refused as for opening the affär (story S05), Karl is refused on the other two with the affär showing its actual state, and nothing changes on any affär

- **S09 [OC03] Plattformsägaren ser öppna reklamationer, äldsta först**
  - **Given** three affärer reklamerade at 2026-12-05 09:12, 2026-12-06 14:30 and 2026-12-08 18:45, and one more whose reklamation already has a beslut
  - **When** the plattformsägare opens Plattformsägare and then Reklamationer, at 360 px and above 768 px
  - **Then** Plattformsägare shows Reklamationer with "3 öppna"; the list shows exactly the three open ones oldest first with reklamerad tidpunkt, handlare, pris and the fritext's first line cut with "…", as rows at 360 px and as a table above 768 px; with no open reklamation Plattformsägare shows "Inga öppna" and the list shows "Inga öppna reklamationer"

- **S10 [OC03] Reklamationen visar affären, koden, fritexten och parterna – bara för plattformsägaren**
  - **Given** an open reklamation on Sara's annons bought by Karl
  - **When** the plattformsägare opens it, and Karl, Sara and a konto without the plattformsägarroll each request the same page and its decision action
  - **Then** the plattformsägare sees handlare, saldo, pris, giltighetsdatum, the kod, kod utlämnad and reklamerad tidpunkter, the full fritext, and both parties' namn, personnummer and e-postadress, with Godkänn and Avslå; every other konto is refused and a logged-out visitor is sent to Logga in

- **S11 [OC03] Beslutet är slutligt**
  - **Given** an open reklamation opened by the plattformsägare in two browser tabs
  - **When** the first tab confirms Godkänn and then the second confirms Avslå
  - **Then** the second is refused with a message that the reklamation is already decided, the affär keeps the beslut `godkänd` with one återbetalning begärd and no utbetalning, and no second beslut mejl is sent

- **S12 [OC04] Samma besked om återbetalning två gånger**
  - **Given** an affär with beslut `godkänd` whose Återbetalning genomförd besked has been delivered once
  - **When** the tester chooses Skicka igen on that besked in the betalsimulator, and the webhook receives it again
  - **Then** the affär stays `återbetald` with its first genomförd tidpunkt, and Karl's Inkorg holds one Återbetalning har skett mejl


## Structural Criteria

- **SC01** No mejl this story sends (Reklamation öppnad, Reklamationsbeslut fattat, Återbetalning genomförd) and no log line it writes contains the kod, under story S04's kod guard.
- **SC02** Affär begär återbetalning only through its betalleverantör port (story S05), which the skyddslager implements, never referencing the skyddslager project, and the architecture test (story S01) passes with the new betalsimulator besked type and skyddslager handler.


## Scope & Boundaries

### Work Areas
- Affär: reklamation, reklamationsbeslut and återbetalning on the affär aggregate, its migration, and the public functions for reklamera, list and read open reklamationer, and besluta.
- Affär pages: Reklamera; the affär page's Reklamation öppen and end states for godkänd, avslagen and återbetald; the Reklamation öppen label on Mina köp and on the seller's sold annons.
- Plattformsägare pages: the Reklamationer row on the plattformsägare startsida, Reklamationer, Reklamation and the reklamationsbeslut dialog.
- Affär's betalleverantör port: the återbetalning request with its key affär + återbetalning, and its retry in the poller.
- Betalleverantör's skyddslager and the betalsimulator: the port's återbetalning implementation, the simulator's deduplication on the key, the queued Återbetalning genomförd besked, its type in the besked list, and its idempotent handling.
- Notifieringar calls for the three FR13 events above.
- Test suites: integration tests in `tests/Presentkort.Tests/Deals/`, Playwright tests in `tests/Presentkort.E2E/`.

### What We're NOT Doing
- Spärra säljaren on the reklamation page – story S09 adds it.
- A response step for the seller, partial återbetalning, or changing a beslut – the PRD's Out of Scope and FR10 rule them out.
- A failed återbetalning or utbetalning at the betalleverantör – the PRD leaves it for the live theme (Open Questions).
- A list of decided reklamationer or a search – FR10 asks only for the open ones; numbers come from queries against the data.
- Avgift – the full price is paid out in the MVP.
- The bekräftelse, the expiry, the påminnelse and the utbetalning confirmation themselves – story S07 builds them; this story only gates them on the reklamation and reuses them.


## Architecture Decision

**Approach**: The reklamation is a state transition on story S05's and story S07's affär aggregate in the Affär module, taken with one conditional UPDATE on the affär row whose condition is "in `kod utlämnad`, no bekräftelse, no utbetalning begärd, and now before the stored reklamationstidens slut" – the complement of the condition story S07's expiry and bekräftelse take – so the database row decides which one applies. A refused late reklamation runs story S07's expiry transition in the same transaction. The "now" in that condition comes from story S02's injected `TimeProvider`, passed to the query. The beslut is a conditional UPDATE from `reklamation öppen` that stores the utfall and, in the same transaction, records återbetalning begärd (godkänd) or story S07's utbetalning begärd (avslagen) as the request; after commit Affär calls its betalleverantör port (story S05), which the skyddslager implements, with the idempotency key affär + återbetalning (or story S07's affär + utbetalning), and the poller retries a request not yet acknowledged. The betalsimulator dedups on the key and confirms an återbetalning with a queued besked, which the skyddslager deduplicates on besked-id and turns into `återbetald`.
**Why this over the floor**: The floor, extending the affär with a reklamation flag checked in application code before saving, is ruled out by the NFR Consistency row ("0 affärer med både begärd utbetalning och öppen reklamation, i test där de sker samtidigt") and FR10's "reklamationen och utgången avgörs i samma ändring".

ASSUMPTION: A refused late reklamation applies the expiry in the same transaction (utbetalning begärd at once) rather than leaving it to the next poll, matching `reklamera.html`'s "affären är avslutad med utbetalning till säljaren" and FR8's late bekräftelse – leaving it to the poller would only delay the utbetalning by at most one poll.


## Constraints & Gotchas

- **Constraint**: Scenarios S03, S05 and S06 need the reklamationstidens slut in the past or at the moment of the test – Workaround: control time through story S02's clock seam, which story S07's expiry and påminnelse use: the injected `TimeProvider` passed to every deadline and race query (never `now()` or `CURRENT_TIMESTAMP` in SQL), a `FakeTimeProvider` in tests, and a poller pass run on demand, never sleeping.
- **Constraint**: The race tests (scenarios S06 and S07) prove nothing against an in-memory provider or with serialized calls – Workaround: run them against the Testcontainers PostgreSQL, each action in its own scope and transaction, started together with `Task.WhenAll` over many affärer.
- **Constraint**: The beslut post and the Reklamera post are form posts on static SSR pages (ADR-002); the 0 / 2000 counter updates while typing – Workaround: a small script for the counter only, with the server's validation authoritative so the page works without it.
- **Constraint**: Mejl go out after commit (ADR-008) – a beslut must not call Notifieringar inside its transaction, and a refused or no-op request (scenarios S08, S11, S12) sends nothing.


## Implementation Plan

### Implementation Tasks

- **TI01** Affär accepts a reklamation with a valid fritext only for the köpare, only in `kod utlämnad` before the stored reklamationstidens slut and with no bekräftelse or utbetalning begärd, storing fritext and tidpunkt and moving to `reklamation öppen`; story S07's expiry, bekräftelse and påminnelse no longer act on it; a late reklamation is refused and story S07's expiry transition runs in the same transaction.
  - ASSUMPTION: The fritext is trimmed of surrounding whitespace and counted in characters as .NET `string.Length` counts them, so 2000 is accepted and 2001 refused – a requirement to count grapheme clusters changes one validator.
  - **Verify**: `tests/Presentkort.Tests/Deals/ComplaintTests.cs#ComplaintStopsComplaintPeriod` – scenario S03's no utbetalning and no påminnelse after the stored end and påminnelsetid pass, with reklamation fritext and tidpunkt stored; `tests/Presentkort.Tests/Deals/ComplaintTests.cs#InvalidFreeTextIsRefused` – scenario S04's four inputs and no change or mejl for the refused ones; `tests/Presentkort.Tests/Deals/ComplaintTests.cs#LateComplaintIsRefusedAndExpiryApplies` – scenario S05, utbetalning begärd once after a following poll; `tests/Presentkort.Tests/Deals/ComplaintTests.cs#OnlyBuyerAndOnlyWhileAllowed` – scenario S08's refusals at the public function.
  - **SATISFIES**: S03, S04, S05, S08

- **TI02** The reklamation and story S07's expiry and bekräftelse exclude each other under concurrency on a real PostgreSQL. Depends on TI01.
  - **Verify**: `tests/Presentkort.Tests/Deals/ComplaintConcurrencyTests.cs#ComplaintAndExpiryOnlyOneApplies` – scenario S06 over at least 50 affärer, asserting no affär has both a reklamation and utbetalning begärd; `tests/Presentkort.Tests/Deals/ComplaintConcurrencyTests.cs#ConfirmationAndComplaintFirstSavedWins` – scenario S07 over at least 50 affärer, exactly one outcome each.
  - **SATISFIES**: S06, S07

- **TI03** The buyer reaches Reklamera from the affär, sees its three error variants, and after a reklamation sees the affär's Reklamation öppen state; Mina köp and the seller's sold annons show Reklamation öppen; the seller gets the Reklamation öppnad mejl after commit. Depends on TI01.
  - **Verify**: `tests/Presentkort.E2E/ComplaintTests.cs#ComplainShowsErrorsAndComplaintOpen` – at 360 px, scenario S04's messages and kept text, scenario S05's late message with Visa affären, and scenario S03's buyer, Mina köp and seller views; `tests/Presentkort.Tests/Deals/ComplaintTests.cs#ComplaintOpenedEmailsSeller` – one mejl to the seller with a link to the affär and no kod, none for a refused reklamation.
  - **SATISFIES**: S03, S04, S05, SC01

- **TI04** The plattformsägare startsida shows the open reklamationer count, Reklamationer lists the open ones oldest first with its empty state, and Reklamation shows scenario S10's details behind the plattformsägare policy (story S01). Depends on TI01.
  - ASSUMPTION: FR10's "med affärens uppgifter, kod och fritext" is met by the list plus the Reklamation page, which carries the kod, as the wireframes split them – a requirement to show the kod in the list adds one column.
  - **Verify**: `tests/Presentkort.E2E/ComplaintListTests.cs#OpenComplaintsOldestFirst` – scenario S09 at 360 px and 1280 px including both empty texts; `tests/Presentkort.Tests/Deals/ComplaintAccessTests.cs#OnlyPlatformOwnerSeesComplaint` – scenario S10's refusals for the buyer, the seller, a third konto and a logged-out visitor, on the page and on the decision post.
  - **SATISFIES**: S09, S10

- **TI05** A reklamationsbeslut is taken once from `reklamation öppen`, stores utfall and tidpunkt, and in the same transaction records återbetalning begärd of the full price (godkänd) or story S07's utbetalning begärd (avslagen); after commit Affär sends the request through its betalleverantör port with the key affär + återbetalning (or affär + utbetalning), and the poller retries it until acknowledged; both parties get the beslut mejl after commit; the dialog returns to Reklamationer. Depends on TI04.
  - ASSUMPTION: A second decision shows "Reklamationen är redan avgjord." on the Reklamation page with the stored beslut – the wireframes give no copy, so a different wording changes one string.
  - **Verify**: `tests/Presentkort.Tests/Deals/ComplaintDecisionTests.cs#ApprovedRequestsRefundRejectedRequestsPayout` – each utfall requests exactly one movement of the full price and never the other, a port call failing after commit is retried by a poller pass and still leaves one request in the simulator, and both beslut mejl link the affär without the kod; `tests/Presentkort.Tests/Deals/ComplaintDecisionTests.cs#DecisionIsFinal` – scenario S11, including that concurrent decisions on one reklamation leave one beslut.
  - **SATISFIES**: S02, S11, SC01, SC02

- **TI06** The betalsimulator confirms a begärd återbetalning with a queued Återbetalning genomförd besked referring to the affär, listed with its type in the besked list with Skicka igen; the skyddslager handles it once per besked-id, the affär becomes `återbetald` with its genomförd tidpunkt, and the buyer gets the Återbetalning har skett mejl after commit. Follows story S07's utbetalning confirmation in the same skyddslager and simulator. Depends on TI05.
  - ASSUMPTION: The simulator confirms an återbetalning automatically, with no outcome for the tester to choose, as FR14 says "bekräfta den i efterhand" – a choice of outcome would need a failed-återbetalning path the PRD defers.
  - **Verify**: `tests/Presentkort.Tests/Deals/RefundTests.cs#RefundCompletedMakesDealRefunded` – the delivered besked over the webhook makes the affär `återbetald` and mejlar the buyer without the kod; `tests/Presentkort.Tests/Deals/RefundTests.cs#SameMessageTwice` – scenario S12, and the same for a duplicate Utbetalning genomförd after `avslagen`; `cmd: dotnet test --project tests/Presentkort.Tests -- --filter-class "*.ModuleBoundaryTests"` – the architecture test passes.
  - **SATISFIES**: S12, SC01, SC02

- **TI07** The affär page shows the end states after a reklamation: Reklamation avslagen while the utbetalning is begärd, Utbetald, and Återbetald with the price and date, each with the reklamation and beslut in the tidslinje and the kod still shown; before the återbetalning is confirmed a godkänd affär shows a status box "Reklamation godkänd" saying the buyer gets the full price back. Depends on TI05, TI06.
  - ASSUMPTION: The "Reklamation godkänd" box before confirmation has no wireframe and mirrors the Reklamation avslagen variant – a design for it replaces the copy only.
  - **Verify**: `tests/Presentkort.E2E/ComplaintTests.cs#DealEndStatesAfterComplaint` – at 360 px, each state's status box text and tidslinje, and no Bekräfta or Reklamera.
  - **SATISFIES**: S01, S02

- **TI08** Paths 3 and 4 run end to end at 360 px against the app on Kestrel with a Testcontainers PostgreSQL, the real poller delivering besked over the webhook, and nothing doubled. Depends on TI03–TI07.
  - **Verify**: `tests/Presentkort.E2E/ComplaintTests.cs#ApprovedComplaintGivesRefund` – every Then clause of scenario S01, with Inkorg contents and the besked list checked through the UI; `tests/Presentkort.E2E/ComplaintTests.cs#RejectedComplaintGivesPayout` – every Then clause of scenario S02.
  - **SATISFIES**: S01, S02


## Discovered Requirements

- **Besked types in the skyddslager and simulator from story S02** – The webhook (`src/Presentkort.PaymentProvider/ProviderMessageWebhook.cs`) rejects a besked type it does not know with 400, so each new besked type is added both to its parser and to the simulator's `ProviderMessageType` with its wire name, display name and list category (`Payment`, `Payout`, `Refund` filter chips already exist). Deduplication on besked-id (`payment_provider_processed_message`) and the unit of work around the module call are in place. In integration tests the simulator's webhook calls go to the test server and can be failed or delayed through `PresentkortApp.Webhook`. Rationale: the FIS was written before story S02 chose to reject unknown types. Interpretation: extend the existing classes rather than add a second endpoint. Traced from: S02/TI04. Date: 2026-12-04.


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
