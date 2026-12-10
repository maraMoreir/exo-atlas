using System.Text.Json.Serialization;
using ExoAtlas.Api.Endpoints;
using ExoAtlas.Infrastructure;
using ExoAtlas.Infrastructure.Persistence;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilog((sp, lc) => lc
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(sp)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "ExoAtlas.Api"));

    builder.Services.ConfigureHttpJsonOptions(o =>
    {
        o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never; // nulls are meaningful (unknown values)
    });
    builder.Services.AddProblemDetails();
    builder.Services.AddExoAtlasPersistence(builder.Configuration);
    builder.Services.AddExoAtlasReadSide(builder.Configuration);
    // CORS only when the frontend is served from another origin (e.g. a static host in production).
    // Cors:AllowedOrigins = "*" or a comma-separated list; empty = no CORS (same-origin / Vite proxy in dev).
    var corsOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? "")
        .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    if (corsOrigins.Length > 0)
        builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
        {
            if (corsOrigins.Contains("*")) p.AllowAnyOrigin(); else p.WithOrigins(corsOrigins);
            p.WithMethods("GET", "POST").WithHeaders("Content-Type", "Accept");
        }));
    builder.Services.AddHealthChecks().AddDbContextCheck<ExoAtlasDbContext>();

    var app = builder.Build();

    app.UseExceptionHandler();
    app.UseStatusCodePages();
    if (corsOrigins.Length > 0) app.UseCors();
    app.UseSerilogRequestLogging(o =>
        o.EnrichDiagnosticContext = (ctx, http) => ctx.Set("QueryString", http.Request.QueryString.Value ?? ""));

    await DatabaseInitializer.InitializeAsync(app.Services);

    app.MapHealthChecks("/health");
    app.MapExoplanetEndpoints();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "ExoAtlas API terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program;
