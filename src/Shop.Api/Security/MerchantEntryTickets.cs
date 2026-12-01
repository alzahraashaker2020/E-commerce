using System.Collections.Concurrent;
using System.Security.Cryptography;
namespace Shop.Api.Security;

// Short-lived handoff only; no passwords or bearer tokens in navigation URLs.
public static class MerchantEntryTickets
{
    public sealed record Entry(string StoreId, int UserId, string PasswordHash, DateTime Expires);
    private static readonly ConcurrentDictionary<string, Entry> Entries = new();
    public static string Issue(string storeId, int userId, string hash)
    {
        foreach (var item in Entries.Where(x => x.Value.Expires <= DateTime.UtcNow)) Entries.TryRemove(item.Key, out _);
        if (Entries.Count >= 10000) throw new InvalidOperationException("Sign-in capacity exceeded.");
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        Entries[code] = new(storeId, userId, hash, DateTime.UtcNow.AddMinutes(1));
        return code;
    }
    public static Entry? Consume(string code, string storeId)
    {
        if (!Entries.TryGetValue(code, out var entry) || entry.StoreId != storeId || entry.Expires <= DateTime.UtcNow) return null;
        return Entries.TryRemove(code, out var removed) ? removed : null;
    }
}
