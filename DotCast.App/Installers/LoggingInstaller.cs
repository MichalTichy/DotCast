using DotCast.Infrastructure.IoC;
using OpenTelemetry.Logs;

namespace DotCast.App.Installers
{
    public class LoggingInstaller : IInstaller
    {
        public void Install(IServiceCollection services, IConfiguration configuration, bool isProduction)
        {
            services.AddLogging(loggingBuilder =>
            {
                if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"])
                    || !string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_LOGS_ENDPOINT"]))
                {
                    loggingBuilder.AddOpenTelemetry(options =>
                    {
                        options.IncludeFormattedMessage = true;
                        options.IncludeScopes = true;
                        options.AddOtlpExporter();
                    });
                }

                loggingBuilder.AddConsole();
                loggingBuilder.AddSystemdConsole();
            });
        }
    }
}
