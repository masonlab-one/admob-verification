namespace MasonLab.AdMob.Verification;

/// <summary>A verified rewarded-ad callback.</summary>
/// <param name="AdNetwork">The ad source that served the ad (<c>ad_network</c>).</param>
/// <param name="AdUnit">The AdMob ad unit id (<c>ad_unit</c>).</param>
/// <param name="RewardItem">The reward's name, as set on the ad unit (<c>reward_item</c>).</param>
/// <param name="RewardAmount">The reward's amount (<c>reward_amount</c>).</param>
/// <param name="Timestamp">When the user earned the reward (<c>timestamp</c>, milliseconds since the epoch).</param>
/// <param name="TransactionId">Unique per reward; AdMob may send the same callback again, so grant once per id (<c>transaction_id</c>).</param>
/// <param name="UserId">The user id the app set on the ad, if any (<c>user_id</c>).</param>
/// <param name="CustomData">The custom data the app set on the ad, if any (<c>custom_data</c>).</param>
/// <param name="KeyId">The id of the Google key that signed it (<c>key_id</c>).</param>
public sealed record AdMobCallback(
    string AdNetwork,
    string AdUnit,
    string RewardItem,
    int RewardAmount,
    DateTimeOffset Timestamp,
    string TransactionId,
    string? UserId,
    string? CustomData,
    long KeyId);
