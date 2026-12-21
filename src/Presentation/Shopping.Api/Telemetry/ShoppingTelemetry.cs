using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Shopping.Api.Telemetry;

/// <summary>
/// OpenTelemetry setup for the API: logs, traces and metrics, written to the console.
/// </summary>
/// <remarks>
/// Configuration (section <c>Telemetry</c>):
/// <list type="bullet">
/// <item><c>ConsoleExporter</c>: write logs, traces and metrics to the console with the OpenTelemetry
/// console exporter. When on, the default ASP.NET console logger is removed so each log appears once.</item>
/// </list>
/// The standard OTEL_* environment variables also apply, for example OTEL_SERVICE_NAME, or
/// OTEL_METRIC_EXPORT_INTERVAL (milliseconds, default 60000) to print metrics more often.
/// </remarks>
public static class ShoppingTelemetry
{
    public const string ServiceName = "Shopping.Api";
    public const string ConsoleExporterKey = "Telemetry:ConsoleExporter";

    // Marten and Npgsql publish their own ActivitySource and Meter; no extra package is needed.
    private static readonly string[] DataSources = ["Marten", "Npgsql"];

    public static WebApplicationBuilder AddShoppingTelemetry(this WebApplicationBuilder builder)
    {
        var useConsole = builder.Configuration.GetValue(ConsoleExporterKey, false);

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
            if (useConsole)
            {
                logging.AddConsoleExporter();
            }
        });

        if (useConsole)
        {
            builder.Logging.RemoveConsoleLoggerProvider();
        }

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(ServiceName, serviceVersion: typeof(ShoppingTelemetry).Assembly.GetName().Version?.ToString())
                .AddAttributes([new("deployment.environment.name", builder.Environment.EnvironmentName)]))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                        // Swagger UI and its assets are noise in the traces.
                        options.Filter = context => !context.Request.Path.StartsWithSegments("/swagger"))
                    .AddHttpClientInstrumentation()
                    .AddSource(DataSources);
                if (useConsole)
                {
                    tracing.AddConsoleExporter();
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(DataSources);
                if (useConsole)
                {
                    metrics.AddConsoleExporter();
                }
            });

        return builder;
    }

    private static void RemoveConsoleLoggerProvider(this ILoggingBuilder logging)
    {
        var console = logging.Services.FirstOrDefault(d =>
            d.ServiceType == typeof(ILoggerProvider)
            && d.ImplementationType == typeof(Microsoft.Extensions.Logging.Console.ConsoleLoggerProvider));
        if (console is not null)
        {
            logging.Services.Remove(console);
        }
    }
}
