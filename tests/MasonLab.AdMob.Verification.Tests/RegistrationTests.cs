using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MasonLab.AdMob.Verification.Tests;

public sealed class RegistrationTests
{
    [Fact]
    public void Resolves_one_shared_key_source_and_the_verifier()
    {
        using var provider = new ServiceCollection().AddAdMobVerification().BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<AdMobVerifier>());
        Assert.IsType<HttpAdMobKeySource>(provider.GetRequiredService<IAdMobKeySource>());
        Assert.Same(provider.GetRequiredService<IAdMobKeySource>(), provider.GetRequiredService<IAdMobKeySource>());
    }

    [Fact]
    public void Keeps_a_key_source_registered_first()
    {
        var keys = new FixedKeySource();
        using var provider = new ServiceCollection().AddSingleton<IAdMobKeySource>(keys).AddAdMobVerification().BuildServiceProvider();

        Assert.Same(keys, provider.GetRequiredService<IAdMobKeySource>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void Refuses_a_key_cache_outside_googles_24_hours(int hours)
    {
        using var provider = new ServiceCollection()
            .AddAdMobVerification(options => options.KeyCacheDuration = TimeSpan.FromHours(hours))
            .BuildServiceProvider();

        var failure = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AdMobVerificationOptions>>().Value);
        Assert.Contains("24 hours", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Refuses_a_keys_url_that_is_not_https()
    {
        using var provider = new ServiceCollection()
            .AddAdMobVerification(options => options.KeysUrl = new Uri("http://gstatic.com/admob/reward/verifier-keys.json"))
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AdMobVerificationOptions>>().Value);
    }
}
