# Piano: avvio dei job di dr-clerk dagli allegati scaricati dai filtri

Data: 2026-12-15
Stato: COMPLETATO — 2026-12-15, verificato da sub-agente isolato (opus); branch non uniti a main, revisione all'utente
Branch: `plan/avvio-job-clerk` in dr-mailroom e dr-mailroom-fe (l'utente ha delegato: "fai un branch e procedi da solo, vado in fiducia")
Origine: due sessioni di `/dr-warroom` del 2026-12-14 (chiamata per filtro; RabbitMQ scartato)

## Obiettivo
Quando un filtro salva allegati nuovi, il job di dr-clerk scelto sul filtro parte da solo, senza perdere richieste se dr-clerk è spento, occupato o già in corso. Nessuna modifica a dr-clerk.

## Decisioni (dal warroom, rifinite sul codice)
| Tema | Disponibile | Alternativa | Scelta |
|---|---|---|---|
| Trasporto | HTTP verso `POST /api/v1/jobs/{job}` di dr-clerk | RabbitMQ | HTTP: un produttore, un consumatore, nessun broker sul PC; dr-clerk resta com'è |
| Persistenza della richiesta | Tabella "in attesa" separata (outbox) | Colonne su `ExtractedAttachment` | Colonne: `ClerkJob` + `ClerkNotifiedAtUtc` scritte nello **stesso INSERT** dell'allegato → nessuna doppia scrittura, nessun upsert concorrente tra consumatori paralleli |
| Momento dell'invio | Fine giro | Job Quartz periodico | Quartz periodico (`DisallowConcurrentExecution`): copre fine giro, riapplica, dr-clerk spento e riavvii con un solo meccanismo |
| Chiusura della richiesta | Al `202` | Al `202` con `status = Queued` | Solo `Queued`: un run `Running` può aver già letto la cartella → si riprova. Si marcano solo gli allegati con `Id <= max letto prima della POST` (un allegato arrivato durante la POST resta in attesa) |
| Job ammessi | anche `triage` | solo estrazione | `BustePaga`, `Cu`, `Bollette`, `Fatture`: `triage` non estrae dati |
| Riapplica | sempre / mai | solo se salva allegati nuovi | Automatico: gli allegati nuovi della riapplica portano il job del filtro |
| Configurazione | — | `Mailroom:Clerk` | `BaseUrl` vuoto = invio spento (gli allegati restano in attesa); `ApiKey` solo da `.env` |

## Contratto API (per il frontend)
- `FilterRequest.clerkJob`: `string | null`, valori `BustePaga | Cu | Bollette | Fatture`; ammesso solo con il processo `AttachmentExtraction` (errore su `clerkJob`)
- `FilterDto.clerkJob`: `ClerkJob | null`
- `AttachmentDto.clerkJob`: `ClerkJob | null`, `AttachmentDto.clerkNotifiedAtUtc`: `string (date-time) | null`

## Scope
### dr-mailroom
- [x] `src/dr-mailroom-core/Enums/ClerkJob.cs` — CREATE enum
- [x] `src/dr-mailroom-core/Configuration/ClerkOptions.cs` — CREATE opzioni `Mailroom:Clerk`
- [x] `src/dr-mailroom-core/Configuration/MailroomOptionsExtensions.cs` — registrazione opzioni
- [x] `src/dr-mailroom-core/Infrastructure/Mailroom/Entities/Filter.cs`, `ExtractedAttachment.cs` — nuove colonne
- [x] `src/dr-mailroom-core/Infrastructure/Mailroom/Configurations/ExtractedAttachmentConfiguration.cs`, `MailroomDbContext.cs` — conversione enum, indice filtrato
- [x] `src/dr-mailroom-core/Infrastructure/Mailroom/Migrations/*_ClerkJob*` — CREATE migrazione EF
- [x] `src/dr-mailroom-core/Filtering/FilterMatchResult.cs` — `ClerkJob` dal filtro che decide la sottocartella
- [x] `src/dr-mailroom-core/Processes/AttachmentExtractionProcess.cs` — job sul nuovo allegato
- [x] `src/dr-mailroom-core/Infrastructure/Mailroom/AttachmentProvider.cs` — letture/aggiornamenti per l'invio
- [x] `src/dr-mailroom-core/Clerk/*` — CREATE client HTTP tipizzato + servizio di invio
- [x] `src/dr-mailroom-api/Scheduling/ClerkDispatchJob.cs`, `SchedulingExtensions.cs` — job Quartz periodico
- [x] `src/dr-mailroom-api/Dto/FilterRequest.cs`, `FilterDto.cs`, `AttachmentDto.cs`, `Validators/FilterRequestValidator.cs`, `ValidationRules.cs`, `Services/FilterService.cs` — API del filtro
- [x] `src/dr-mailroom-api/Program.cs`, `appsettings.json`, `.env.example` — configurazione (placeholder); `docker-compose.yml` non modificato: usa già `env_file` e la rete `graylog-net`
- [x] `src/dr-mailroom-core/Infrastructure/Mailroom/MailroomProviderExtensions.cs`, `MailroomDbContext.cs` — `EnableSensitiveDataLogging` solo in Development (regola `database-provider`; i log ora vanno anche su Graylog)
- [x] `test/dr-mailroom-tests/**` — test di validatore, match, estrazione, invio
- [x] `docs/architettura.md`, `docs/avvio-e-configurazione.md` — flusso e configurazione
### dr-mailroom-fe
- [x] `src/services/api/schema.d.ts` — rigenerato da OpenAPI
- [x] `src/composables/filters/filterForm.ts`, `src/components/filters/FilterBuilder.vue` — select "Dopo lo scarico avvia" (visibile solo con estrazione)
- [x] `src/components/filters/FilterCard.vue` — job scelto
- [x] `src/components/filters/AttachmentsDialog.vue` (+ composable) — stato per allegato: in attesa / inviato il …
- [x] test Vitest pertinenti

### Perimetro negativo
- Non toccherò: dr-clerk, `.env` reali e chiavi, database (migrazione **non** applicata), container in esecuzione, `main` (nessun merge: revisione all'utente)

## Fasi
### Fase 1: modello e migrazione — [x]
### Fase 2: invio a dr-clerk (client, servizio, job Quartz, opzioni) — [x]
### Fase 3: API del filtro e DTO — [x]
### Fase 4: logging sensibile solo in Development — [x]
### Fase 5: test backend + lint + documentazione — [x]
### Fase 6: frontend (sub-agente, dopo la Fase 3) — [x]
### Fase 7: commit e push dei branch, verifica finale isolata (opus) — [x]

## Criteri di verifica finale
- [x] Build backend 0 errori, test backend tutti verdi; `dotnet format` sui tre csproj → exit 0
- [x] Migrazione generata e coerente con lo snapshot (`dotnet ef migrations has-pending-model-changes` → nessuna)
- [x] Un allegato salvato da un filtro con job porta `ClerkJob`; il servizio di invio chiude solo su `Queued` e solo fino all'Id letto prima della POST (test)
- [x] Con `BaseUrl` vuoto nessuna chiamata, nessun errore all'avvio
- [x] Nessun segreto nei file committati
- [x] Frontend: `npm run build`, `npm run lint`, Vitest → exit 0
- [x] `main` invariato in entrambi i repo

## Rilascio (a cura dell'utente, dopo la revisione)
1. Merge dei due branch; 2. `dotnet ef database update`; 3. in `.env` di dr-mailroom: `Mailroom__Clerk__BaseUrl=http://dr-clerk:8080` e `Mailroom__Clerk__ApiKey=<chiave di dr-clerk>`; 4. `docker compose up -d --build` nei due repo.

## Note di esecuzione (2026-12-15)
- Fase 2: la registrazione del dispatcher è passata da `AddMailroomCore` all'host (`AddMailroomClerk`, con il client HTTP): i test dell'orchestratore costruiscono il core senza HttpClient.
- Fase 4: `MailroomDbContext.OnConfiguring` non toccato: vale solo per contesti non configurati (design time), non a runtime.
- Migrazione `20261215142914_ClerkJob` formattata come le precedenti (UTF-8 senza BOM, namespace di file, LF).
- Prova d'avvio su `dotnet run` (Development): con `BaseUrl` senza chiave l'host si ferma con messaggio esplicito; con configurazione completa `ClerkDispatchJob` parte. In Development `appsettings.local.json` prevale sulla variabile d'ambiente, quindi la prova ha letto il database reale: una sola SELECT fallita per colonna assente, nessuna scrittura, nessun giro. Conferma che **la migrazione va applicata prima del nuovo container**.
- Fase 6 (sub-agente): select in `FilterBuilder.vue`, badge in `FilterCard.vue`, stato per allegato in `AttachmentsDialog.vue`, logica in `filterForm.ts`/`filterPresentation.ts`, schema rigenerato; test nuovi `FilterClerk.spec.ts`, `filterPresentation.spec.ts`.
- Esiti: backend build 0 errori, 295 test superati (+23), `dotnet format` ×3 → exit 0, `has-pending-model-changes` → nessuna; frontend `npm run lint` → 0, `npm run build` → 0, Vitest 331 test → 0.
- Verifica isolata (opus): "Piano verificato", nessun problema bloccante. Corretti i 5 minori: commento sull'intervallo (`SchedulingExtensions`), formulazione di `BaseUrl` nei documenti, `clerkJob` numerico ("1") rifiutato dal validatore (+1 test), stato dr-clerk calcolato una volta in `AttachmentsDialog.vue`, Scope del piano allineato. Dopo le correzioni: backend 296 test, frontend 331 test, lint ed EOL puliti.
