using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;

namespace MasonLab.AdMob.Verification.Tests;

public sealed class AdMobKeyFetcherTests : IDisposable
{
    private readonly Signer google = new(3335741209);
    private readonly StubHandler handler = new();

    public AdMobKeyFetcherTests() =>
        handler.Body = $$"""{"keys":[{"keyId":{{google.KeyId}},"base64":"{{google.Base64PublicKey}}"}]}""";

    public void Dispose()
    {
        handler.Dispose();
        google.Dispose();
    }

    [Fact]
    public async Task Fetches_every_time_it_is_asked_with_no_cache_of_its_own()
    {
        using var http = new HttpClient(handler);
        var fetcher = new AdMobKeyFetcher(http, Options.Create(new AdMobVerificationOptions()));

        var keys = await fetcher.FetchAsync(TestContext.Current.CancellationToken);
        await fetcher.FetchAsync(TestContext.Current.CancellationToken);

        Assert.Equal(google.PublicKey, keys![google.KeyId]);
        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task A_request_a_resilience_handler_refuses_or_times_out_is_a_failed_fetch()
    {
        using var http = new HttpClient(handler);
        var fetcher = new AdMobKeyFetcher(http, Options.Create(new AdMobVerificationOptions()));

        handler.Throw = new TimeoutRejectedException();
        Assert.Null(await fetcher.FetchAsync(TestContext.Current.CancellationToken));

        handler.Throw = new OperationCanceledException("A total timeout, not the caller.");
        Assert.Null(await fetcher.FetchAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_callers_own_cancellation_still_throws()
    {
        using var http = new HttpClient(handler);
        var fetcher = new AdMobKeyFetcher(http, Options.Create(new AdMobVerificationOptions()));
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fetcher.FetchAsync(cancellation.Token));
    }

    [Fact]
    public async Task Registered_it_asks_the_factory_for_the_named_client_on_each_fetch()
    {
        var services = new ServiceCollection();
        services.AddAdMobVerification();
        services.AddHttpClient(AdMobVerificationServiceCollectionExtensions.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var keys = await provider.GetRequiredService<AdMobKeyFetcher>().FetchAsync(TestContext.Current.CancellationToken);

        Assert.Equal(google.PublicKey, keys![google.KeyId]);
    }
}
