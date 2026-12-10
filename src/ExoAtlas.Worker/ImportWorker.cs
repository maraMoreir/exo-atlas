using ExoAtlas.Domain.Imports;
using ExoAtlas.Infrastructure.Importing;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Worker;

/// <summary>
/// Runs the planet import and media enrichment outside of any user request: once with --once,
/// otherwise on startup and then every Import:Interval.
/// </summary>
public sealed class ImportWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<ImportOptions> options,
    IHostApplicationLifetime applicationLifetime,
    WorkerMode mode,
    ILogger<ImportWorker> logger) : BackgroundService
{
    private const int FailureExitCode = 1;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (mode.RunOnce)
        {
            var succeeded = await RunImportAsync(stoppingToken);
            if (!succeeded) Environment.ExitCode = FailureExitCode;
            applicationLifetime.StopApplication();
            return;
        }

        if (options.Value.RunOnStartup)
            await RunImportAsync(stoppingToken);

        using var timer = new PeriodicTimer(options.Value.Interval);
        logger.LogInformation("Import scheduler started, interval {Interval}", options.Value.Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await RunImportAsync(stoppingToken);
    }

    private async Task<bool> RunImportAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var orchestrator = scope.ServiceProvider.GetRequiredService<ImportOrchestrator>();
            var importRun = await orchestrator.RunAsync(cancellationToken);
            return importRun.Status != ImportStatus.Failed;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Import cancelled by shutdown");
            return false;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled error in import run");
            return false;
        }
    }
}

public sealed record WorkerMode(bool RunOnce);
