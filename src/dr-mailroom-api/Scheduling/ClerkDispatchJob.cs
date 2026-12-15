using dr_mailroom_core.Clerk;
using Quartz;

namespace dr_mailroom_api.Scheduling;

/// <summary>
/// Invio periodico a dr-clerk delle richieste in attesa (Mailroom:Clerk:DispatchIntervalSeconds).
/// Un'esecuzione alla volta; non rilancia mai: una richiesta non accolta resta in attesa per lo scatto successivo.
/// </summary>
[DisallowConcurrentExecution]
public sealed class ClerkDispatchJob(ClerkDispatcher dispatcher, ILogger<ClerkDispatchJob> logger) : IJob
{
    public static readonly JobKey Key = new("clerk-dispatch", "mailroom");

    /// <summary>Invia le richieste in attesa; gli errori di database si loggano e si riprova al prossimo scatto.</summary>
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        try
        {
            await dispatcher.DispatchPendingAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Invio delle richieste a dr-clerk fallito: si riprova al prossimo scatto");
        }
    }
}
