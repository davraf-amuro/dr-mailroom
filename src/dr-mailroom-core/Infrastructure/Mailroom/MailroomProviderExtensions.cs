using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace dr_mailroom_core.Infrastructure.Mailroom;

/// <summary>Registrazione DI del database dr-mailroom.</summary>
public static class MailroomProviderExtensions
{
    /// <summary>Nome della connection string in configurazione (valore reale solo in appsettings.local.json o ambiente).</summary>
    public const string ConnectionStringName = "MailroomDb";

    /// <summary>Tentativi massimi della execution strategy sui guasti transitori di SQL Server.</summary>
    private const int MaxRetryCount = 6;

    /// <summary>Attesa massima, in secondi, tra un tentativo e il successivo (backoff esponenziale).</summary>
    private const int MaxRetryDelaySeconds = 30;

    /// <summary>
    /// Codici da ritentare oltre a quelli che EF considera transitori. 0: connessione TCP fallita vista da un
    /// container Linux (SQL Server spento o in riavvio). È un codice generico: ritenta anche altri errori senza numero.
    /// </summary>
    private static readonly int[] _additionalTransientErrorNumbers = [0];

    /// <summary>
    /// Registra la factory del DbContext (usata da servizi singleton e job) e il DbContext scoped.
    /// I valori dei parametri SQL finiscono nei log solo se richiesto (sviluppo): i log vanno anche su Graylog.
    /// </summary>
    public static IServiceCollection AddMailroomProvider(
        this IServiceCollection services,
        IConfiguration configuration,
        bool enableSensitiveDataLogging = false)
    {
        // AddDbContextFactory registra anche MailroomDbContext come scoped
        services.AddDbContextFactory<MailroomDbContext>(options =>
        {
            options.UseSqlServer(
                configuration.GetConnectionString(ConnectionStringName),
                sql =>
                {
                    sql.MigrationsAssembly(typeof(MailroomDbContext).Assembly.GetName().Name);
                    // Ritenta le operazioni durante le brevi indisponibilità di SQL Server (es. riavvio del servizio)
                    sql.ExecutionStrategy(dependencies => new MailroomExecutionStrategy(
                        dependencies,
                        MaxRetryCount,
                        TimeSpan.FromSeconds(MaxRetryDelaySeconds),
                        _additionalTransientErrorNumbers));
                });
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
            options.EnableSensitiveDataLogging(enableSensitiveDataLogging);
            options.EnableDetailedErrors(true);
        });

        return services;
    }
}
