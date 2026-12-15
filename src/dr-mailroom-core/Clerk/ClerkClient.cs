using System.Net;
using System.Net.Http.Json;
using dr_mailroom_core.Enums;
using Microsoft.Extensions.Logging;

namespace dr_mailroom_core.Clerk;

/// <summary>
/// Client HTTP tipizzato verso dr-clerk. BaseAddress, timeout e header della chiave arrivano dalla registrazione
/// (ClerkOptions). Non rilancia mai per errori di rete o di stato: li traduce in <see cref="ClerkEnqueueOutcome.Unavailable"/>.
/// </summary>
public class ClerkClient(HttpClient httpClient, ILogger<ClerkClient> logger)
{
    /// <summary>Chiede a dr-clerk di accodare il job; l'esito dice se la richiesta si può considerare evasa.</summary>
    public virtual async Task<ClerkEnqueueOutcome> EnqueueAsync(ClerkJob job, CancellationToken cancellationToken)
    {
        try
        {
            // Chiamo dr-clerk: POST senza body sull'endpoint del job
            using var response = await httpClient.PostAsync(ClerkJobRoutes.EnqueuePath(job), content: null, cancellationToken);
            if (response.StatusCode != HttpStatusCode.Accepted)
            {
                logger.LogWarning("dr-clerk ha risposto {StatusCode} alla richiesta del job {ClerkJob}", (int)response.StatusCode, job);
                return ClerkEnqueueOutcome.Unavailable;
            }

            var run = await response.Content.ReadFromJsonAsync<ClerkJobRun>(cancellationToken);
            if (string.Equals(run?.Status, ClerkJobRoutes.QueuedStatus, StringComparison.OrdinalIgnoreCase))
            {
                logger.LogInformation("dr-clerk ha accodato il job {ClerkJob} (run {ClerkRunId})", job, run!.Id);
                return ClerkEnqueueOutcome.Queued;
            }

            logger.LogInformation(
                "Job {ClerkJob} già in stato {ClerkRunStatus} su dr-clerk (run {ClerkRunId}): si riprova al prossimo invio",
                job, run?.Status, run?.Id);
            return ClerkEnqueueOutcome.AlreadyRunning;
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // Rete, timeout o risposta illeggibile: la richiesta resta in attesa
            logger.LogWarning(ex, "dr-clerk non raggiungibile per il job {ClerkJob}", job);
            return ClerkEnqueueOutcome.Unavailable;
        }
    }

    /// <summary>Campi letti dalla risposta JobRunResponse di dr-clerk.</summary>
    private sealed record ClerkJobRun(Guid Id, string? Status);
}
