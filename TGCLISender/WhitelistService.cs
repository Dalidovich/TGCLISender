namespace TGCLISender;

public class WhitelistService
{
    private readonly List<WhitelistEntry> _whitelist;

    public WhitelistService(List<WhitelistEntry> whitelist)
    {
        _whitelist = whitelist;
    }

    public int Count => _whitelist.Count;

    public List<WhitelistEntry> GetEntries() => _whitelist;

    public bool IsAllowed(string recipient)
    {
        if (IsSelf(recipient))
            return true;

        if (_whitelist.Count == 0)
            return false;

        return _whitelist.Any(entry => Matches(entry, recipient));
    }

    public (bool Allowed, string? Error) CheckAllowed(string recipient)
    {
        if (IsSelf(recipient))
            return (true, null);

        if (_whitelist.Count == 0)
            return (false, "Error: whitelist is empty. Add recipients in config.json");

        var allowed = _whitelist.Any(entry => Matches(entry, recipient));
        if (!allowed)
            return (false, $"Error: recipient {recipient} is not in the whitelist");

        return (true, null);
    }

    private static bool IsSelf(string recipient)
    {
        return recipient.Equals("me", StringComparison.OrdinalIgnoreCase) ||
               recipient.Equals("@me", StringComparison.OrdinalIgnoreCase);
    }

    private static bool Matches(WhitelistEntry entry, string recipient)
    {
        if (entry.Type.Equals("username", StringComparison.OrdinalIgnoreCase))
        {
            var entryUser = entry.Value.TrimStart('@').ToLowerInvariant();
            var recipUser = recipient.TrimStart('@').ToLowerInvariant();
            return entryUser == recipUser;
        }

        if (entry.Type.Equals("chatId", StringComparison.OrdinalIgnoreCase))
        {
            return entry.Value.Trim() == recipient.Trim();
        }

        return false;
    }
}
