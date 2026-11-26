namespace Phineas.Infrastructure.Storage;

internal static class StorageKeys
{
    private const int KeyLength = 32;

    public static string Create() => Guid.NewGuid().ToString("N");

    public static void EnsureValid(string storageKey)
    {
        if (storageKey is not { Length: KeyLength } || !storageKey.All(IsLowerHex))
        {
            throw new ArgumentException("The storage key is invalid.", nameof(storageKey));
        }
    }

    private static bool IsLowerHex(char character) =>
        character is >= '0' and <= '9' or >= 'a' and <= 'f';
}