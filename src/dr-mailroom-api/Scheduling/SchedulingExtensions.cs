using dr_mailroom_core.Clerk;
using dr_mailroom_core.Configuration;
using dr_mailroom_core.Runs;
using Microsoft.Extensions.Options;
using Quartz;

namespace dr_mailroom_api.Scheduling;

/// <summary>Registrazione di Quartz: job schedulato da cron, purga delle cestinate da cron e job on-demand durevole.</summary>
public static class SchedulingExtensions
{
    /// <summary>Identità del trigger cron del giro schedulato.</summary>
    public const string ScheduledTriggerName = "scheduled-run-cron";

    /// <summary>Identità del trigger cron della purga delle mail cestinate.</summary>
    public const string PurgeTriggerName = "purge-trashed-messages-cron";

    /// <summary>Identità del trigger a intervallo dell'invio a dr-clerk.</summary>
    public const string ClerkDispatchTriggerName = "clerk-dispatch-interval";

    /// <summary>
    /// Registra l'invio a dr-clerk: client HTTP tipizzato (indirizzo, timeout e chiave da Mailroom:Clerk) e dispatcher.
    /// Con BaseUrl vuoto il client resta senza indirizzo: il dispatcher non lo usa.
    /// </summary>
    public static IServiceCollection AddMailroomClerk(this IServiceCollection services)
    {
        services.AddScoped<ClerkDispatcher>();

        services.AddHttpClient<ClerkClient>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<ClerkOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(options.RequestTimeoutSeconds);
            if (!options.IsEnabled)
            {
                return;
            }

            // Barra finale: i percorsi relativi dei job si accodano all'indirizzo base senza perderne l'ultimo segmento
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.DefaultRequestHeaders.Add(options.ApiKeyHeader, options.ApiKey);
        });

        return services;
    }

    /// <summary>
    /// Registra i job, i trigger cron (Mailroom:Schedule:Cron, Mailroom:Retention:PurgeCron), il servizio hosted e
    /// il dispatcher dei giri.
    /// </summary>
    public static IServiceCollection AddMailroomScheduling(this IServiceCollection services, IConfiguration configuration)
    {
        // Il cron è validato all'avvio da ScheduleOptions; qui serve già per costruire il trigger
        var cron = configuration[$"{ScheduleOptions.SectionName}:{nameof(ScheduleOptions.Cron)}"] ?? string.Empty;
        var purgeCron = configuration[$"{RetentionOptions.SectionName}:{nameof(RetentionOptions.PurgeCron)}"]
            ?? RetentionOptions.DefaultPurgeCron;

        // Assente = default di ClerkOptions; un valore non numerico ferma l'avvio, fuori intervallo lo ferma ClerkOptions
        var clerkIntervalSeconds = configuration.GetValue(
            $"{ClerkOptions.SectionName}:{nameof(ClerkOptions.DispatchIntervalSeconds)}",
            new ClerkOptions().DispatchIntervalSeconds);

        services.AddQuartz(quartz =>
        {
            quartz.AddJob<ScheduledRunJob>(job => job.WithIdentity(ScheduledRunJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(ScheduledRunJob.Key)
                .WithIdentity(ScheduledTriggerName)
                .WithSchedule(CronScheduleBuilder.Create(cron)));

            quartz.AddJob<PurgeTrashedMessagesJob>(job => job.WithIdentity(PurgeTrashedMessagesJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(PurgeTrashedMessagesJob.Key)
                .WithIdentity(PurgeTriggerName)
                .WithSchedule(CronScheduleBuilder.Create(purgeCron)));

            // Invio a dr-clerk a intervallo fisso; con l'invio spento il job esce subito
            quartz.AddJob<ClerkDispatchJob>(job => job.WithIdentity(ClerkDispatchJob.Key));
            quartz.AddTrigger(trigger => trigger
                .ForJob(ClerkDispatchJob.Key)
                .WithIdentity(ClerkDispatchTriggerName)
                .StartNow()
                .WithSimpleSchedule(schedule => schedule
                    .WithInterval(TimeSpan.FromSeconds(clerkIntervalSeconds))
                    .RepeatForever()));

            // Durevole e senza trigger: parte solo con TriggerJob dal dispatcher
            quartz.AddJob<OnDemandRunJob>(job => job.WithIdentity(OnDemandRunJob.Key).StoreDurably());
        });

        services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        services.AddSingleton<IRunDispatcher, QuartzRunDispatcher>();
        return services;
    }
}
