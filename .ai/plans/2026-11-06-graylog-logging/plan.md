# Piano: Graylog su Docker e log di dr-mailroom verso Graylog

Data: 2026-11-06
Stato: COMPLETATO
Branch: plan/graylog-logging (scelta utente)
Copia su disco all'avvio: `.ai/plans/2026-11-06-graylog-logging/plan.md` in dr-mailroom

## Context

dr-mailroom scrive log solo su console e su file (`/app/logs`). Serve una raccolta centrale e interrogabile: Graylog in Docker, con i log di mailroom come campi strutturati. Sul PC non c'è ancora nessun Graylog e le porte 9000 e 12201 sono libere.

Linee guida: nessuna azione a livello utente, si usano quelle già in dr-mailroom (`~/.claude/CLAUDE.md` è già identico al template).

## Scelte

| Tema | Disponibile | Alternativa | Scelta |
|---|---|---|---|
| Archivio log | SQL Server 2025 | Graylog + Data Node + MongoDB | Graylog, richiesto. SQL Server non offre ricerca full-text sui log né input GELF |
| Motore di ricerca | OpenSearch gestito a mano | Graylog Data Node | Data Node 7.2.2: è il setup ufficiale. Rischio: wizard di preflight al primo avvio |
| Invio | Driver Docker `gelf` | `Serilog.Sinks.Graylog` 3.1.1 | Sink Serilog: col driver `Subject`, `ThreadId` ecc. finirebbero come testo del messaggio |
| Trasporto | GELF UDP 12201 | GELF TCP/HTTP | UDP: se Graylog è giù mailroom non rallenta né si blocca. Limite: i messaggi possono perdersi, resta il file come copia locale |

Risorse: Docker ha 15,3 GB e i container attuali ne usano circa 0,3. Heap Graylog 1 GB e OpenSearch 1 GB, circa 4 GB in totale.

## Fasi

### [x] 1. Progetto `E:\Davide\Progetti\dr-graylog` (nuovo, `git init`, nessun remote)
- Leggere il compose ufficiale `Graylog2/docker-compose` (open-core) per variabili e versione di MongoDB. La ricerca indica `mongo:7.0` ma non ho trovato la matrice di compatibilità: da verificare prima di fissarla.
- `docker-compose.yml`: `graylog/graylog:7.2.2`, `graylog/graylog-datanode:7.2.2`, MongoDB. Versioni fissate, `restart: unless-stopped`, healthcheck, volumi nominati.
- Porte solo su `127.0.0.1`: `9000/tcp` (interfaccia) e `12201/udp` (per `dotnet run`).
- Rete Docker `graylog-net`, a cui si aggancia mailroom.
- `.env` (segreti generati casualmente, in `.gitignore`), `.env.example`, `.gitignore`, `README.md`.

### [x] 2. Avvio e configurazione di Graylog
- `docker compose up -d`, completamento del preflight del Data Node. Se non è automatizzabile via API uso la pagina su localhost o ti chiedo il passaggio.
- Via REST API, senza duplicati se rilanciato: input **GELF UDP** globale su 12201, retention dell'index set predefinito a 30 giorni.
- Script `scripts/configure.ps1` per rifare la configurazione.

### [x] 3. Modifiche a dr-mailroom (branch `plan/graylog-logging`)
- `src/dr-mailroom-api/dr-mailroom-api.csproj`: aggiunta `Serilog.Sinks.Graylog`.
- `src/dr-mailroom-api/appsettings.json`: sezione `Serilog` (`Console` indice 0, `File` indice 1), stessi template e livelli di oggi.
- `src/dr-mailroom-api/Program.cs`: da sink in codice a `ReadFrom.Configuration` + `FromLogContext`, `WithThreadId`, `TaskIdEnricher` (`serilog-logging.instructions.md`).
- `docker-compose.yml`: rete esterna `graylog-net` oltre a quella di default.
- Sink Graylog (indice 2) attivato **solo da ambiente**, in `.env` e `.env.example`: host `graylog`, porta 12201, UDP, facility `dr-mailroom-api`. Così `dotnet run` e i test non cercano Graylog.
- Controllo di `sensitive-data.instructions.md`: i log ora escono dal container, verifico che non contengano token o segreti.
- `docs/architettura.md`, `docs/avvio-e-configurazione.md`: riallineamento.

### [x] 4. Rilascio
- `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`.
- `docker compose up -d --build dr-mailroom-api`. Il container si riavvia per pochi secondi: lancio fuori dal giro schedulato (cron ogni 15 minuti), perché lo scheduler è in RAM e un giro interrotto riparte al successivo.

### [x] 5. dr-guidelines su dr-graylog (fase finale, regola nuovi progetti)
- `/dr-scaffold-guidelines` con core e `dr-devops`. Se la skill non è disponibile te lo dico e uso `dr-guidelines-install.ps1` dal clone locale.

## Fuori perimetro
- `dr-mailroom-fe`, altri container, `C:\docker\nginx-proxy` (niente `graylog.spectre.local`: interfaccia su `http://localhost:9000`).
- Introduzione del soggetto del log (`S:{Subject}`, `LogSubject`): mailroom oggi non lo ha, resta un lavoro a parte. Scostamento da `serilog-logging` dichiarato.
- `~/.claude`, skill utente.
- **Commit e push**: nessuno senza tua richiesta. Il rilascio parte dal working tree del branch.

## Verifica
- `docker compose ps` in dr-graylog: tutti `healthy`.
- Interfaccia su `http://localhost:9000` raggiungibile con login admin; input GELF UDP in stato `RUNNING`.
- Ricerca via API `source`/`facility:dr-mailroom-api`: arrivano i log di avvio, con `ThreadId` e `TaskId` come campi.
- File `E:/Davide/VM/docker/dr-mailroom/logs` e `docker logs` scrivono ancora, stesso formato.
- `GET` su mailroom a `:5180` e `mailroom.spectre.local` rispondono; il giro schedulato successivo compare in Graylog.
- Resilienza: con `docker stop graylog` mailroom continua a rispondere e a scrivere su file; dopo il riavvio i log tornano ad arrivare.
- Password admin mai mostrata in chat: si legge da `E:\Davide\Progetti\dr-graylog\.env`.

## Esito
- Criteri verificati il 2026-11-06. Data Node senza healthcheck: l'immagine non ha curl, stato controllato da API (CONNECTED).
- Retention invariata: il default `hot_only` tiene già i log 30-40 giorni.
- Scostamento: installato solo il core dr-guidelines, `dr-devops` non copre i compose per host singolo.
- Fuori perimetro, già presente: giri schedulati falliti dalle 17:00 per errore 823 / OS error 21 su SQL Server (risolto riavviando il servizio, `DBCC CHECKDB` pulito); `EnableSensitiveDataLogging` attivo anche in produzione.
