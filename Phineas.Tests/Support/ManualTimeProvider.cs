using System;

namespace Phineas.Tests.Support;

public sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset utcNow;

    public ManualTimeProvider(DateTimeOffset initialTime)
    {
        utcNow = initialTime.ToUniversalTime();
    }

    public override DateTimeOffset GetUtcNow()
    {
        return utcNow;
    }

    public void Advance(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duration));
        }

        utcNow = utcNow.Add(duration);
    }
}