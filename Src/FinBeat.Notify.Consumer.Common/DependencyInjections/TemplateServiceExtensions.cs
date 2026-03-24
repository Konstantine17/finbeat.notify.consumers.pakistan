using Microsoft.Extensions.DependencyInjection;

namespace FinBeat.Notify.Consumer.Common.DependencyInjections;

using Services;

public static class TemplateServiceExtensions
{
    /// <summary>
    /// Adds the template service to the service collection.
    /// </summary>
    /// <param name="services"></param>
    /// <returns></returns>
    public static IServiceCollection AddTemplateService(this IServiceCollection services)
    {
        services.AddSingleton<ITemplateService, TemplateService>();
        return services;
    }
}
