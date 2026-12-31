using System.Collections.Concurrent;

namespace LoanVerse.Services;

public record RefreshTokenEntry(
    string Token,
    int SubjectId,
    int? CustomerId,
    int? EmployeeId,
    string FullName,
    string Email,
    string Role,
    DateTime ExpiresAt);

// Thread-safe in-memory store for dev/ILP demo. Use PostgreSQL or Redis in production.
public class RefreshTokenStore
{
    private readonly ConcurrentDictionary<string, RefreshTokenEntry> _tokens = new();

    public void Save(RefreshTokenEntry entry)
    {
        _tokens[entry.Token] = entry;
    }

    public RefreshTokenEntry? Get(string token)
    {
        if (!_tokens.TryGetValue(token, out var entry))
        {
            return null;
        }

        if (entry.ExpiresAt <= DateTime.UtcNow)
        {
            _tokens.TryRemove(token, out _);
            return null;
        }

        return entry;
    }

    public bool Revoke(string token)
    {
        return _tokens.TryRemove(token, out _);
    }
}
