using dr_mailroom_core.Enums;

namespace dr_mailroom_core.Clerk;

/// <summary>Rotte dell'API di dr-clerk usate da dr-mailroom: fonte unica dei segmenti dei job.</summary>
public static class ClerkJobRoutes
{
    /// <summary>Percorso, relativo a BaseUrl, sotto cui stanno gli endpoint di accodamento dei job.</summary>
    public const string JobsPath = "api/v1/jobs/";

    /// <summary>Stato del run di dr-clerk che garantisce la lettura degli allegati già salvati: non è ancora partito.</summary>
    public const string QueuedStatus = "Queued";

    /// <summary>Segmento di rotta del job in dr-clerk (es. BustePaga → buste-paga).</summary>
    public static string Segment(ClerkJob job) => job switch
    {
        ClerkJob.BustePaga => "buste-paga",
        ClerkJob.Cu => "cu",
        ClerkJob.Bollette => "bollette",
        ClerkJob.Fatture => "fatture",
        _ => throw new ArgumentOutOfRangeException(nameof(job), job, "Job di dr-clerk non mappato"),
    };

    /// <summary>Percorso relativo dell'endpoint di accodamento del job.</summary>
    public static string EnqueuePath(ClerkJob job) => JobsPath + Segment(job);
}
