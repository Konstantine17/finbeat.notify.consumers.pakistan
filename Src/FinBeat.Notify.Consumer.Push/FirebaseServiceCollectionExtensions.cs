using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.AspNetCore.Builder.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FinBeat.Notify.Consumer.Push.DependencyInjections;

public static class FirebaseServiceCollectionExtensions
{
    public static IServiceCollection AddFirebaseMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<FirebaseOptions>(configuration.GetSection(FirebaseOptions.SectionName));

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<FirebaseOptions>>().Value;
            if (FirebaseApp.DefaultInstance != null)
            {
                return FirebaseApp.DefaultInstance;
            }

            var appOptions = new AppOptions
            {
                Credential = ResolveCredential(options)
            };

            return FirebaseApp.Create(appOptions);
        });

        services.AddSingleton(sp => FirebaseMessaging.GetMessaging(sp.GetRequiredService<FirebaseApp>()));

        return services;
    }

    private static GoogleCredential ResolveCredential(FirebaseOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.ServiceAccountJson))
        {
            return GoogleCredential.FromJson(options.ServiceAccountJson);
        }

        return GoogleCredential.GetApplicationDefault();
    }
}
