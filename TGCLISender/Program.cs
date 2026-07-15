using Microsoft.Extensions.Configuration;

namespace TGCLISender;

class Program
{
    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        var config = Config.Load();
#if DEBUG
        try
        {
            var secretsConfig = new ConfigurationBuilder()
                .AddUserSecrets<Program>()
                .Build();
            var secretsApiId = secretsConfig["apiId"];
            var secretsApiHash = secretsConfig["apiHash"];
            var secretsPhone = secretsConfig["phoneNumber"];
            if (!string.IsNullOrEmpty(secretsApiId) && int.TryParse(secretsApiId, out var apiId))
                config.ApiId = apiId;
            if (!string.IsNullOrEmpty(secretsApiHash))
                config.ApiHash = secretsApiHash;
            if (!string.IsNullOrEmpty(secretsPhone))
                config.PhoneNumber = secretsPhone;
        }
        catch { }
#endif
        if (!File.Exists(Config.ConfigPath))
        {
            Console.WriteLine("Created config.json. Fill in apiId and apiHash");
        }

        var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt");
        var logger = new Logger(logPath, config.LoggingEnabled);
        logger.Info("Application started");

        if (args.Length == 0 || HasFlag(args, "--help", "-h"))
        {
            ShowHelp();
            return 0;
        }

        if (HasFlag(args, "--status"))
        {
            ShowStatus(config);
            return 0;
        }

        if (HasFlag(args, "--register"))
        {
            if (string.IsNullOrEmpty(config.PhoneNumber))
            {
                Console.Error.WriteLine("Error: set phoneNumber in config.json or 'dotnet user-secrets set phoneNumber'");
                return 1;
            }
            return await Register(config, logger, config.PhoneNumber);
        }

        if (HasFlag(args, "--whitelist"))
        {
            ShowWhitelist(config);
            return 0;
        }

        return await SendMode(config, logger, args);
    }

    static async Task<int> Register(Config config, Logger logger, string phone)
    {
        if (config.ApiId == 0 || string.IsNullOrEmpty(config.ApiHash))
        {
            Console.Error.WriteLine("Error: fill in apiId and apiHash (config.json or 'dotnet user-secrets set')");
            return 1;
        }

        if (File.Exists(TelegramService.SessionFilePath))
        {
            Console.Write("Already authorized. Overwrite? (y/n): ");
            var response = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (response != "y" && response != "yes")
            {
                Console.WriteLine("Cancelled");
                return 0;
            }
            try { if (File.Exists(TelegramService.SessionFilePath)) File.Delete(TelegramService.SessionFilePath); } catch { }
        }

        var telegram = new TelegramService(config, logger);
        try
        {
            await telegram.Connect(freshSession: true);
            logger.Info("Starting login flow...");
            Console.WriteLine("Starting login flow...");

            var success = await telegram.LoginIfNeeded();
            if (success)
            {
                logger.Info("Authorization successful");
                Console.WriteLine("Authorization successful");
                return 0;
            }
            return 2;
        }
        catch (Exception ex)
        {
            logger.Error($"Authorization error: {ex.Message}");
            Console.Error.WriteLine($"Authorization error: {ex.Message}");
            return 2;
        }
        finally
        {
            await telegram.DisposeAsync();
        }
    }

    static async Task<int> SendMode(Config config, Logger logger, string[] args)
    {
        var to = GetArgValue(args, "--to");
        if (string.IsNullOrEmpty(to))
        {
            Console.Error.WriteLine("Error: specify recipient (--to)");
            return 1;
        }

        if (config.ApiId == 0 || string.IsNullOrEmpty(config.ApiHash))
        {
            Console.Error.WriteLine("Error: fill in apiId and apiHash (config.json or 'dotnet user-secrets set')");
            return 1;
        }

        if (!File.Exists(TelegramService.SessionFilePath))
        {
            Console.Error.WriteLine("Error: authorization required. Run: app.exe --register");
            return 2;
        }

        var message = GetArgValue(args, "--message", "-m");
        var files = GetAllArgValues(args, "--file", "-f");
        var caption = GetArgValue(args, "--caption", "-c");
        var noSignature = HasFlag(args, "--no-signature");
        var raw = HasFlag(args, "--raw");

        if (string.IsNullOrEmpty(message) && files.Count == 0)
        {
            Console.Error.WriteLine("Error: specify --message or --file");
            return 1;
        }

        var whitelistService = new WhitelistService(config.Whitelist);
        var (allowed, error) = whitelistService.CheckAllowed(to);
        if (!allowed)
        {
            Console.Error.WriteLine(error);
            return 1;
        }

        foreach (var file in files)
        {
            if (!File.Exists(file))
            {
                Console.Error.WriteLine($"Error: file not found: {file}");
                return 4;
            }
        }

        if (files.Count > 1 && !config.AllowMultipleFiles)
        {
            Console.Error.WriteLine("Error: multiple file sending is disabled in config");
            return 1;
        }

        var telegram = new TelegramService(config, logger);
        try
        {
            await telegram.Connect();
            logger.Info("Connecting to Telegram");

            logger.Info("Authorization: Yes");
            var peer = await telegram.ResolvePeer(to);
            if (peer == null)
            {
                Console.Error.WriteLine("Error: could not resolve recipient");
                return 1;
            }

            string? finalMessage = null;
            if (!string.IsNullOrEmpty(message))
            {
                finalMessage = message;
                if (config.SignatureEnabled && !noSignature)
                    finalMessage = $"{finalMessage}\n\n{config.Signature}";
            }

            string? finalCaption = null;
            if (!string.IsNullOrEmpty(caption))
            {
                finalCaption = caption;
                if (config.SignatureEnabled && !noSignature)
                    finalCaption = $"{finalCaption}\n\n{config.Signature}";
            }
            else if (config.SignatureEnabled && !noSignature && files.Count > 0)
            {
                finalCaption = config.Signature;
            }

            if (!string.IsNullOrEmpty(finalMessage))
            {
                logger.Info($"Sending message to {to}");
                await telegram.SendMessage(peer, finalMessage);
                logger.Info($"Message sent to {to}");
                Console.WriteLine("Message sent");
            }

            if (files.Count > 0)
            {
                logger.Info($"Sending files to {to}");
                await telegram.SendFiles(peer, files, finalCaption ?? "", raw);
                logger.Info($"Files sent to {to}");
                Console.WriteLine("Files sent");
            }

            return 0;
        }
        catch (Exception ex)
        {
            logger.Error($"Error: {ex.Message}");
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 3;
        }
        finally
        {
            await telegram.DisposeAsync();
        }
    }

    static void ShowHelp()
    {
        Console.WriteLine("Telegram CLI Sender v1.0");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  app.exe --help                                         Show help");
        Console.WriteLine("  app.exe --status                                       Show config status");
        Console.WriteLine("  app.exe --whitelist                                    Show whitelist entries");
        Console.WriteLine("  app.exe --register                                     Authorization (phone from config/secrets)");
        Console.WriteLine("  app.exe --to <chatId/@userName> --message <\"text\">    Send message");
        Console.WriteLine("  app.exe --to <chatId/@userName> --file <path>          Send file");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --help, -h                      Show help");
        Console.WriteLine("  --status                        Config status");
        Console.WriteLine("  --whitelist                     Show whitelist entries");
        Console.WriteLine("  --register                      Authorize (phone from config.json or User Secrets)");
        Console.WriteLine("  --to <chatId/@userName>         Recipient (@username or chatId)");
        Console.WriteLine("  --message, -m <text>            Message text");
        Console.WriteLine("  --file, -f <path>               File to send (can be specified multiple times)");
        Console.WriteLine("  --caption, -c <text>            File caption");
        Console.WriteLine("  --no-signature                  Disable signature for this send");
        Console.WriteLine("  --raw                           Send images as documents (no compression)");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  app.exe --register");
        Console.WriteLine("  app.exe --to <chatId/@userName> --message <\"Hello!\">");
        Console.WriteLine("  app.exe --to <chatId/@userName> --file <path> --caption <\"Report\">");
        Console.WriteLine("  app.exe --to <chatId/@userName> --message <\"Note to self\">");
        Console.WriteLine("  app.exe --status");
    }

    static void ShowStatus(Config config)
    {
        Console.WriteLine("Status:");
        Console.WriteLine($"  Authorization: {(File.Exists(TelegramService.SessionFilePath) ? "Yes" : "No")}");
        Console.WriteLine($"  Whitelist entries: {config.Whitelist.Count}");
        Console.WriteLine($"  Signature: {(config.SignatureEnabled ? "Enabled" : "Disabled")}");
        Console.WriteLine($"  Multiple files: {(config.AllowMultipleFiles ? "Allowed" : "Denied")}");
        Console.WriteLine($"  Logging: {(config.LoggingEnabled ? "Enabled" : "Disabled")}");
        Console.WriteLine($"  apiId: {(config.ApiId == 0 ? "not set" : "set")}");
        Console.WriteLine($"  apiHash: {(string.IsNullOrEmpty(config.ApiHash) ? "not set" : "set")}");
        Console.WriteLine($"  Phone: {(string.IsNullOrEmpty(config.PhoneNumber) ? "not set" : "set")}");
    }

    static void ShowWhitelist(Config config)
    {
        var whitelistService = new WhitelistService(config.Whitelist);
        var entries = whitelistService.GetEntries();
        if (entries.Count == 0)
        {
            Console.WriteLine("Whitelist is empty");
            return;
        }
        Console.WriteLine("Whitelist entries:");
        foreach (var entry in entries)
        {
            var name = string.IsNullOrEmpty(entry.FriendlyName) ? "" : $" ({entry.FriendlyName})";
            Console.WriteLine($"  [{entry.Type}] {entry.Value}{name}");
        }
    }

    static bool HasFlag(string[] args, params string[] flags)
    {
        return args.Any(a => flags.Contains(a, StringComparer.OrdinalIgnoreCase));
    }

    static string? GetArgValue(string[] args, params string[] names)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (names.Contains(args[i], StringComparer.OrdinalIgnoreCase))
                return args[i + 1];
        }
        return null;
    }

    static List<string> GetAllArgValues(string[] args, params string[] names)
    {
        var result = new List<string>();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (names.Contains(args[i], StringComparer.OrdinalIgnoreCase))
                result.Add(args[i + 1]);
        }
        return result;
    }
}
