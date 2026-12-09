using ExoAtlas.Infrastructure.Importing;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Worker;

/// <summary>
/// Periodically runs the import + media enrichment outside of any user request.
/// The first run is a full import; later runs are incremental (rows updated after the last watermark).
/// </summary>
public sealed class ImportWorker(
    IServiceScopeFactory scopes,
    IOptions<ImportOptions> options,
    IHostApplicationLifetime lifetime,
    WorkerMode mode,
    ILogger<ImportWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (mode.RunOnce)
        {
            await RunOnceAsync(stoppingToken);
            lifetime.StopApplication();
            return;
        }

        if (options.Value.RunOnStartup)
            await RunOnceAsync(stoppingToken);

        using var timer = new PeriodicTimer(options.Value.Interval);
        logger.LogInformation("Import scheduler started, interval {Interval}", options.Value.Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await RunOnceAsync(stoppingToken);
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var orchestrator = scope.ServiceProvider.GetRequiredService<ImportOrchestrator>();
            await orchestrator.RunAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            logger.LogInformation("Import cancelled by shutdown");
        }
        catch (Exception ex)
        {
            // Never let one failed run kill the scheduler.
            logger.LogError(ex, "Unhandled error in import run");
        }
    }
}

public sealed record WorkerMode(bool RunOnce);
