using System.ComponentModel.DataAnnotations;

namespace dr_mailroom_core.Configuration;

/// <summary>
/// Collegamento a dr-clerk: dove inviare le richieste di avvio dei job e con quale chiave.
/// BaseUrl vuoto = invio spento: gli allegati restano in attesa e partono quando l'invio si accende.
/// </summary>
public sealed class ClerkOptions
{
    public const string SectionName = "Mailroom:Clerk";

    /// <summary>Header della chiave API di dr-clerk (default dell'API dr-clerk).</summary>
    public const string DefaultApiKeyHeader = "X-Api-Key";

    /// <summary>Indirizzo base di dr-clerk (es. http://dr-clerk:8080 sulla rete Docker condivisa); vuoto = invio spento.</summary>
    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>Chiave API di dr-clerk: solo da variabile d'ambiente o appsettings.local.json, mai nei file committati.</summary>
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>Nome dell'header della chiave API.</summary>
    [Required]
    public string ApiKeyHeader { get; init; } = DefaultApiKeyHeader;

    /// <summary>Ogni quanti secondi si inviano le richieste in attesa (e si ritentano quelle non accolte).</summary>
    [Range(10, 3600)]
    public int DispatchIntervalSeconds { get; init; } = 60;

    /// <summary>Timeout di una singola chiamata a dr-clerk.</summary>
    [Range(1, 120)]
    public int RequestTimeoutSeconds { get; init; } = 10;

    /// <summary>True se l'invio è configurato.</summary>
    public bool IsEnabled => !string.IsNullOrWhiteSpace(BaseUrl);
}
