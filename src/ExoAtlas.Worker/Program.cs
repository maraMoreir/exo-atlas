using ExoAtlas.Infrastructure;
using ExoAtlas.Infrastructure.Persistence;
using ExoAtlas.Worker;
using Serilog;

// Usage:
//   dotnet run                                    -> scheduler (full import first, then incremental every Import:Interval)
//   dotnet run -- --once                          -> single run, then exit
//   dotnet run -- --once --Import:SourceFile=x.csv -> batch import from a downloaded archive CSV
var runOnce = args.Contains("--once");
var hostArgs = args.Where(a => a != "--once").ToArray();

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();
try
{
    var builder = Host.CreateApplicationBuilder(hostArgs);
    builder.Services.AddSerilog((sp, lc) => lc
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(sp)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "ExoAtlas.Worker"));

    builder.Services.AddExoAtlasPersistence(builder.Configuration);
    builder.Services.AddExoAtlasImport(builder.Configuration);
    builder.Services.AddSingleton(new WorkerMode(runOnce));
    builder.Services.AddHostedService<ImportWorker>();

    var host = builder.Build();
    await DatabaseInitializer.InitializeAsync(host.Services);
    await host.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "ExoAtlas worker terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
