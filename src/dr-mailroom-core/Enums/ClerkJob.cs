namespace dr_mailroom_core.Enums;

/// <summary>
/// Job di estrazione di dr-clerk che un filtro avvia quando salva allegati nuovi.
/// Il triage di dr-clerk è escluso: riconosce i file ma non estrae dati.
/// </summary>
public enum ClerkJob
{
    BustePaga,
    Cu,
    Bollette,
    Fatture,
}
