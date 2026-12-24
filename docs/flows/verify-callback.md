# Verify a callback

_Step 2 of 6 in the [reading order](../README.md#reading-order)._

## What AdMob sends

```text
/admob/reward?ad_network=5450213213286189855&ad_unit=1234567890&custom_data=order%3D42&reward_amount=10
  &reward_item=coins&timestamp=1766570400000&transaction_id=123456789abcdef&user_id=user-1
  &signature=MEUCIQ...&key_id=3335741209
```

(One line in practice.) The parameters come in alphabetical order, and `signature` and `key_id` are always last.

## What is checked

1. The query is at most 4,096 characters.
2. It has a `signature` and a `key_id`, else the verdict is `NotSigned`.
3. The key id is known, after one refresh if needed. Without keys the verdict is `KeysUnavailable`.
4. The signature (URL-safe base64, DER) matches the text before `&signature=` under that key, using ECDSA P-256 and
   SHA-256.
5. The signed text holds `ad_network`, `ad_unit`, `reward_item`, a whole `reward_amount`, a `timestamp` in milliseconds
   and a `transaction_id`. `user_id` and `custom_data` are optional.

Any failure in 3 to 5 other than missing keys gives `Invalid`.

## What to answer AdMob

AdMob retries a callback that doesn't get a 200. Answer 200 for every verdict except `KeysUnavailable`: a forged or
broken callback won't get better on retry. For `KeysUnavailable` answer with a 5xx, so AdMob tries again once Google's
keys are reachable.

## The callback

```csharp
if (result.IsVerified)
{
    AdMobCallback reward = result.Callback!;
    // reward.UserId, reward.CustomData, reward.RewardItem, reward.RewardAmount,
    // reward.TransactionId, reward.Timestamp, reward.AdUnit, reward.AdNetwork, reward.KeyId
}
```

`CustomData` and `UserId` are decoded. They come from your app, so treat them as input: parse and check them before
use.

---

<!-- nav -->
- Previous: [Getting started](../getting-started.md)
- [Documentation home](../README.md)
- Next: [Grant the reward once](grant-once.md)
