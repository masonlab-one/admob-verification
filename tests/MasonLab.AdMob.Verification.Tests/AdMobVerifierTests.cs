namespace MasonLab.AdMob.Verification.Tests;

public sealed class AdMobVerifierTests : IDisposable
{
    private readonly Signer google = new(3335741209);

    public void Dispose() => google.Dispose();

    [Fact]
    public async Task Verifies_a_signed_callback_and_reads_every_field()
    {
        var verifier = new AdMobVerifier(new FixedKeySource(google));

        var result = await verifier.VerifyAsync("?" + google.Sign(), TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.Verified, result.Verdict);
        Assert.True(result.IsVerified);
        var callback = result.Callback!;
        Assert.Equal("5450213213286189855", callback.AdNetwork);
        Assert.Equal("1234567890", callback.AdUnit);
        Assert.Equal("coins", callback.RewardItem);
        Assert.Equal(10, callback.RewardAmount);
        Assert.Equal(new DateTimeOffset(2025, 12, 24, 10, 0, 0, TimeSpan.Zero), callback.Timestamp);
        Assert.Equal("123456789abcdef", callback.TransactionId);
        Assert.Equal("user-1", callback.UserId);
        Assert.Equal("order=42&plan=pro", callback.CustomData);
        Assert.Equal(3335741209, callback.KeyId);
    }

    [Fact]
    public async Task Leaves_out_the_optional_user_id_and_custom_data()
    {
        var body = "ad_network=1&ad_unit=2&reward_amount=1&reward_item=life&timestamp=1766570400000&transaction_id=t1";

        var result = await new AdMobVerifier(new FixedKeySource(google)).VerifyAsync(google.Sign(body), TestContext.Current.CancellationToken);

        Assert.True(result.IsVerified);
        Assert.Null(result.Callback!.UserId);
        Assert.Null(result.Callback.CustomData);
    }

    [Theory]
    [InlineData("reward_amount=10", "reward_amount=1000")]
    [InlineData("user_id=user-1", "user_id=user-2")]
    [InlineData("ad_network=5450213213286189855&ad_unit", "ad_unit=1234567890&ad_network")]
    public async Task Refuses_a_callback_changed_after_signing(string from, string to)
    {
        var tampered = google.Sign().Replace(from, to, StringComparison.Ordinal);

        var result = await new AdMobVerifier(new FixedKeySource(google)).VerifyAsync(tampered, TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.Invalid, result.Verdict);
        Assert.Null(result.Callback);
    }

    [Fact]
    public async Task Refuses_a_signature_from_another_key()
    {
        using var forger = new Signer(google.KeyId);

        var result = await new AdMobVerifier(new FixedKeySource(google)).VerifyAsync(forger.Sign(), TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.Invalid, result.Verdict);
    }

    [Theory]
    [InlineData("")]
    [InlineData(Signer.Body)]
    [InlineData(Signer.Body + "&key_id=1")]
    [InlineData(Signer.Body + "&signature=&key_id=1")]
    public async Task Calls_a_query_without_signature_or_key_id_not_signed(string query)
    {
        var result = await new AdMobVerifier(new FixedKeySource(google)).VerifyAsync(query, TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.NotSigned, result.Verdict);
    }

    [Fact]
    public async Task Refreshes_the_keys_once_for_an_unknown_key_id_then_refuses_it()
    {
        var keys = new FixedKeySource(google);

        var result = await new AdMobVerifier(keys).VerifyAsync(google.Sign(Signer.Body, 42), TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.Invalid, result.Verdict);
        Assert.Equal(1, keys.Refreshes);
    }

    [Fact]
    public async Task Says_the_keys_are_unavailable_rather_than_invalid_during_an_outage()
    {
        var keys = new FixedKeySource(google) { Unavailable = true };

        var result = await new AdMobVerifier(keys).VerifyAsync(google.Sign(), TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.KeysUnavailable, result.Verdict);
    }

    [Theory]
    [InlineData("&signature=not*base64&key_id=3335741209")]
    [InlineData("&signature=AAAA&key_id=abc")]
    public async Task Refuses_a_malformed_signature_or_key_id(string tail)
    {
        var result = await new AdMobVerifier(new FixedKeySource(google)).VerifyAsync(Signer.Body + tail, TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.Invalid, result.Verdict);
    }

    [Fact]
    public async Task Refuses_a_signed_callback_missing_a_required_field()
    {
        var body = "ad_network=1&ad_unit=2&reward_item=life&timestamp=1766570400000&transaction_id=t1";

        var result = await new AdMobVerifier(new FixedKeySource(google)).VerifyAsync(google.Sign(body), TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.Invalid, result.Verdict);
    }

    [Fact]
    public async Task Refuses_a_query_longer_than_the_limit_unread()
    {
        var keys = new FixedKeySource(google);
        var query = google.Sign(Signer.Body + "&padding=" + new string('x', AdMobVerifier.MaxQueryLength));

        var result = await new AdMobVerifier(keys).VerifyAsync(query, TestContext.Current.CancellationToken);

        Assert.Equal(AdMobVerdict.Invalid, result.Verdict);
        Assert.Equal(0, keys.Refreshes);
    }
}
