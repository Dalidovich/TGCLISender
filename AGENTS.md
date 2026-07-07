# Telegram CLI Sender — Agent Instructions

## Build commands

```bash
dotnet build
dotnet build .\TGCLISender\TGCLISender.csproj
```

## Publish

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Project structure

```
TGCLISender/
├── Program.cs              # Entry point, argument parsing
├── Config.cs               # Config model, JSON load/save
├── TelegramService.cs      # WTelegramClient wrapper, auth, send
├── WhitelistService.cs     # Whitelist checking logic
├── Logger.cs               # Simple file logger
└── TGCLISender.csproj      # .NET 9 project file
```

## Conventions

- All user-facing output in English
- No code comments (per project convention)
- Use `System.Text.Json` for config serialization (camelCase naming policy)
- Session stored in `config.json` as base64 string
- Use WTelegramClient v4 constructor: `Client(Func<string,string>, byte[], Action<byte[]>)`

## Dependencies

- `WTelegramClient` v4.x — MTProto client for Telegram API
- `Microsoft.Extensions.Configuration.UserSecrets` — User Secrets for apiId/apiHash
- `System.Text.Json` — built-in JSON

## User Secrets

`apiId`, `apiHash`, and `phoneNumber` can be set via User Secrets (override `config.json`):
```bash
dotnet user-secrets set "apiId" "12345678"
dotnet user-secrets set "apiHash" "abcdef1234567890abcdef1234567890"
dotnet user-secrets set "phoneNumber" "+79991234567"
```

## Verification

Run `dotnet build` to verify compilation (0 errors, 0 warnings).
Test with `--help` and `--status` flags (no Telegram connection needed).
