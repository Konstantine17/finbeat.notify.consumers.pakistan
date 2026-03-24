using LMS.Platform.Common.Libraries.Observability;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinBeat.Notify.Consumer.Common.DependencyInjections;

public static class LoggingDependencyInjections
{
    /// <summary>
    /// Configures logging and tracing for the application.
    /// </summary>
    /// <param name="builder">The host application builder</param>
    /// <param name="serviceName">The name of the service to be used in the resource builder</param>
    /// <returns></returns>
    public static IHostApplicationBuilder ConfigureLoggingAndTracing(
        this IHostApplicationBuilder builder, string serviceName
    )
    {
        builder.Logging.AddSimpleConsole();
        builder.Services.AddObservabilityFromConfiguration(builder.Configuration);

        return builder;
    }
}
