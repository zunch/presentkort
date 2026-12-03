# Validation Report – Wireframes `mvp-tryggt-kop-och-salj`

Date: 2026-12-03. Skill: `andthen:visual-validation`. Wireframes were not changed by either run.

## Re-check after fixes (2026-12-03, second run)

**Verdict: FAIL.** 0 P1 and 1 P2 remain open. The P2 is new: a regression on `annonslista-tom`. Every P1 and P2 from the first run is fixed or resolved. The `not judged` gaps below still apply.

**What this run did:**

- **Recaptured 24 screenshots:** 6 pages at all four viewports, overwriting `screenshots/[page]-[viewport].png`. The pages are `inkorg`, `annons-inte-kopbar`, `affar-reklamation-oppen`, `affar-avslutad`, `andra-annons` and `lagg-upp-annons`.
- **Reran the DOM probe** on all 39 pages at 360, 375, 768, 1280 and 1920. The probe checks horizontal scroll, elements past the viewport, clipped text, interactive elements under 44 px, and the size of the appfält `.back`/`.action`.
- **Tooling:** the same as the first run. `playwright-core` was installed in this session's scratchpad (not in the repo) and drove the installed Chrome over `file://`.
- **Opened captures:**
  - all 6 mobile recaptures;
  - `inkorg-desktop`;
  - `andra-annons-desktop` and `andra-annons-tablet`.

  The other recaptures were checked by the probe only.

**Status of the first run's P1 and P2 findings:**

| ID | Sev | Status | Evidence |
|---|---|---|---|
| #1 `inkorg` horizontal scroll | P1 | **Fixed** | `scrollWidth` is 360 at 360 and 375 at 375; no element passes the viewport. Each `span.preview` is one line cut off with an ellipsis inside the card ("Din betalning är kvarhållen och koden till Stade…"). On desktop the previews show in full. Evidence: `screenshots/inkorg-mobile.png` (375 px wide), `screenshots/inkorg-desktop.png`. |
| #2 `inkorg` buyer name shown to seller | P1 | **Fixed** | The preview now reads "En köpare har köpt ditt presentkort till Stadens Bokhandel för 400 kr." The text "Karl Köpare" no longer appears on the page. |
| #3 `annons-inte-kopbar` seller identity | P1 | **Fixed** | Variant B shows the handlare, Saldo, Pris "ändrat från 420 kr", Giltighetsdatum and Reklamationstid, with no seller line. No page text contains "Säljs av" (`screenshots/annons-inte-kopbar-mobile.png`). |
| #4 `affar-reklamation-oppen`, `affar-avslutad` seller identity | P1 | **Fixed** | Neither page contains the text "Säljare:" or "Sara Säljare". The header card shows the handlare only (`screenshots/affar-reklamation-oppen-mobile.png`, `screenshots/affar-avslutad-mobile.png`). A text scan of all 39 pages finds names only where they belong: the user's own identity (`mer`, `ange-epost`), the plattformsägare pages (`konton`, `reklamation`, `reklamationsbeslut-dialog`, `sparra-dialog`) and the simulators. |
| #5 `andra-annons` snackbar over the form | P2 | **Fixed** | The `.toast` is `position: static` and sits below "Spara" and its annotation "Snackbar: visas på annonssidan efter att ändringen sparats…". It no longer covers Giltighetsdatum (mobile) or "Kod (exempel på fel)" (desktop). Evidence: `screenshots/andra-annons-mobile.png`, `screenshots/andra-annons-desktop.png`. In the tablet capture the fixed bottom navigation is painted over the snackbar at y ≈ 964. That is the known full-page capture artifact: `main { padding-bottom: 88px }` keeps it clear for a user who scrolls. |
| #6 `lagg-upp-annons` ✕ too small | P2 | **Fixed** | The ✕ and ← are 44×44 at 360 and 375. |
| G1 breakpoint at 768 | P2 | **Resolved (documentation)** | `page-inventory.md` now says "Desktop/surfplatta (över 768 px)". The CSS is consistent: 42 `@media (max-width: 768px)` and 4 `@media (min-width: 769px)`. Two page annotations still say "Desktop (≥ 768 px)"; see N2 (P3). |
| G2 back arrow and actions too small | P2 | **Fixed** | On all 39 pages, at every probed width, every visible `.appbar .back` and `.appbar .action` measures 44×44. That includes `annons` and `min-annons-aktiv`, which were 32×44 (P3) before. One exception is where the tap target is the link *inside* `.action`; see N1. |
| G4 bottom navigation on simulators (doc) | – | **Fixed** | `page-inventory.md` says "…men inte i simulatorerna". |

**New findings:**

| ID | Page | Viewport | Sev | Finding | Fix |
|---|---|---|---|---|---|
| N1 | `annonslista-tom` | Mobile 375, 360 | **P2** | **Regression: the filter tap target is 9×44 px.** The `.action` span is 44×44, but the real tap target is the `<a>` inside it. Its page-local rule `.appbar .action a{display:flex;…;min-height:44px}` has no width, so the link shrinks to the ⚲ glyph. It was 32×44 in the first run. | Give the inner link the full box, e.g. `.appbar .action a{width:44px;height:44px}`, or put the `href` on the `.action` element itself. |
| N1b | `annonslista` | Mobile 375, 360 | P3 (unchanged) | The inner ⚲ link is still 32×44: the page-local rule `.appbar .action a{width:32px;height:44px}` overrides the 44 px box. | Change it to `width:44px`, the same fix as N1. |
| N2 | `annonslista`, `reklamationer` | – | P3 | **Annotations disagree with the breakpoint rule.** The page notes say "Desktop (≥ 768 px)", but `page-inventory.md` and the CSS put 768 px in the mobile layout. | Change the notes to "Desktop (över 768 px)". |

**Still open from the first run (P3, unchanged):**

- `inkorg`: long subjects are still cut off with an ellipsis on mobile ("Påminnelse: reklamat…", "Reklamationsbeslut: go…").
- `reklamationer`: the fritext snippets are cut off with an ellipsis. This is intended.
- `mina-annonser`: the annotation links are 16 px tall.

The other P3 findings are not affected by the fixes and stay as listed below.

**Remaining recommended fixes, in priority order:**

1. N1 (P2): make the ⚲ link on `annonslista-tom` 44×44.
2. N1b and N2 (P3).
3. The P3 list under "Recommended fixes" below, items 6 onward.

---

The sections below are the first run (before-state). They are kept as they were, apart from the status notes added under each.

## Summary (first run)

**Verdict (first run): FAIL.** The pages have open P1 and P2 findings. Some regions are `not judged` (see Coverage gaps).

- **Scope:** the 39 pages in `page-inventory.md`. `index.html` is excluded. The viewports were Mobile 375×667, Tablet 768×1024, Desktop 1280×800 and Wide 1920×1080. Every page was also checked at 360×640 for horizontal scroll (PRD NFR Usability: "Alla sex användarflöden går att genomföra på en skärm som är 360 px bred").
- **Procedure:** the project has no `Visual Validation` document (`docs/VISUAL-VALIDATION.md` is missing), so the host's tooling supplied the procedure. That was `playwright-core` installed temporarily in the session scratchpad, driving the installed Chrome (`channel: chrome`), with pages opened as `file://`.
- **Capture:** full-page screenshots at deviceScaleFactor 1, in `screenshots/[page]-[viewport].png`, 156 files. A DOM probe recorded the following per page and viewport:
  - `scrollWidth` against viewport width;
  - elements extending past the viewport;
  - clipped text with `overflow: hidden` or `text-overflow: ellipsis`;
  - interactive elements smaller than 44 px in either dimension;
  - which chrome is visible (appfält, simulator header, testlägesremsa, top nav, bottom nav, active tab, overlay).
- **References:** expectations come from `page-inventory.md`, both the per-page purpose and "Shared Navigation and Page Chrome". Content rules come from `docs/specs/mvp-tryggt-kop-och-salj/prd.md`.

**Totals:** 4 P1, 2 global P2 plus 3 page-specific P2, and a set of P3 findings. Per-page counts are in the table below.

### Capture artifact (not a defect)

In a full-page screenshot, the fixed bottom navigation (`position: fixed; bottom: 0`) is painted where the first viewport ends (y ≈ 603–667 on mobile) and covers the content behind it in that band.

The real page reserves `main { padding-bottom: 88px }`, so nothing is hidden for a user who scrolls. To judge the band behind it, every mobile page was captured again with the bottom navigation set to `position: static`. Those working captures are in the session scratchpad (`nofixed/*-mobile-nofixed.png`) and are not deliverables.

### Coverage gaps (`not judged`)

- **Not every capture was opened.** All 39 mobile captures were opened and inspected; that includes the recaptures with the static bottom navigation. At the larger viewports, only these captures were opened:
  - tablet: `annonslista`, `reklamationer`, `konton`;
  - desktop: `annonslista`, `reklamationer`, `bekrafta-dialog`, `handlarfilter`, `affar`, `andra-annons`, `mina-annonser`;
  - wide: `inkorg`, `bankid-simulator`, `annons`.

  The other tablet, desktop and wide captures were checked only by the DOM probe (overflow, clipping, tap targets, chrome). For those, visual composition such as spacing and visual hierarchy is **not judged**. The probe found no overflow or horizontal scroll on any page at 768, 1280 or 1920.
- **Focus, hover and pressed states are not judged.** These are static wireframes with no interaction states.
- **Colour contrast is not judged.** The wireframes are greyscale by design; colour comes in the design-system step.
- **The 360 px check covers horizontal scroll, overflow and dialog fit only.** No screenshots were saved at 360 px, because the request asked only for the scroll check.
- **Dynamic behaviour is not judged.** That covers the countdown, polling in `vantar-pa-besked`, and the snackbar timing. Only the static rendering was judged.

## Global findings (apply to many pages)

| ID | Sev | Viewport | Finding | Fix |
|---|---|---|---|---|
| G1 | P2 – resolved in documentation (re-check) | Tablet 768 | **Navigation is wrong at the breakpoint.** At exactly 768 px every app page shows the mobile bottom navigation and hides the top navigation. Lists also stay single-column (`annonslista`), and `reklamationer` keeps mobile rows instead of the table. The cause is `@media (max-width: 768px)` (and `min-width: 769px` for the desktop grid). Both `page-inventory.md` and the page notes ("Desktop (≥ 768 px)") say that 768 and above uses the horizontal navigation in the appfält. Applies to all 35 non-simulator pages. | Change the media queries to `max-width: 767px` / `min-width: 768px` in every page's shared CSS. |
| G2 | P2 – fixed (re-check) | Mobile, Tablet (touch) | **The back arrow is too small to tap.** On subpages `a.back` is 32×21 px, against the 44 px minimum. Applies to the 19 subpages without a dialog overlay: `affar`, `affar-avslutad`, `affar-reklamation-oppen`, `andra-annons`, `annons-inte-kopbar`, `betalning-ej-genomford`, `handlarlista`, `konton`, `lagg-upp-annons`, `logga-in`, `mejl`, `min-annons-sald`, `mottagarkonto`, `plattformsagare`, `plattformsagare-losenord`, `reklamation`, `reklamationer`, `reklamera`, `sparrat-konto`. On `annons` and `min-annons-aktiv` it is 32×44 (width still too small, P3). | Give `.appbar .back` and `.appbar .action` the same treatment as `annons`/`annonslista`: `display:flex; min-width:44px; height:44px`, centred. |
| G3 | P3 | Desktop, Wide | **The top navigation and title do not fit the content column.** Top navigation links are 22 px tall (pointer devices, low risk). The appfält spans the full window while the content is a centred 720 px column, so the title sits off-centre relative to the content and the navigation hugs the window edge (clearly visible at 1920). Applies to all 35 app pages. | Pad the nav links to 44 px height. Constrain the appfält contents to the content width, or a wider centred container. |
| G4 | – fixed (re-check) | – | **Documentation conflict, not a page defect.** In `page-inventory.md`, the bottom-navigation bullet says the bottom navigation is also shown "i simulatorerna", but the "Simulatorsidor" bullet says "ingen nedre navigering". The wireframes follow the second; that rendering was judged correct. | Remove "och i simulatorerna" from the bottom-navigation bullet. |

Chrome consistency that passes:

- **Testlägesremsa:** present on all 39 pages with identical text: "Testläge – inga riktiga pengar. Mejl hamnar i Inkorg. Använd påhittade uppgifter."
- **Simulator pages:** all 4 (`bankid-simulator`, `betalsimulator-*`) show the "Simulator: …" header and no app navigation.
- **Active tab:** every app page marks one active tab, consistent between top and bottom navigation (Annonser / Mina köp / Sälj / Inkorg / Mer). Plattformsägare pages mark Mer.

## P1 and P2 findings by page

| # | Page | Viewport | Sev | Finding | Fix |
|---|---|---|---|---|---|
| 1 | `inkorg` | Mobile 375, 360 | **P1** – fixed (re-check) | **Horizontal scroll.** Page `scrollWidth` is 529 px at 375 and 529 px at 360. Every `span.preview` line (e.g. "Din betalning är kvarhållen och koden till Stadens Bokhandel finns i affären.") stays on one line and runs out of the list card to x = 529. The preview text past the card edge falls outside the viewport. This breaks the 360 px NFR. Evidence: `screenshots/inkorg-mobile.png` (image is 529 px wide). | Give `.preview` `white-space: normal` (wrap), or `overflow:hidden; text-overflow:ellipsis` with `min-width:0` on its flex parent, as `.subject` already does. |
| 2 | `inkorg` | All | **P1** – fixed (re-check) | **The buyer's name is shown to the seller.** The seller-facing preview "Karl Köpare har köpt ditt presentkort till Stadens Bokhandel för 400 kr." contradicts PRD constraint "Säljare och köpare ser inte varandras identitet". | Use "En köpare har köpt ditt presentkort …". |
| 3 | `annons-inte-kopbar` | All | **P1** – fixed (re-check) | **The seller's identity is shown to the buyer.** Variant B (Annonsen har ändrats) shows "Säljs av Sara Säljare (BankID)". This contradicts the PRD constraint and `annons`' own note "Säljarens identitet visas aldrig för köparen". | Remove the seller line, or replace it with the handlare only. |
| 4 | `affar-reklamation-oppen`, `affar-avslutad` | All | **P1** – fixed (re-check) | **The seller's identity is shown to the buyer.** Both buyer-facing pages show "Säljare: Sara Säljare" under the handlare. This contradicts the PRD constraint and `affar`'s note "Säljarens identitet visas inte" (counted as one finding on each page). | Remove "Säljare: …" from both pages. |
| 5 | `andra-annons` | All | P2 – fixed (re-check) | **The snackbar hides form content.** The "Dina ändringar sparades." snackbar (`.toast`, `position: fixed`) is always rendered over the form: on mobile it covers the Giltighetsdatum field (value and calendar button); on desktop it covers the "Kod (exempel på fel)" field. The page's own note says the snackbar appears on the annonssida *after* saving. Evidence: `screenshots/andra-annons-mobile.png`, `screenshots/andra-annons-desktop.png`. | Move the snackbar example to `min-annons-aktiv` (where it actually appears), or render it statically below the form as an annotated example. |
| 6 | `lagg-upp-annons` | Mobile, Tablet | P2 – fixed (re-check) | **The close action is too small to tap.** The ✕ in the appfält is 32×21 px (plus G2 on the back arrow). | Use the 44×44 `.action` treatment. |
| – | 35 app pages | Tablet | P2 | G1: wrong navigation at the breakpoint. | See G1. |
| – | 19 subpages | Mobile, Tablet | P2 | G2: back arrow tap target. | See G2. |

## Per page and viewport

Legend: **M** = Mobile 375×667, **T** = Tablet 768×1024, **D** = Desktop 1280×800, **W** = Wide 1920×1080, **360** = horizontal-scroll check at 360×640. "Pass" names a landmark in its expected place and a detail at its edge. Captures: `screenshots/<page>-<viewport>.png`. "Probe only" = DOM metrics checked, screenshot not opened, visual composition `not judged`.

### Gemensamt och konto

**1. `annonslista`** – P1 0 · P2 1 · P3 2
- M: Pass. The appfält has the title "Annonser" and the filter ⚲; the chip "Alla handlare ▾" is 44 px tall; there are 6 rows down to "Gäller t.o.m. 2027-12-31" inside the card, then the bottom navigation with "Annonser" active. P3: ⚲ is 32×44 (width < 44).
- T: G1 (P2). The bottom navigation shows and the list stays single-column, although the note says "Desktop (≥ 768 px): … två kolumner".
- D: Pass. A 2-column card grid fits the 720 column, edge text "Gäller t.o.m. 2027-12-31"; the top navigation has "Annonser" underlined. G3 (P3).
- W: probe only. No overflow; G3.
- 360: no horizontal scroll.

**2. `annonslista-tom`** – P1 0 · P2 1 · P3 2
- M: Pass. The chip "Filmstaden ▾", the empty state "Det finns inga annonser för Filmstaden just nu.", "Visa alla handlare" and the sell link all fit in one viewport. P3: ⚲ is 32×44.
- T: G1. D, W: probe only; G3.
- 360: OK.

**3. `handlarfilter`** – P1 0 · P2 1 · P3 2
- M: Pass. The bottom sheet sits over the dimmed list with the title "Filtrera på handlare" and a 44 px ✕; there are 6 radio rows down to "Åhléns 5 aktiva annonser" and the button "Visa annonser". At 360×640 the sheet is 564 px tall with `overflow:auto` and fits.
- T: G1.
- D: Pass. A centred dialog. P3: the bottom-sheet grab handle is still drawn on the desktop dialog. G3.
- W: probe only.
- 360: OK.

**4. `annons`** – P1 0 · P2 1 · P3 2
- M: Pass. The card has "Stadens Bokhandel", "420 kr", Saldo/Giltighetsdatum/Upplagd and the code placeholder; the three button variants all show (Köp för 420 kr / Logga in med BankID för att köpa / Egen annons). P3: back arrow is 32×44.
- T: G1. D: probe only; G3.
- W: Pass. Single 720 column; edge text "Ingen köpknapp visas på säljarens egen annons." G3.
- 360: OK.

**5. `annons-inte-kopbar`** – P1 1 · P2 2 · P3 2
- All viewports: P1 seller identity, finding #3.
- M: Variants A/B/C all show; "ändrat från 420 kr" marks the changed field. G2. P3: this page uses a square "Logo" placeholder while `annons` uses a round initials avatar (inconsistent).
- T: G1. D, W: probe only; G3.
- 360: OK.

**6. `logga-in`** – P1 0 · P2 2 · P3 1
- M: Pass. "Logga in med BankID", the testläge note, and the variant "Inloggningen genomfördes inte." with "Försök igen". G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**7. `bankid-simulator`** – P1 0 · P2 0 · P3 1
- M: Pass. Simulator header and no app navigation; identities Sara/Karl/Ny; the personnummer and namn fields; the outcomes Lyckas/Avbryts/Misslyckas, each 48 px or more.
- W: Pass. The centred column ends with "BankID-simulatorn svarar direkt."
- T, D: probe only.
- P3: no error state for an invalid personnummer format under "Ny testidentitet".
- 360: OK.

**8. `ange-epost`** – P1 0 · P2 1 · P3 1
- M: Pass. Variant A (BankID name and personnummer, e-mail field, Fortsätt); variant B with "Ange en giltig e-postadress, till exempel namn@exempel.se."
- T: G1. D, W: probe only; G3.
- 360: OK.

**9. `mer`** – P1 0 · P2 1 · P3 1
- M: Pass, judged on the static-navigation recapture. The profile, Konto rows (Mottagarkonto "Öppnat", Inkorg "2 olästa"), Plattformsägare and its active variant, Testverktyg, Om testläget, Logga ut, and the logged-out variant.
- T: G1. D, W: probe only; G3.
- 360: OK.

**10. `plattformsagare-losenord`** – P1 0 · P2 2 · P3 1
- M: Pass. Variant A has a masked field and "Fortsätt som plattformsägare"; variant B has "Fel lösenord. Du fortsätter som vanligt konto." G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**11. `inkorg`** – P1 2 · P2 1 · P3 2
- M: **P1 #1** (horizontal scroll, preview clipped past the card). **P1 #2** (buyer name). P3: subjects are cut off with an ellipsis ("Påminnelse: reklamat…", "Reklamationsbeslut: go…"), so the reminder date is lost; consider wrapping to two lines.
- T: no overflow (probe); G1.
- D: probe only.
- W: Pass for layout. Unread rows are bold with a dot, the empty variant "Inga mejl ännu." shows; G3.
- 360: **horizontal scroll, 529 px.**

**12. `mejl`** – P1 0 · P2 2 · P3 1
- M: Pass. Ämne "Koden har lämnats ut", Från/Till/Skickat, the body, "Öppna affären", and the note "Koden skickas aldrig med e-post". G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

### Säljare

**13. `mina-annonser`** – P1 0 · P2 1 · P3 4
- M: Pass for content. Tabs Aktiva/Reserverade/Sålda/Borttagna with counts, rows, "+ Lägg upp annons", and the empty variant "Du har inga annonser". P3: the tab "Reserverade (0)" wraps to two lines at 375. P3: the inline annotation links `mottagarkonto.html` and `sparrat-konto.html` are 16 px tall (annotation only).
- T: G1.
- D: P3: the tab bar spans the full window while the content is the 720 column. G3.
- W: probe only.
- 360: OK.

**14. `mottagarkonto`** – P1 0 · P2 2 · P3 1
- M: Pass. States 1–4 (Ansök hos betalleverantören / Ansökan pågår / Nekat with Ansök igen / Öppnat with Lägg upp annons). G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**15. `betalsimulator-mottagarkonto`** – P1 0 · P2 0 · P3 0
- M: Pass. Simulator header, "Sökande: Sara Säljare", the bank account field, and the outcomes Öppnat/Nekat/Avbryt ansökan.
- T, D, W: probe only, no defects.
- 360: OK.

**16. `lagg-upp-annons`** – P1 0 · P2 3 · P3 1
- M: Pass for content. The filled variant and the error variant, with a message per field and the duplicate error "Koden finns redan till salu…". **P2 #6** (✕ is 32×21). G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**17. `sparrat-konto`** – P1 0 · P2 2 · P3 1
- M: Pass. "Kontot får inte lägga upp annonser" with the explanation and "Till annonserna". G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**18. `min-annons-aktiv`** – P1 0 · P2 1 · P3 2
- M: Pass. The "Aktiv" badge, the amount card, Saldo/Giltighetsdatum/Kod "QW7R-2K9M-XP4T"/Upplagd, Ändra and Ta bort. P3: the back arrow and ✎ are 32×44.
- T: G1. D, W: probe only; G3.
- 360: OK.

**19. `andra-annons`** – P1 0 · P2 3 · P3 3
- M: **P2 #5** (the snackbar covers Giltighetsdatum). G2. P3: ✕ is 32×44. P3: only one field-error example (Kod) is drawn for an edit form with four validated fields; the others are described in prose.
- T: G1.
- D: **P2 #5** (the snackbar covers "Kod (exempel på fel)"). G3.
- W: probe only.
- 360: OK.

**20. `ta-bort-annons-dialog`** – P1 0 · P2 1 · P3 1
- M: Pass. A bottom sheet "Ta bort annons" with ✕ and the text "…(420 kr)? Den syns inte längre för köpare." Ta bort and Avbryt are 48 px. At 360 the sheet is 347 px tall and fits.
- T: G1. D, W: probe only; G3.
- 360: OK.

**21. `min-annons-sald`** – P1 0 · P2 2 · P3 1
- M: Pass. Såld with the affären state and timeline, then the variants Reklamation öppen, Utbetald, Reserverad and Borttagen (4 reasons), and "Till mina annonser". G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

### Köpare

**22. `betalsimulator-betalning`** – P1 0 · P2 0 · P3 0
- M: Pass. Simulator header, Saldo 500 kr / Att betala 420 kr, the countdown "Reservationen gäller i 14:32", and the outcomes Lyckas/Misslyckas/Avbryt.
- T, D, W: probe only.
- 360: OK.

**23. `vantar-pa-besked`** – P1 0 · P2 1 · P3 1
- M: Pass. The spinner placeholder, "Väntar på besked från betalleverantören", "Stadens Bokhandel · 420 kr", "Till Mina köp", and the wireframe navigation box. No back arrow, which is intended.
- T: G1. D, W: probe only; G3.
- 360: OK.

**24. `betalning-ej-genomford`** – P1 0 · P2 2 · P3 1
- M: Pass. Variants A/B/C (misslyckad, avbruten, 15 minuter), "Inga pengar har dragits", "Tillbaka till annonsen" and "Till annonserna". G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**25. `mina-kop`** – P1 0 · P2 1 · P3 1
- M: Pass. The highlighted "Kontrollera koden" row, the states Kod utlämnad / Reklamation öppen / Utbetald / Återbetald, and the empty state "Du har inga köp ännu".
- T: G1. D, W: probe only; G3.
- 360: OK.

**26. `affar`** – P1 0 · P2 2 · P3 2
- M: Pass. The code "QW7R-2K9M-XP4T" with Kopiera (44 px or more), Betalt/Giltighetsdatum/Tillstånd, "Reklamationstiden går ut 2026-12-10 14:30", and Bekräfta and Reklamera. G2. P3: the header card is a grey dashed block here but white cards on `affar-reklamation-oppen`/`affar-avslutad`, so the same affär page looks different across states.
- T: G1.
- D: Pass. Edge text "Säljarens identitet visas inte." G3.
- W: probe only.
- 360: OK.

**27. `bekrafta-dialog`** – P1 0 · P2 1 · P3 1
- M: Pass. The sheet "Bekräfta att koden fungerar" with ✕, the checkbox row, Bekräfta and Avbryt. At 360 it is 396 px tall and fits.
- T: G1.
- D: Pass. A centred dialog over the dimmed page. G3.
- W: probe only.
- 360: OK.

**28. `reklamera`** – P1 0 · P2 2 · P3 1
- M: Pass. The summary, the textarea with "0 / 2000", Skicka reklamation and Avbryt, and the error variants empty text, too long text (2140 / 2000) and too late. G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**29. `affar-reklamation-oppen`** – P1 1 · P2 2 · P3 1
- All viewports: **P1 #4** (Säljare: Sara Säljare).
- M: the rest passes. "Reklamation öppen", "Reklamationstiden är stoppad…", the code, the buyer's fritext and "Vad händer nu". G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**30. `affar-avslutad`** – P1 1 · P2 2 · P3 1
- All viewports: **P1 #4**.
- M: the rest passes. Utbetalning begärd, the code, the affären table, Händelser, and the variants Utbetald / Återbetald / Reklamation avslagen. G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

### Plattformsägare och testläge

**31. `plattformsagare`** – P1 0 · P2 2 · P3 2
- M: Pass. The badge "Plattformsägare – aktiv i den här sessionen", and the cards Reklamationer "3 öppna", Handlarlista "12 handlare", Konton och spärr "2 spärrade". G2. P3: the sample counts disagree with the other pages ("12 handlare" here, but 4 in `handlarlista` and 5 in `handlarfilter`; "2 spärrade", but 1 in `konton`).
- T: G1. D, W: probe only; G3.
- 360: OK.

**32. `reklamationer`** – P1 0 · P2 2 · P3 1
- M: Pass. Three rows oldest first, with the fritext snippet cut off with an ellipsis as the note intends, and the empty variant "Inga öppna reklamationer". G2.
- T: G1. The note says "Desktop (≥ 768 px): tabell", but 768 shows rows.
- D: Pass. A table with Reklamerad/Handlare/Pris/Fritext; edge text "Koden var redan använd när jag skulle b…". G3.
- W: probe only.
- 360: OK.

**33. `reklamation`** – P1 0 · P2 2 · P3 1
- M: Pass. Affären (with the code), Köparens fritext, Parterna with personnummer, "Godkänn – återbetala hela priset" and "Avslå – betala ut till säljaren", and "Spärra säljaren" separate from them. G2.
- T: G1. D, W: probe only; G3.
- 360: OK.

**34. `reklamationsbeslut-dialog`** – P1 0 · P2 1 · P3 3
- M: Pass for content. Both variants (Godkänn: 420 kr back to the buyer; Avslå: the seller gets paid), each with its buttons. P3: the two variants are stacked in one sheet. Its content is 669 px tall against a 600 px sheet at 375 (686 against 576 at 360), so Avslå/Avbryt are reachable only by scrolling inside the sheet (checked: reachable). P3: no ✕ close button, unlike the other four dialogs.
- T: G1. D, W: probe only; G3.
- 360: OK; scrolls inside the sheet.

**35. `handlarlista`** – P1 0 · P2 2 · P3 2
- M: Pass. Lägg till handlare, the duplicate error "Det finns redan en handlare med det namnet.", and the list (4) with a 44 px "Ta bort" on each row. G2. P3: the sample list (Clas Ohlson, Filmstaden, Stadens Bokhandel, Åhléns) disagrees with `handlarfilter` (Bio & Bistro, Hemmafix Järn…).
- T: G1. D, W: probe only; G3.
- 360: OK.

**36. `ta-bort-handlare-dialog`** – P1 0 · P2 1 · P3 1
- M: Pass. "Ta bort Filmstaden från handlarlistan?", "4 aktiva annonser tas bort…", "Påbörjade affärer fortsätter…", Ta bort and Avbryt. At 360 it is 363 px tall and fits.
- T: G1. D, W: probe only; G3.
- 360: OK.

**37. `konton`** – P1 0 · P2 2 · P3 3
- M: Pass. The search field; rows with name, personnummer and e-mail; Spärra and Häv spärr; the badge "Spärrad sedan 2026-12-04". G2. P3: no "inga träffar" state for the search. P3: Karl Köpare's personnummer is 19850315-5678 here but 19851212-5678 in `bankid-simulator` and `reklamation`.
- T: Pass for layout (opened). The rows and buttons are aligned. G1.
- D, W: probe only; G3.
- 360: OK.

**38. `sparra-dialog`** – P1 0 · P2 1 · P3 1
- M: Pass. "Spärra Sara Säljare?" with ✕, four consequence bullets, Spärra and Avbryt. At 360 it is 410 px tall and fits.
- T: G1. D, W: probe only; G3.
- 360: OK.

**39. `betalsimulator-besked`** – P1 0 · P2 0 · P3 1
- M: Pass. Simulator header, "← Tillbaka till appen", filter chips, and 7 besked cards with Referens/Skapat/Skickat/Status and "Skicka igen" (48 px), down to "Avbrott bekräftat". P3: no empty state for a filter with no besked.
- T, D, W: probe only.
- 360: OK.

## Count per page

First run (before-state). After the re-check: 0 P1 on every page; P2 only on `annonslista-tom` (N1).

| Page | P1 | P2 | P3 |
|---|---|---|---|
| annonslista | 0 | 1 | 2 |
| annonslista-tom | 0 | 1 | 2 |
| handlarfilter | 0 | 1 | 2 |
| annons | 0 | 1 | 2 |
| annons-inte-kopbar | 1 | 2 | 2 |
| logga-in | 0 | 2 | 1 |
| bankid-simulator | 0 | 0 | 1 |
| ange-epost | 0 | 1 | 1 |
| mer | 0 | 1 | 1 |
| plattformsagare-losenord | 0 | 2 | 1 |
| inkorg | 2 | 1 | 2 |
| mejl | 0 | 2 | 1 |
| mina-annonser | 0 | 1 | 4 |
| mottagarkonto | 0 | 2 | 1 |
| betalsimulator-mottagarkonto | 0 | 0 | 0 |
| lagg-upp-annons | 0 | 3 | 1 |
| sparrat-konto | 0 | 2 | 1 |
| min-annons-aktiv | 0 | 1 | 2 |
| andra-annons | 0 | 3 | 3 |
| ta-bort-annons-dialog | 0 | 1 | 1 |
| min-annons-sald | 0 | 2 | 1 |
| betalsimulator-betalning | 0 | 0 | 0 |
| vantar-pa-besked | 0 | 1 | 1 |
| betalning-ej-genomford | 0 | 2 | 1 |
| mina-kop | 0 | 1 | 1 |
| affar | 0 | 2 | 2 |
| bekrafta-dialog | 0 | 1 | 1 |
| reklamera | 0 | 2 | 1 |
| affar-reklamation-oppen | 1 | 2 | 1 |
| affar-avslutad | 1 | 2 | 1 |
| plattformsagare | 0 | 2 | 2 |
| reklamationer | 0 | 2 | 1 |
| reklamation | 0 | 2 | 1 |
| reklamationsbeslut-dialog | 0 | 1 | 3 |
| handlarlista | 0 | 2 | 2 |
| ta-bort-handlare-dialog | 0 | 1 | 1 |
| konton | 0 | 2 | 3 |
| sparra-dialog | 0 | 1 | 1 |
| betalsimulator-besked | 0 | 0 | 1 |

A global finding (G1, G2, G3) is counted once on each page it applies to.

## Recommended fixes (priority order)

1. **`inkorg` horizontal scroll (P1):** let `.preview` wrap or cut it off with an ellipsis inside the card. This restores the 360 px NFR.
2. **Identity leaks (P1):** remove seller and buyer names from the buyer- and seller-facing pages: `inkorg` preview "Karl Köpare har köpt…", `annons-inte-kopbar` "Säljs av Sara Säljare", and `affar-reklamation-oppen`/`affar-avslutad` "Säljare: Sara Säljare". The rule is PRD "Säljare och köpare ser inte varandras identitet".
3. **Breakpoint (P2, G1):** use `max-width: 767px` for mobile and `min-width: 768px` for desktop, so that 768 px gets the top navigation and the desktop layouts, as `page-inventory.md` and the page notes say.
4. **Tap targets (P2, G2 and #6):** make `.appbar .back` and `.appbar .action` at least 44×44 on all pages.
5. **`andra-annons` snackbar (P2):** stop rendering it fixed over the form; show it on `min-annons-aktiv`, or as a static annotated example.
6. **P3 polish:**
   - unify the affär header card and the handlare logo/avatar placeholder;
   - add ✕ to `reklamationsbeslut-dialog`, or split its two variants;
   - drop the grab handle on the desktop dialog;
   - wrap or shorten long inkorg subjects;
   - add empty or invalid states (konton search, besked filter, BankID personnummer);
   - align the sample data (handlare names and counts, Karl Köpare's personnummer);
   - constrain the appfält and tabs to the content column at desktop and wide.

## Next steps

- After the fixes, recapture the affected views: `inkorg` (M, 360), every page at tablet 768, `andra-annons` (M, D), and the subpages at M for tap targets. Keep this report as the before-state.
- Open the probe-only tablet, desktop and wide captures to close the `not judged` composition gaps, or accept them as covered by the DOM probe.
- Consider creating the `Visual Validation` document (`andthen:visual-validation --mode setup`) so that the viewports, the 360 px check and the capture path are recorded for the next run.


## Uppföljning efter omkontrollen (2026-12-03)

- **N1 (P2), `annonslista-tom`**: åtgärdad. `.appbar .action a` har nu `width:44px;height:44px`, så filterlänken är 44×44. Kontrollerad genom granskning av CSS-regeln; ingen ny skärmbild.
- **N1b (P3), `annonslista`**: åtgärdad på samma sätt (32 → 44 px).
- **N2 (P3), `annonslista` och `reklamationer`**: anteckningarna säger nu "Desktop (över 768 px)".

Kvarvarande P1/P2: 0. Kvarvarande P3: se listan ovan (avkortade ämnesrader i `inkorg` på mobil, låga anteckningslänkar på `mina-annonser` m.fl.).
