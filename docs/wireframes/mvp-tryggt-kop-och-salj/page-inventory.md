# Page Inventory

Källa: `docs/specs/mvp-tryggt-kop-och-salj/prd.md`. Stil och mönster: `docs/design/Presentkortsapp.pdf` (appfält överst med bakåtpil och titel, flikar, nedre navigering, listrader med initialer, belopp och handlare, kortdetalj med stort beloppskort, formulär med etiketter, filter som bottenark, bekräftelsedialog). Wireframes är gråskala; färg och typografi kommer i design-system-läget.

## Pages to Wireframe

### Gemensamt och konto
1. [x] `annonslista` – Startsidan: aktiva annonser, nyaste först, med handlare, saldo, pris och giltighetsdatum, och ett handlarfilter (FR5). Öppen utan inloggning.
2. [x] `annonslista-tom` – Tomt läge: inga aktiva annonser för urvalet (FR5).
3. [x] `handlarfilter` – Bottenark över annonslistan: välj en handlare eller alla (FR5).
4. [x] `annons` – Annonsen för en köpare: handlare, saldo, pris, giltighetsdatum, aldrig koden. Köpknappens varianter: Köp; Logga in för att köpa; ingen knapp på egen annons (FR5, FR6).
5. [x] `annons-inte-kopbar` – Annonsen efter nekad reservation: "går inte att köpa just nu" eller "har ändrats" med de nya uppgifterna markerade och Köp igen (FR6).
6. [x] `logga-in` – Statisk SSR-sida: Logga in med BankID, text om testläge och påhittade uppgifter; läge efter avbruten eller misslyckad inloggning med Försök igen (FR1, FR14).
7. [x] `bankid-simulator` – Välj en befintlig testidentitet eller ange personnummer och namn, välj utfall: lyckas, avbryts, misslyckas (FR14).
8. [x] `ange-epost` – Första inloggningen: namn och personnummer från BankID visas, e-postadress krävs; felläge för ogiltigt format (FR1).
9. [x] `mer` – Profil och mer: namn, e-post, mottagarkontots status, Plattformsägare (lösenord), Inkorg, Logga ut, testlägesinfo (FR1, FR2).
10. [x] `plattformsagare-losenord` – Statisk SSR-sida: ange plattformsägarlösenord; felläge vid fel lösenord (FR1).
11. [x] `inkorg` – Simulerad e-post: kontots mejl, nyaste först, olästa markerade (FR13, FR14).
12. [x] `mejl` – Ett mejl: ämne, tidpunkt, text och länk till affären eller annonsen; aldrig koden (FR13).

### Säljare
13. [x] `mina-annonser` – Säljarens annonser i flikar per status (aktiv, reserverad, såld, borttagen) och Lägg upp; tomt läge (FR3, FR4).
14. [x] `mottagarkonto` – Ansökan om mottagarkonto i tre lägen: inget mottagarkonto (Ansök), ansökt (pågår), nekat (Ansök igen) (FR2).
15. [x] `betalsimulator-mottagarkonto` – Betalleverantörens simulator: ange bankkonto, välj öppnat, nekat eller avbryt (FR2, FR14).
16. [x] `lagg-upp-annons` – Formulär: handlare ur handlarlistan, saldo, pris, giltighetsdatum, kod; felmeddelanden per fält och dubblettfel (FR3).
17. [x] `sparrat-konto` – Spärrat konto försöker lägga upp: nekad med förklaring (FR3, FR12).
18. [x] `min-annons-aktiv` – Säljarens egen aktiva annons med koden synlig, Ändra och Ta bort (FR4).
19. [x] `andra-annons` – Ändra pris, saldo, giltighetsdatum och kod; handlaren visas men går inte att ändra (FR4).
20. [x] `ta-bort-annons-dialog` – Bekräftelsedialog för att ta bort en aktiv annons (FR4).
21. [x] `min-annons-sald` – Säljarens sålda annons: affärens tillstånd och reklamationstidens slut; även lägena reserverad och borttagen med orsak (FR5, FR7, FR11, FR12).

### Köpare
22. [x] `betalsimulator-betalning` – Betalleverantörens simulator: annonsens saldo och pris, välj lyckas, misslyckas eller avbryts (FR6, FR14).
23. [x] `vantar-pa-besked` – Tillbaka från betalningen: väntar på betalleverantörens besked, uppdateras tills affären finns (FR6, ADR-002).
24. [x] `betalning-ej-genomford` – Betalningen misslyckades, avbröts eller tog för lång tid; annonsen är köpbar igen (FR6).
25. [x] `mina-kop` – Köparens affärer, med tillstånd och reklamationstidens slut (FR7).
26. [x] `affar` – Affären i `kod utlämnad`: koden, handlare, saldo, pris, giltighetsdatum, reklamationstidens slut (datum och klockslag), Bekräfta och Reklamera (FR7, FR8).
27. [x] `bekrafta-dialog` – Bekräfta att koden fungerar; säljaren får betalt direkt och reklamation går inte längre (FR8).
28. [x] `reklamera` – Reklamation med fritext (högst 2000 tecken, räknare); fel för tom text och för reklamation efter reklamationstidens slut (FR10).
29. [x] `affar-reklamation-oppen` – Affären med öppen reklamation: reklamationstiden stoppad, fritexten, väntar på plattformsägarens beslut (FR10).
30. [x] `affar-avslutad` – Affärens slutlägen: utbetalning begärd, `utbetald`, `återbetald`, med reklamationsbeslutet där det finns (FR8, FR10).

### Plattformsägare och testläge
31. [x] `plattformsagare` – Startsida för rollen: antal öppna reklamationer, länkar till Reklamationer, Handlarlista, Konton (FR10–FR12).
32. [x] `reklamationer` – Öppna reklamationer, äldsta först (FR10).
33. [x] `reklamation` – En reklamation: affärens uppgifter, kod, fritext, parterna; Godkänn, Avslå, Spärra säljaren (FR10, FR12).
34. [x] `reklamationsbeslut-dialog` – Bekräfta `godkänd` (återbetalning av hela priset) eller `avslagen` (utbetalning till säljaren); beslutet är slutligt (FR10).
35. [x] `handlarlista` – Lägg till handlare med namn, listan, Ta bort; dubblettfel (FR11).
36. [x] `ta-bort-handlare-dialog` – Bekräfta borttagning: antal aktiva annonser som tas bort, påbörjade affärer fortsätter (FR11).
37. [x] `konton` – Konton med namn, personnummer, e-post och spärrstatus; Spärra och Häv spärr (FR12).
38. [x] `sparra-dialog` – Bekräfta spärr: aktiva annonser som tas bort, påbörjade affärer fortsätter (FR12).
39. [x] `betalsimulator-besked` – Simulatorns besked till plattformen: lista med typ, referens, skickat (antal gånger) och Skicka igen (FR14, ADR-006).

## Shared Navigation and Page Chrome

- **Appfält överst** (alla sidor): bakåtpil till vänster på undersidor, sidtitel i mitten, valfri åtgärd till höger (t.ex. filter eller redigera). Höjd 56 px.
- **Testlägesremsa** direkt under appfältet på alla sidor: "Testläge – inga riktiga pengar. Mejl hamnar i Inkorg. Använd påhittade uppgifter." (FR14).
- **Nedre navigering** på mobil (fem flikar, ikon + etikett): Annonser · Mina köp · Sälj · Inkorg · Mer. Den aktiva fliken markerad. Den visas också på plattformsägarens sidor, som nås via Mer, men inte i simulatorerna.
- **Desktop/surfplatta (över 768 px)**: den nedre navigeringen flyttas till en horisontell navigering i appfältet; innehållet i en centrerad kolumn med max-bredd 720 px.
- **Simulatorsidor** (BankID, betalleverantör) har i stället för appens appfält en egen rubrikrad "Simulator: BankID" eller "Simulator: Betalleverantör" och ingen nedre navigering, så att det syns att testaren har lämnat appen.
- **Dialoger och bottenark** visas över en nedtonad sida; på desktop som centrerad dialog.
- Språk: svenska. Belopp i hela kronor, "500 kr". Datum "2026-12-22", tid "14:30".

## Total: 39 wireframes required
