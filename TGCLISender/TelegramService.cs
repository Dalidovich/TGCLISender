using WTelegram;
using TL;
using System.Threading.Tasks;

namespace TGCLISender;

public class TelegramService : IAsyncDisposable
{
    private Client? _client;
    private readonly Config _config;
    private readonly Logger? _logger;

    public TelegramService(Config config, Logger? logger)
    {
        _config = config;
        _logger = logger;
    }

    public long UserId => _client?.UserId ?? 0;

    public static string SessionFilePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WTelegram.session");

    public bool SessionExists => File.Exists(SessionFilePath);

    public async Task Connect(bool freshSession = false)
    {
        if (freshSession)
            try { if (File.Exists(SessionFilePath)) File.Delete(SessionFilePath); } catch { }

        _client = new Client(ConfigCallback);
        await LoginIfNeeded();
    }

    private string? ConfigCallback(string what)
    {
        return what switch
        {
            "api_id" => _config.ApiId.ToString(),
            "api_hash" => _config.ApiHash,
            "session_pathname" => SessionFilePath,
            "phone_number" => _config.PhoneNumber,
            "verification_code" => Console.ReadLine(),
            _=> null
        };
    }

    public async Task<bool> LoginIfNeeded()
    {
        if (_client == null)
            throw new InvalidOperationException("Client not created. Call Connect first.");
        try
        {
            await _client.LoginUserIfNeeded();
            return true;
        }
        catch (Exception ex)
        {
            _logger?.Error($"Login error: {ex.Message}");
            return false;
        }
    }

    public bool IsAuthorized()
    {
        return _client?.UserId != 0;
    }

    public async Task<InputPeer?> ResolvePeer(string recipient)
    {
        if (_client == null)
            throw new InvalidOperationException("Client not created. Call Connect first.");

        if (recipient.Equals("me", StringComparison.OrdinalIgnoreCase) ||
            recipient.Equals("@me", StringComparison.OrdinalIgnoreCase))
        {
            return new InputPeerSelf();
        }

        if (recipient.StartsWith("@"))
        {
            var resolved = await _client.Contacts_ResolveUsername(recipient[1..]);
            return ConvertResolvedToInputPeer(resolved);
        }

        if (long.TryParse(recipient.Trim(), out var id))
        {
            var dialogs = await _client.Messages_GetAllDialogs(null);
            if (dialogs.users != null && dialogs.users.TryGetValue(id, out var user))
                return new InputPeerUser(user.id, user.access_hash);
            if (dialogs.chats != null && dialogs.chats.TryGetValue(id, out var chat))
            {
                if (chat is Channel ch)
                    return new InputPeerChannel(ch.id, ch.access_hash);
                return new InputPeerChat(id);
            }
            throw new InvalidOperationException(
                $"User/chat with ID {id} not found. " +
                "Use @username instead.");
        }

        throw new InvalidOperationException($"Invalid recipient: {recipient}");
    }

    private static InputPeer? ConvertResolvedToInputPeer(Contacts_ResolvedPeer resolved)
    {
        switch (resolved.peer)
        {
            case PeerUser pu:
                if (resolved.users != null && resolved.users.TryGetValue(pu.user_id, out var user))
                    return new InputPeerUser(user.id, user.access_hash);
                break;
            case PeerChat pc:
                return new InputPeerChat(pc.chat_id);
            case PeerChannel pch:
                if (resolved.chats != null && resolved.chats.TryGetValue(pch.channel_id, out var chat) && chat is Channel ch)
                    return new InputPeerChannel(ch.id, ch.access_hash);
                break;
        }
        return null;
    }

    public async Task<bool> SendMessage(InputPeer peer, string text)
    {
        if (_client == null)
            throw new InvalidOperationException("Client not created. Call Connect first.");

        try
        {
            await _client.SendMessageAsync(peer, text, null!, 0, null, default, default);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.Error($"Send message error: {ex.Message}");
            throw;
        }
    }

    public async Task<bool> SendFiles(InputPeer peer, List<string> filePaths, string? caption, bool forceRaw = false)
    {
        if (_client == null)
            throw new InvalidOperationException("Client not created. Call Connect first.");

        try
        {
            if (filePaths.Count == 1)
            {
                await SendSingleFile(peer, filePaths[0], caption ?? "", forceRaw);
            }
            else
            {
                await SendMediaGroup(peer, filePaths, caption ?? "", forceRaw);
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger?.Error($"Send files error: {ex.Message}");
            throw;
        }
    }

    private async Task SendSingleFile(InputPeer peer, string filePath, string caption, bool forceRaw)
    {
        if (_client == null) throw new InvalidOperationException("Client not created");

        if (forceRaw || !IsImage(filePath))
        {
            var inputFile = await _client.UploadFileAsync(filePath, null);
            var media = new InputMediaUploadedDocument
            {
                file = inputFile,
                mime_type = GetMimeType(filePath),
                attributes = [new DocumentAttributeFilename { file_name = Path.GetFileName(filePath) }]
            };
            await _client.SendMessageAsync(peer, caption, media, 0, null, default, default);
            return;
        }

        try
        {
            var photoFile = await _client.UploadFileAsync(filePath, null);
            var photoMedia = new InputMediaUploadedPhoto { file = photoFile };
            await _client.SendMessageAsync(peer, caption, photoMedia, 0, null, default, default);
        }
        catch (Exception ex) when (ex.Message.Contains("PHOTO_SAVE_FILE_INVALID"))
        {
            _logger?.Warn($"Image too large for photo mode, sending as document: {Path.GetFileName(filePath)}");
            var docFile = await _client.UploadFileAsync(filePath, null);
            var docMedia = new InputMediaUploadedDocument
            {
                file = docFile,
                mime_type = GetMimeType(filePath),
                attributes = [new DocumentAttributeFilename { file_name = Path.GetFileName(filePath) }]
            };
            await _client.SendMessageAsync(peer, caption, docMedia, 0, null, default, default);
        }
    }

    private async Task SendMediaGroup(InputPeer peer, List<string> filePaths, string caption, bool forceRaw)
    {
        if (_client == null) throw new InvalidOperationException("Client not created");

        var mediaList = new List<InputMedia>();
        foreach (var filePath in filePaths)
        {
            var inputFile = await _client.UploadFileAsync(filePath, null);

            if (forceRaw && IsImage(filePath))
            {
                mediaList.Add(new InputMediaUploadedDocument
                {
                    file = inputFile,
                    mime_type = GetMimeType(filePath),
                    attributes = [new DocumentAttributeFilename { file_name = Path.GetFileName(filePath) }]
                });
            }
            else if (IsImage(filePath))
            {
                mediaList.Add(new InputMediaUploadedPhoto { file = inputFile });
            }
            else
            {
                mediaList.Add(new InputMediaUploadedDocument
                {
                    file = inputFile,
                    mime_type = GetMimeType(filePath),
                    attributes = [new DocumentAttributeFilename { file_name = Path.GetFileName(filePath) }]
                });
            }
        }

        if (forceRaw)
        {
            await _client.SendAlbumAsync(peer, mediaList, caption, 0, null, default, false);
            return;
        }

        try
        {
            await _client.SendAlbumAsync(peer, mediaList, caption, 0, null, default, false);
        }
        catch (Exception ex) when (ex.Message.Contains("PHOTO_SAVE_FILE_INVALID"))
        {
            _logger?.Warn("Album rejected, sending files individually with auto-detection");
            foreach (var filePath in filePaths)
            {
                await SendSingleFile(peer, filePath, caption, false);
            }
        }
    }

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".tiff", ".tif"
    };

    private static bool IsImage(string filePath)
    {
        return ImageExtensions.Contains(Path.GetExtension(filePath));
    }

    private static string GetMimeType(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        return ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".tiff" or ".tif" => "image/tiff",
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".zip" => "application/zip",
            ".rar" => "application/vnd.rar",
            ".7z" => "application/x-7z-compressed",
            ".txt" => "text/plain",
            ".mp3" => "audio/mpeg",
            ".mp4" => "video/mp4",
            ".avi" => "video/x-msvideo",
            ".mov" => "video/quicktime",
            _ => "application/octet-stream"
        };
    }

    public ValueTask DisposeAsync()
    {
        if (_client != null)
        {
            try { _client.Dispose(); }
            catch { }
        }
        return ValueTask.CompletedTask;
    }
}
