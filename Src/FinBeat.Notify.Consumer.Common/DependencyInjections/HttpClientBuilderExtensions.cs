using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FinBeat.Notify.Consumer.Common.DependencyInjections;

public static class HttpClientBuilderExtensions
{
    public static IHttpClientBuilder ConfigureLogging(this IHttpClientBuilder builder)
    {
        builder.Services.TryAddScoped<HttpClientLogger.HttpClientLogger>();
        return builder.RemoveAllLoggers().AddLogger<HttpClientLogger.HttpClientLogger>(wrapHandlersPipeline: true);
    }
}
