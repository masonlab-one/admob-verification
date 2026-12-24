using Microsoft.Extensions.Options;

namespace MasonLab.AdMob.Verification;

/// <summary>Refuses settings that break Google's rules for its keys.</summary>
internal sealed class AdMobVerificationOptionsValidator : IValidateOptions<AdMobVerificationOptions>
{
    public ValidateOptionsResult Validate(string? name, AdMobVerificationOptions options)
    {
        var failures = new List<string>();
        if (!options.KeysUrl.IsAbsoluteUri || options.KeysUrl.Scheme != Uri.UriSchemeHttps)
        {
            failures.Add("AdMob:KeysUrl must be an absolute https URL.");
        }

        if (options.KeyCacheDuration <= TimeSpan.Zero || options.KeyCacheDuration > TimeSpan.FromHours(24))
        {
            failures.Add("AdMob:KeyCacheDuration must be more than zero and at most 24 hours, as Google asks.");
        }

        if (options.MinRefreshInterval < TimeSpan.Zero)
        {
            failures.Add("AdMob:MinRefreshInterval must not be negative.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
