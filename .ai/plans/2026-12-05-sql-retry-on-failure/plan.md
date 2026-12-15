# Piano: retry sui guasti transitori di SQL Server
Data: 2026-12-05
Stato: COMPLETATO
Branch: claude/sql-retry-on-failure-2786c5 (branch del worktree, indicato nel task)

## Obiettivo
Il `DbContext` ritenta da solo le operazioni quando SQL Server è indisponibile per un guasto transitorio.

## Scope
### File da modificare
- [x] `src/dr-mailroom-core/Infrastructure/Mailroom/MailroomProviderExtensions.cs` — `EnableRetryOnFailure` con valori in costanti

### Perimetro negativo
- Non toccherò: `MailboxLock`, `EnableSensitiveDataLogging()`, test, cartella principale del repo
- Nessun push, nessuna PR

## Analisi (fatta)
- Nessun `BeginTransaction`, `BeginTransactionAsync`, `TransactionScope`, `UseTransaction`, `ExecuteSql*`: niente da racchiudere in `CreateExecutionStrategy()`. I `SaveChanges` usano la transazione implicita, che la strategy ritenta per intero.
- Prova reale con EF Core 10.0.12: errore 4060 (database non apribile) → transitorio, ritentato.
- Prova reale da container Linux verso porta chiusa: `SqlException.Number = 0` → **non** transitorio. Con `errorNumbersToAdd: null` il retry non copre il tentativo di connessione a SQL spento. Non cambio il valore richiesto: lo segnalo.
- `MailboxLock` apre una `SqlConnection` propria: il retry di EF non la copre.

## Fasi

### Fase 1: abilita il retry
- **Stato**: [x]
- **Precondizione**: la lambda di `UseSqlServer` contiene solo `MigrationsAssembly`
- **File**: `src/dr-mailroom-core/Infrastructure/Mailroom/MailroomProviderExtensions.cs`
- **Operazione**: EDIT
- **Azione**: aggiungi le costanti `MaxRetryCount = 6` e `MaxRetryDelaySeconds = 30` e la chiamata `sql.EnableRetryOnFailure(..., errorNumbersToAdd: null)`
- **Tool ammessi**: nessuno
- **Verifica passo**: file riletto, `dotnet build` verde
- **Su divergenza**: STOP

### Fase 2: verifica e commit
- **Stato**: [x]
- **Precondizione**: Fase 1 completata
- **File**: repository
- **Operazione**: EDIT
- **Azione**: `dotnet build`, `dotnet test`, `dotnet format <csproj core> --verify-no-changes`, poi commit Conventional Commits
- **Tool ammessi**: dotnet, git
- **Verifica passo**: tutti exit code 0, commit presente
- **Su divergenza**: STOP

## Criteri di verifica finale
- [x] Build verde
- [x] Test verdi
- [x] Lint pulito sul progetto toccato
- [x] Commit locale sul branch del worktree, nessun push

## Esito
- Build 0 errori; test 269 superati, 1 ignorato (`MailboxLockSqlTests`), 0 falliti; `dotnet format` sul progetto core exit 0.
- Verifica finale non isolata (stessa sessione che ha scritto la modifica).

## Estensione del 2026-12-08 (approvata dall'utente in chat)
- [x] `errorNumbersToAdd` passa da `null` a `[0]` per coprire SQL Server spento visto da un container Linux
- [x] Build 0 errori; test 269 superati, 1 ignorato; `dotnet format` sul progetto core exit 0
- [x] Prova da container Linux verso porta chiusa: `RetryLimitExceededException` dopo 118 s; `CanConnectAsync` risponde `false` dopo 72 s

## Estensione 2: niente retry nei controlli di stato e avvio (approvata dall'utente in chat)
- File: `MailroomExecutionStrategy.cs` (nuovo), `MailroomDbContext.cs` (`SkipRetry`), `MailroomProviderExtensions.cs`, `DatabaseStartupService.cs`, `MailroomExecutionStrategyTests.cs` (nuovo)
- [x] Build 0 errori; test 271 superati, 1 ignorato; `dotnet format` sui tre progetti exit 0
- [x] API in container Linux con SQL irraggiungibile: controllo di avvio concluso in circa 14 s, poi API in ascolto in stato degradato
