using System.Text.Json;

namespace TGCLISender;

public class WhitelistEntry
{
    public string Type { get; set; } = "";
    public string Value { get; set; } = "";
    public string FriendlyName { get; set; } = "";
}

public class Config
{
    public int ApiId { get; set; }
    public string ApiHash { get; set; } = "";
    public string Signature { get; set; } = "Sent via Telegram CLI Sender";
    public bool SignatureEnabled { get; set; } = true;
    public bool AllowMultipleFiles { get; set; } = true;
    public List<WhitelistEntry> Whitelist { get; set; } = new();
    public string PhoneNumber { get; set; } = "";
    public bool LoggingEnabled { get; set; } = false;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string ConfigPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");

    public static Config Load()
    {
        if (!File.Exists(ConfigPath))
        {
            var cfg = new Config();
            Save(cfg);
            return cfg;
        }
        var json = File.ReadAllText(ConfigPath);
        return JsonSerializer.Deserialize<Config>(json, JsonOptions) ?? new Config();
    }

    public static void Save(Config config)
    {
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }
}
