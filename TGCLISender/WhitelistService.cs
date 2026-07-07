namespace TGCLISender;

public class WhitelistService
{
    private readonly List<WhitelistEntry> _whitelist;

    public WhitelistService(List<WhitelistEntry> whitelist)
    {
        _whitelist = whitelist;
    }

    public int Count => _whitelist.Count;

    public bool IsAllowed(string recipient)
    {
        if (recipient.Equals("me", StringComparison.OrdinalIgnoreCase) ||
            recipient.Equals("@me", StringComparison.OrdinalIgnoreCase))
            return true;

        if (_whitelist.Count == 0)
            return false;

        return _whitelist.Any(entry => Matches(entry, recipient));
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
