# Grant the reward once

_Step 3 of 6 in the [reading order](../README.md#reading-order)._

A verified callback can still arrive twice. AdMob retries when your answer is slow or not a 200, and a network
hiccup can hide a 200 you did send. Each reward has its own `TransactionId`, so make granting idempotent on it.

```csharp
if (result.IsVerified)
{
    var reward = result.Callback!;
    // In one transaction: insert the transaction id into a table with a unique index, and grant only if the insert
    // succeeded. A duplicate insert means this reward was already granted.
}
```

## Whom to reward

The `user_id` comes from the app, set on the rewarded ad before it is shown. Use an id your server issued (not an
email), and check that it names a real user before granting. `custom_data` carries anything else the app needs, such
as which feature the reward unlocks.

## Timing

`Timestamp` is when the user earned the reward. A callback can arrive minutes later after retries, so don't refuse old
timestamps too eagerly. Refusing ones far in the future is reasonable.

---

<!-- nav -->
- Previous: [Verify a callback](verify-callback.md)
- [Documentation home](../README.md)
- Next: [Google's keys](keys.md)
