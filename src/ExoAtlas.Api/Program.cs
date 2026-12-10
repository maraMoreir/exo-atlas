using System.Text.Json.Serialization;
using ExoAtlas.Api.Endpoints;
using ExoAtlas.Infrastructure;
using ExoAtlas.Infrastructure.Persistence;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilog((serviceProvider, loggerConfiguration) => loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(serviceProvider)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "ExoAtlas.Api"));

    builder.Services.ConfigureHttpJsonOptions(jsonOptions =>
    {
        jsonOptions.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        jsonOptions.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });
    builder.Services.AddProblemDetails();
    builder.Services.AddExoAtlasPersistence(builder.Configuration);
    builder.Services.AddExoAtlasReadSide(builder.Configuration);
    var corsOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? "")
        .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var corsEnabled = corsOrigins.Length > 0;
    if (corsEnabled)
    {
        builder.Services.AddCors(corsOptions => corsOptions.AddDefaultPolicy(policy =>
        {
            if (corsOrigins.Contains("*"))
                policy.AllowAnyOrigin();
            else
                policy.WithOrigins(corsOrigins);
            policy.WithMethods("GET", "POST").WithHeaders("Content-Type", "Accept");
        }));
    }
    builder.Services.AddHealthChecks().AddDbContextCheck<ExoAtlasDbContext>();

    var app = builder.Build();

    app.UseExceptionHandler();
    app.UseStatusCodePages();
    if (corsEnabled) app.UseCors();
    app.UseSerilogRequestLogging(requestLoggingOptions =>
        requestLoggingOptions.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            diagnosticContext.Set("QueryString", httpContext.Request.QueryString.Value ?? ""));

    await DatabaseInitializer.InitializeAsync(app.Services);

    app.MapHealthChecks("/health");
    app.MapExoplanetEndpoints();

    await app.RunAsync();
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "ExoAtlas API terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program;
