using Azure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Graph;

namespace FinBeat.Notify.Consumer.TeamsEmail;

public static class GraphEmailServiceCollectionExtensions
{
    public static IServiceCollection AddGraphEmailSender(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GraphEmailOptions>()
            .Bind(configuration.GetSection(GraphEmailOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.TenantId), "GraphEmail:TenantId is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ClientId), "GraphEmail:ClientId is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ClientSecret), "GraphEmail:ClientSecret is required.")
            .ValidateOnStart();

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<GraphEmailOptions>>().Value;
            var credential = new ClientSecretCredential(options.TenantId, options.ClientId, options.ClientSecret);
            return new GraphServiceClient(credential, ["https://graph.microsoft.com/.default"]);
        });

        services.AddSingleton<IEmailSender, GraphEmailSender>();

        return services;
    }
}
