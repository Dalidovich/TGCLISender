**English** | [Русский](README.ru.md)

# Telegram CLI Sender

A console application for sending messages and files via Telegram using MTProto API. Built with .NET 9 and WTelegramClient.

Publish as a **Single File Self-Contained** executable (`app.exe`). Configuration and session are stored in `config.json` next to the executable.

## Features

- Send text messages to Telegram users, groups, and channels
- Send single or multiple files (media groups)
- Photo auto-detection (sends images as photos, other files as documents)
- Automatic fallback to document when image exceeds Telegram photo limits
- Saved Messages support (`--to me`)
- Signature appended to messages/captions
- Whitelist recipient control
- Interactive authorization with 2FA support
- Session persistence across restarts
- Logging to `log.txt`

## Configuration

On first run, `config.json` is auto-created next to the executable:

```json
{
  "apiId": 0,
  "apiHash": "",
  "phoneNumber": "",
  "signature": "Sent via Telegram CLI Sender",
  "signatureEnabled": true,
  "allowMultipleFiles": true,
  "whitelist": [],
  "loggingEnabled": false
}
```

| Field                | Type   | Description                                              |
| -------------------- | ------ | -------------------------------------------------------- |
| `apiId`              | int    | API ID from [my.telegram.org](https://my.telegram.org)   |
| `apiHash`            | string | API Hash from [my.telegram.org](https://my.telegram.org) |
| `signature`          | string | Text appended to messages when signature is enabled      |
| `signatureEnabled`   | bool   | Add signature by default                                 |
| `phoneNumber`        | string | Phone number for authorization                           |
| `allowMultipleFiles` | bool   | Allow sending multiple files at once                     |
| `whitelist`          | array  | Recipient whitelist (empty = all sending denied)         |
| `loggingEnabled`     | bool   | Write logs to `log.txt`                                  |

### Whitelist entry format

```json
{ "type": "username", "value": "@ivanov", "friendlyName": "Ivan Ivanov" }
{ "type": "chatId", "value": "123456789" }
```

- `type`: `"username"` or `"chatId"`
- `value`: string. Usernames are normalized (case-insensitive, `@` stripped).
- `friendlyName` (optional): display label shown in `--whitelist` output.

## Usage

### Authorization

```bash
app.exe --register
```

Follow the prompts to enter the verification code and 2FA password (if enabled).

### Send a text message

```bash
app.exe --to @ivanov --message "Hello, world!"
```

### Send a file

```bash
app.exe --to @ivanov --file report.pdf --caption "Monthly report"
```

### Send multiple files (media group)

```bash
app.exe --to @petrov --file photo1.jpg --file photo2.jpg --caption "Vacation photos"
```

### Send without signature

```bash
app.exe --to @ivanov --message "Secret message" --no-signature
```

### Send image without compression

```bash
app.exe --to @ivanov --file large_photo.png --raw
```

If an image exceeds Telegram's photo limits (file too large or dimensions too big), it is automatically sent as a document. The `--raw` flag forces all images to be sent as documents from the start.

### Send to Saved Messages

```bash
app.exe --to me --message "Reminder"
app.exe --to me --file backup.zip
```

### Check status

```bash
app.exe --status
```

### View whitelist

```bash
app.exe --whitelist
```

### Get help

```bash
app.exe --help
```

## Command-line flags

| Flag              | Description                               |
| ----------------- | ----------------------------------------- |
| `--help`, `-h`    | Show help                                 |
| `--status`        | Show config status                        |
| `--whitelist`     | Show whitelist entries                    |
| `--register`      | Authorize (phone from config/secrets)     |
| `--to @user/id`   | Recipient (`@username` or `chatId`)       |
| `--message`, `-m` | Message text                              |
| `--file`, `-f`    | File to send (can be repeated)            |
| `--caption`, `-c` | File caption                              |
| `--no-signature`  | Disable signature for this send           |
| `--raw`           | Send images as documents (no compression) |

## Exit codes

| Code | Meaning                                         |
| ---- | ----------------------------------------------- |
| 0    | Success                                         |
| 1    | Validation error (arguments, config, whitelist) |
| 2    | Authorization/session error                     |
| 3    | Send error (network, Telegram API)              |
| 4    | File system error                               |

## Build

```bash
dotnet build

# Single-file self-contained publish
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Dependencies

- [WTelegramClient](https://www.nuget.org/packages/WTelegramClient/) — MTProto client
- `Microsoft.Extensions.Configuration.UserSecrets` — optional override for apiId/apiHash/phoneNumber
- `System.Text.Json` — built-in, for JSON config

## opencode skill

`docs/tg-sender-skill.md` contains the opencode AI assistant skill definition for using this tool via natural language. It includes trigger patterns, recipient resolution workflow, command examples, and PowerShell quoting rules.

## License

MIT
