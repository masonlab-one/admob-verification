using MasonLab.AdMob.Verification;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers <see cref="AdMobVerifier"/>.</summary>
public static class AdMobVerificationServiceCollectionExtensions
{
    /// <summary>The name of the <see cref="HttpClient"/> that fetches Google's keys; configure it to add a proxy or resilience.</summary>
    public const string HttpClientName = "MasonLab.AdMob.Verification";

    /// <summary>
    /// Registers <see cref="AdMobVerifier"/>, an <see cref="AdMobKeyFetcher"/> and an <see cref="HttpAdMobKeySource"/> (a singleton, so keys are shared),
    /// with options checked at startup. Register your own <see cref="IAdMobKeySource"/> first to replace it. The clock
    /// is <see cref="TimeProvider.System"/> unless a <see cref="TimeProvider"/> is registered.
    /// </summary>
    public static IServiceCollection AddAdMobVerification(this IServiceCollection services, Action<AdMobVerificationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var options = services.AddOptions<AdMobVerificationOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        options.ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<AdMobVerificationOptions>, AdMobVerificationOptionsValidator>());
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10));
        services.TryAddSingleton(provider => new AdMobKeyFetcher(
            provider.GetRequiredService<IHttpClientFactory>(),
            provider.GetRequiredService<IOptions<AdMobVerificationOptions>>()));
        services.TryAddSingleton<IAdMobKeySource>(provider => new HttpAdMobKeySource(
            provider.GetRequiredService<AdMobKeyFetcher>(),
            provider.GetRequiredService<IOptions<AdMobVerificationOptions>>(),
            provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<AdMobVerifier>();
        return services;
    }
}
