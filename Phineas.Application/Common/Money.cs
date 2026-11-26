namespace Phineas.Application.Common;

public static class Money
{
    public static long ToCents(decimal amount) =>
        (long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);
}