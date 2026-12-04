# Ubiquitous Language

> Domain glossary for Presentkort. Use these exact terms in documentation and discussion, and the Code name in code (ADR-011); avoid the listed synonyms.
>
> **Glossary and nothing else.** A term earns a row when getting its name wrong causes a defect – ambiguity, schema drift, misrouting. A row is one sentence under 200 characters: what the term is and where it lives. Mechanism, rationale, status, and open questions stay in the document that owns them – point, don't restate. A row that needs more is a spec in a cell.

Fokus: Presentkort MVP. Klustren följer de avgränsade kontexterna i `docs/DOMAIN-MAP.md`. Alla termer är `(new)` 2026-12-03 och har bekräftats av användaren i glossary-körningen eller i kravintervjun för MVP:n.

## Annonser

| Term | Code name | Definition | Avoid (synonyms) | Bounded Context |
|------|-----------|-----------|-------------------|-----------------|
| Presentkort (new) | `GiftCard` | Digitalt presentkort som en säljare äger och som gäller hos en handlare på handlarlistan. Säljs via en annons. | värdebevis | Annonser |
| Kod (new) | `GiftCardCode` | Presentkortets inlösenkod, en värdehandling. Annonser håller koden fram till försäljningen och lämnar den bara ut till Affär. | | Annonser |
| Annons (new) | `Listing` | Säljarens erbjudande att sälja ett presentkort: handlare, saldo, pris, giltighetsdatum och kod. Har statusen `aktiv`, `reserverad`, `såld` eller `borttagen`. | listing, erbjudande | Annonser |
| Lägga upp (new) | `Publish` | Säljarens handling som skapar en aktiv annons. Kräver ett konto som har ett öppnat mottagarkonto och inte är spärrat. | publicera | Annonser |
| Reserverad (new) | `Reserved` | Annonsstatus medan en köpares betalning pågår. Annonsen blir `såld` när betalningen hålls kvar och går tillbaka till `aktiv` om betalningen misslyckas eller avbryts. | | Annonser |
| Saldo (new) | `Balance` | Det belopp i SEK som säljaren uppger att presentkortet har kvar hos handlaren. Plattformen kontrollerar det aldrig. Saldot hos handlaren ligger utanför domänen och har ingen egen term. | angivet saldo, verkligt saldo, kortets värde | Annonser |
| Giltighetsdatum (new) | `ValidUntil` | Det datum som säljaren uppger att presentkortet gäller till hos handlaren. Plattformen kontrollerar det aldrig. | utgångsdatum | Annonser |
| Pris (new) | `Price` | Det belopp i SEK som säljaren sätter fritt och som köparen betalar. | belopp, köpesumma | Annonser |
| Handlare (new) | `Merchant` | Butik där ett presentkort gäller. Handlaren deltar inte på plattformen och finns bara som data på handlarlistan. | merchant, butik (i modellen) | Annonser |
| Handlarlista (new) | `MerchantList` | Plattformsägarens lista över godkända handlare vars villkor tillåter vidareförsäljning. Bara handlare på listan kan väljas i en annons. | katalog | Annonser |

## Affär

| Term | Code name | Definition | Avoid (synonyms) | Bounded Context |
|------|-----------|-----------|-------------------|-----------------|
| Affär (new) | `Deal` | Kärnans aggregat. Ett köp av en annons, från kvarhållen betalning till utbetalning eller återbetalning. | köp (som substantiv), order, transaktion | Affär |
| Köpa (new) | `Buy` | Köparens handling att betala för en annons, vilket skapar en affär. | beställa | Affär |
| Kvarhållen betalning (new) | `HeldPayment` | Köparens betalning som betalleverantören håller kvar tills affären avslutas med utbetalning eller återbetalning. | spärrade pengar, escrow, deposition | Affär |
| Lämna ut koden (new) | `HandOutCode` | Affären gör koden tillgänglig för köparen i samma ögonblick som betalningen hålls kvar. Det startar reklamationstiden, oavsett när köparen öppnar koden. | överlämna, visa koden, avslöja koden | Affär |
| Reklamationstid (new) | `ComplaintPeriod` | N dagar från att koden lämnats ut, då köparen kan reklamera. Går tiden ut utan reklamation sker utbetalning. | garantitid, bekräftelsetid, nedräkning | Affär |
| Bekräfta (new) | `Confirm` | Köparens handling att intyga att koden fungerar innan reklamationstiden har gått ut. Ger utbetalning direkt. | godkänna, kvittera | Affär |
| Reklamation (new) | `Complaint` | Köparens anmälan under reklamationstiden att koden eller saldot inte stämmer, med fritext som underlag. Stoppar reklamationstiden tills plattformsägaren har beslutat. | tvist, klagomål, claim, dispute | Affär |
| Reklamationsbeslut (new) | `ComplaintDecision` | Plattformsägarens manuella beslut om en reklamation: `godkänd` leder till återbetalning och `avslagen` till utbetalning. Det finns inga andra utfall. | dom, utslag | Affär |
| Utbetalning (new) | `Payout` | Hela kedjan från att plattformen beslutar att den kvarhållna betalningen ska gå till säljaren till att betalleverantören för över den, med avgiften dragen. Ger tillståndet `utbetald`. | släppa pengar, släppt, frisläppa, payout | Affär |
| Återbetalning (new) | `Refund` | Köparen får tillbaka hela priset efter en godkänd reklamation. Ger tillståndet `återbetald`. | refund, delåterbetalning (finns inte) | Affär |
| Avgift (new) | `Fee` | Procentavgift från säljaren som dras före utbetalningen. Gäller från live-temat. | provision, kommission | Affär |
| Genomförd affär (new) | `CompletedDeal` | En affär som har avslutats med utbetalning. North Star räknar genomförda affärer utan reklamation. | affär utan tvist | Affär |

## Konton

| Term | Code name | Definition | Avoid (synonyms) | Bounded Context |
|------|-----------|-----------|-------------------|-----------------|
| Konto (new) | `Account` | En privatpersons användarkonto som loggar in med BankID. Samma konto kan vara säljare i en annons och köpare i en annan affär. | säljarkonto, köparkonto | Konton |
| Säljare (new) | `Seller` | Den roll ett konto har för sin egen annons och för affären som skapas av den. Ingen kontotyp. | | Konton |
| Köpare (new) | `Buyer` | Den roll ett konto har i en affär där kontot har köpt. Ingen kontotyp. | kund | Konton |
| Plattformsägare (new) | `PlatformOwner` | Rollen som godkänner handlare, beslutar om reklamationer och spärrar säljare. | admin, moderator | Konton |
| Spärr (new) | `Block` | Plattformsägarens manuella åtgärd som hindrar ett konto från att lägga upp annonser och tar bort dess aktiva annonser. Köp påverkas inte. Skild från reklamationsbeslutet. | avstängning | Konton |

## Notifieringar

| Term | Code name | Definition | Avoid (synonyms) | Bounded Context |
|------|-----------|-----------|-------------------|-----------------|
| Notifiering (new) | `Notification` | E-post till en part när något har hänt i en affär, till exempel att koden lämnats ut, att reklamationstiden har gått ut eller att utbetalning har skett. | avisering | Notifieringar |

## Betalleverantör (extern)

| Term | Code name | Definition | Avoid (synonyms) | Bounded Context |
|------|-----------|-----------|-------------------|-----------------|
| Betalleverantör (new) | `PaymentProvider` | Extern marknadsplatslösning som håller kvar betalningen och genomför utbetalning och återbetalning. Simulerad i MVP:n bakom ett skyddslager (ACL). | PSP (i domäntext) | Betalleverantör (extern) |
| Mottagarkonto (new) | `RecipientAccount` | Säljarens konto hos betalleverantören som tar emot utbetalningen. Säljaren ansöker om det, och betalleverantören öppnar eller nekar det. | utbetalningskonto | Betalleverantör (extern) |
| Ansökan om mottagarkonto (new) | `RecipientAccountApplication` | Säljarens ansökan hos betalleverantören med status ansökt (`Applied`), öppnat (`Opened`), nekat (`Denied`) eller avbruten (`Cancelled`); den senaste är kontots mottagarkonto. | | Konton |
| Besked (new) | `ProviderMessage` | Betalleverantörens meddelande till plattformen i efterhand, med unikt besked-id och referens; kan komma flera gånger. | händelse, callback | Betalleverantör (extern) |
| Bankkonto (new) | `BankAccount` | Säljarens bankkonto, som anges och stannar hos betalleverantören och aldrig lagras av plattformen. | kontonummer | Betalleverantör (extern) |

## Overloaded Terms

| Term | Context A | Meaning A | Context B | Meaning B |
|------|-----------|-----------|-----------|-----------|-----------|
| Spärr | Konton | Plattformsägarens åtgärd mot en säljare. Detta är termens enda tillåtna betydelse. | Affär | Används inte. Pengar som hålls kvar heter "kvarhållen betalning". |
| Konto | Konton | En privatpersons användarkonto på plattformen. | Betalleverantör (extern) | Säljarens mottagarkonto för utbetalning hos betalleverantören. Skriv "mottagarkonto". |
