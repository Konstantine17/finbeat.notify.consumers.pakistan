using FinBeat.Notify.Consumer.Common.Config;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinBeat.Notify.Consumer.Common.DependencyInjections;

public static class AddInfoBipConfigurationDependencyInjections
{
    public static IServiceCollection AddInfoBipConfiguration(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<InfoBipOptions>(configuration.GetSection(InfoBipOptions.SectionName));
        return services;
    }
}