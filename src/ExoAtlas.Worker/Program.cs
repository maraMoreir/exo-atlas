using ExoAtlas.Infrastructure;
using ExoAtlas.Infrastructure.Persistence;
using ExoAtlas.Worker;
using Serilog;

const string RunOnceFlag = "--once";
var runOnce = args.Contains(RunOnceFlag);
var hostArgs = args.Where(argument => argument != RunOnceFlag).ToArray();

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();
try
{
    var builder = Host.CreateApplicationBuilder(hostArgs);
    builder.Services.AddSerilog((serviceProvider, loggerConfiguration) => loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(serviceProvider)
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
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "ExoAtlas worker terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
