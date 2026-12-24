using System.Net;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace MasonLab.AdMob.Verification.Tests;

public sealed class HttpAdMobKeySourceTests : IDisposable
{
    private readonly Signer google = new(3335741209);
    private readonly StubHandler handler = new();
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero));
    private readonly HttpClient http;
    private readonly HttpAdMobKeySource source;

    public HttpAdMobKeySourceTests()
    {
        handler.Body = $$"""{"keys":[{"keyId":{{google.KeyId}},"pem":"-----BEGIN PUBLIC KEY-----","base64":"{{google.Base64PublicKey}}"}]}""";
        http = new HttpClient(handler);
        source = new HttpAdMobKeySource(http, Options.Create(new AdMobVerificationOptions()), clock);
    }

    public void Dispose()
    {
        source.Dispose();
        http.Dispose();
        handler.Dispose();
        google.Dispose();
    }

    [Fact]
    public async Task Fetches_googles_keys_once_and_keeps_them_for_the_cache_duration()
    {
        var keys = await source.GetKeysAsync(false, TestContext.Current.CancellationToken);
        await source.GetKeysAsync(false, TestContext.Current.CancellationToken);

        Assert.Equal(google.PublicKey, keys![google.KeyId]);
        Assert.Equal(1, handler.Requests);
        Assert.Equal(new Uri("https://gstatic.com/admob/reward/verifier-keys.json"), handler.LastUri);

        clock.Advance(TimeSpan.FromHours(6));
        await source.GetKeysAsync(false, TestContext.Current.CancellationToken);
        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task Refreshes_at_most_once_a_minute()
    {
        await source.GetKeysAsync(false, TestContext.Current.CancellationToken);
        await source.GetKeysAsync(true, TestContext.Current.CancellationToken);
        Assert.Equal(1, handler.Requests);

        clock.Advance(TimeSpan.FromMinutes(1));
        await source.GetKeysAsync(true, TestContext.Current.CancellationToken);
        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task Keeps_using_keys_younger_than_a_day_when_google_fails()
    {
        await source.GetKeysAsync(false, TestContext.Current.CancellationToken);
        handler.Status = HttpStatusCode.ServiceUnavailable;

        clock.Advance(TimeSpan.FromHours(7));
        Assert.NotNull(await source.GetKeysAsync(false, TestContext.Current.CancellationToken));

        clock.Advance(TimeSpan.FromHours(17));
        Assert.Null(await source.GetKeysAsync(false, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"keys":[]}""")]
    [InlineData("""{"other":1}""")]
    public async Task Has_no_keys_when_the_answer_is_unusable(string body)
    {
        handler.Body = body;

        Assert.Null(await source.GetKeysAsync(false, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Verifies_end_to_end_with_fetched_keys()
    {
        var result = await new AdMobVerifier(source).VerifyAsync(google.Sign(), TestContext.Current.CancellationToken);

        Assert.True(result.IsVerified);
    }
}
