# Piano: chiusura dei piani aperti e allineamento di main (dr-mailroom + dr-mailroom-fe)

Data: 2026-12-15
Stato: COMPLETATO — 2026-12-15, verificato da sub-agente isolato (opus)
Branch: nessun branch nuovo: si chiudono quelli esistenti (`plan/graylog-logging`, `claude/sql-retry-on-failure-2786c5`, `plan/conteggi-pulsanti`)

## Situazione verificata (2026-12-15)

| Repo | Branch | Contenuto | Stato |
|---|---|---|---|
| dr-mailroom | `main` locale | `ef07458` piano conteggi | 1 commit non pubblicato; incluso negli altri due branch |
| dr-mailroom | `plan/graylog-logging` (corrente) | `ef07458`, `cb9f87c` + modifiche Graylog **non committate** (7 file) + cartella piano non tracciata | piano COMPLETATO, codice da committare |
| dr-mailroom | `claude/sql-retry-on-failure-2786c5` (worktree in `.claude/worktrees/`) | `ef07458` + 3 commit retry SQL | pubblicato, piano COMPLETATO, nessuna PR |
| dr-mailroom-fe | `plan/conteggi-pulsanti` (corrente) | `bdb5bdf` (pubblicato), `91e2c84` (non pubblicato) | piani conteggi e ordine-mittenti COMPLETATI, nessuna PR |
| dr-mailroom-fe | piano `2026-10-09-proxy-spectre` | unica voce aperta: riga `hosts`, già presente sul PC | IN CORSO solo sulla carta |

Nessuna PR aperta. I due branch del backend non toccano gli stessi file, salvo il commit comune `ef07458`: niente conflitti attesi.

## Fasi

### [x] 1. dr-mailroom — Graylog
- Lint: `dotnet format dr-mailroom.slnx --verify-no-changes` → exit 0; controllo EOL dell'index
- Commit delle 7 modifiche + piano `2026-11-06-graylog-logging`; push; PR `plan/graylog-logging` → `main`; merge

### [x] 2. dr-mailroom — retry SQL
- Lint nel worktree; PR `claude/sql-retry-on-failure-2786c5` → `main`; merge
- Rimozione del worktree `.claude/worktrees/sql-retry-on-failure-2786c5`

### [x] 3. dr-mailroom — main locale
- `checkout main` + `pull --ff-only`: il commit `ef07458` risulta già su `origin/main` dopo i merge

### [x] 4. dr-mailroom-fe
- Piano `proxy-spectre`: voce `hosts` marcata `[x]`, `Stato: COMPLETATO`
- `npm run lint` → exit 0; controllo EOL; commit; push; PR `plan/conteggi-pulsanti` → `main`; merge; `checkout main` + `pull --ff-only`

### [x] 5. Pulizia
- Cancellazione dei branch locali e remoti diversi da `main`, solo se `git rev-list --count origin/main..<branch>` = 0

## Fuori perimetro
- Nessun nuovo codice; nessuna ricostruzione dei container (deploy a parte, se serve)
- (rimosso: l'utente chiede solo `main` alla fine, branch da cancellare dopo verifica del merge)
- Piano "avvio job dr-clerk": dopo questa chiusura

## Verifica
- [x] `git rev-list --count origin/main..<branch>` = 0 per i tre branch
- [x] `main` locale = `origin/main` in entrambi i repo, working tree pulito
- [x] Nessun piano `IN CORSO` in nessuno dei due repo

## Esito (2026-12-15)
- dr-mailroom: PR #2 (Graylog, commit `9bf3dd5`) e PR #3 (retry SQL) unite con merge commit; `main` = `ba96b2a`; worktree `sql-retry-on-failure-2786c5` rimosso
- dr-mailroom-fe: PR #3 (conteggi, ordine mittenti, piano proxy-spectre chiuso) unita; `main` = `efd9497`
- Lint: `dotnet format` sui tre csproj → exit 0 (entrambi i branch backend); `npm run lint` → exit 0; EOL index: 0 righe
- Build di `main` backend dopo i merge: 0 errori
- Branch `plan/graylog-logging`, `claude/sql-retry-on-failure-2786c5`, `plan/conteggi-pulsanti` cancellati in locale e su origin dopo `rev-list origin/main..<branch>` = 0
