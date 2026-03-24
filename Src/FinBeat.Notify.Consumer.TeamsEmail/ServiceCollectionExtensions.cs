using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinBeat.Notify.Consumer.TeamsEmail;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTeamsWebhookSender(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<WebhookOptions>(configuration.GetSection("TeamsWebhook"));

        services.AddHttpClient();
        services.AddSingleton<ITeamsWebhookSender, TeamsWebhookSender>();

        return services;
    }
}
