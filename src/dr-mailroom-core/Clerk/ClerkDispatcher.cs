using dr_mailroom_core.Configuration;
using dr_mailroom_core.Infrastructure.Mailroom;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace dr_mailroom_core.Clerk;

/// <summary>
/// Invia a dr-clerk le richieste in attesa, una per job: i job di dr-clerk leggono tutta la cartella allegati,
/// quindi un solo accodamento copre tutti gli allegati del job. Una richiesta si chiude solo quando dr-clerk
/// mette in coda un run non ancora partito; altrimenti resta in attesa e si ritenta all'invio successivo.
/// </summary>
public class ClerkDispatcher(
    AttachmentProvider attachmentProvider,
    ClerkClient clerkClient,
    IOptions<ClerkOptions> options,
    ILogger<ClerkDispatcher> logger)
{
    /// <summary>Un giro di invio; ritorna quante richieste (job) sono state accolte.</summary>
    public async Task<int> DispatchPendingAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.IsEnabled)
        {
            return 0;
        }

        // Leggo da DB le richieste in attesa, una per job
        var pending = await attachmentProvider.GetPendingClerkJobsAsync(cancellationToken);

        // In serie, non in parallelo: al massimo quattro job, e dr-clerk li esegue comunque uno alla volta con un solo worker
        var accepted = 0;
        foreach (var request in pending)
        {
            var outcome = await clerkClient.EnqueueAsync(request.Job, cancellationToken);
            if (outcome != ClerkEnqueueOutcome.Queued)
            {
                continue;
            }

            var marked = await attachmentProvider.MarkClerkNotifiedAsync(
                request.Job, request.MaxAttachmentId, DateTime.UtcNow, cancellationToken);
            logger.LogInformation("Job {ClerkJob} accodato su dr-clerk per {AttachmentCount} allegati", request.Job, marked);
            accepted++;
        }

        return accepted;
    }
}
