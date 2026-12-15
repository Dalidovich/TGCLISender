[English](README.md) | **Русский**

# Telegram CLI Sender

Консольное приложение для отправки сообщений и файлов через Telegram с использованием MTProto API. Написано на .NET 9 и WTelegramClient.

Публикуется как **Single File Self-Contained** исполняемый файл (`app.exe`). Конфигурация и сессия хранятся в `config.json` рядом с исполняемым файлом.

## Возможности

- Отправка текстовых сообщений пользователям, группам и каналам Telegram
- Отправка одного или нескольких файлов (медиагруппы)
- Автоопределение фото (изображения отправляются как фото, остальные файлы — как документы)
- Автоматический переход к отправке как документа, если изображение превышает лимиты Telegram для фото
- Поддержка «Избранного» (`--to me`)
- Добавление подписи к сообщениям/подписям к файлам
- Управление получателями через белый список
- Интерактивная авторизация с поддержкой 2FA
- Сохранение сессии между перезапусками
- Логирование в `log.txt`

## Конфигурация

При первом запуске рядом с исполняемым файлом автоматически создаётся `config.json`:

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

| Поле                | Тип   | Описание                                              |
| -------------------- | ------ | -------------------------------------------------------- |
| `apiId`              | int    | API ID с [my.telegram.org](https://my.telegram.org)   |
| `apiHash`            | string | API Hash с [my.telegram.org](https://my.telegram.org) |
| `signature`          | string | Текст, добавляемый к сообщениям, когда подпись включена      |
| `signatureEnabled`   | bool   | Добавлять подпись по умолчанию                                 |
| `phoneNumber`        | string | Номер телефона для авторизации                           |
| `allowMultipleFiles` | bool   | Разрешить отправку нескольких файлов одновременно                     |
| `whitelist`          | array  | Белый список получателей (пустой = отправка запрещена всем)         |
| `loggingEnabled`     | bool   | Записывать логи в `log.txt`                                  |

### Формат записи белого списка

```json
{ "type": "username", "value": "@ivanov", "friendlyName": "Ivan Ivanov" }
{ "type": "chatId", "value": "123456789" }
```

- `type`: `"username"` или `"chatId"`
- `value`: строка. Имена пользователей нормализуются (без учёта регистра, `@` отбрасывается).
- `friendlyName` (необязательно): отображаемая метка, показываемая в выводе `--whitelist`.

## Использование

### Авторизация

```bash
app.exe --register
```

Следуйте подсказкам, чтобы ввести код подтверждения и пароль 2FA (если включён).

### Отправка текстового сообщения

```bash
app.exe --to @ivanov --message "Hello, world!"
```

### Отправка файла

```bash
app.exe --to @ivanov --file report.pdf --caption "Monthly report"
```

### Отправка нескольких файлов (медиагруппа)

```bash
app.exe --to @petrov --file photo1.jpg --file photo2.jpg --caption "Vacation photos"
```

### Отправка без подписи

```bash
app.exe --to @ivanov --message "Secret message" --no-signature
```

### Отправка изображения без сжатия

```bash
app.exe --to @ivanov --file large_photo.png --raw
```

Если изображение превышает лимиты Telegram для фото (файл слишком большой или слишком большие размеры), оно автоматически отправляется как документ. Флаг `--raw` заставляет все изображения отправляться как документы с самого начала.

### Отправка в «Избранное»

```bash
app.exe --to me --message "Reminder"
app.exe --to me --file backup.zip
```

### Проверка статуса

```bash
app.exe --status
```

### Просмотр белого списка

```bash
app.exe --whitelist
```

### Получение справки

```bash
app.exe --help
```

## Флаги командной строки

| Флаг              | Описание                               |
| ----------------- | ----------------------------------------- |
| `--help`, `-h`    | Показать справку                                 |
| `--status`        | Показать статус конфигурации                        |
| `--whitelist`     | Показать записи белого списка                    |
| `--register`      | Авторизоваться (телефон из конфигурации/секретов)     |
| `--to @user/id`   | Получатель (`@username` или `chatId`)       |
| `--message`, `-m` | Текст сообщения                              |
| `--file`, `-f`    | Файл для отправки (можно повторять)            |
| `--caption`, `-c` | Подпись к файлу                              |
| `--no-signature`  | Отключить подпись для этой отправки           |
| `--raw`           | Отправлять изображения как документы (без сжатия) |

## Коды выхода

| Код | Значение                                         |
| ---- | ----------------------------------------------- |
| 0    | Успех                                         |
| 1    | Ошибка валидации (аргументы, конфигурация, белый список) |
| 2    | Ошибка авторизации/сессии                     |
| 3    | Ошибка отправки (сеть, Telegram API)              |
| 4    | Ошибка файловой системы                               |

## Сборка

```bash
dotnet build

# Single-file self-contained publish
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Зависимости

- [WTelegramClient](https://www.nuget.org/packages/WTelegramClient/) — клиент MTProto
- `Microsoft.Extensions.Configuration.UserSecrets` — необязательное переопределение apiId/apiHash/phoneNumber
- `System.Text.Json` — встроенный, для JSON-конфигурации

## Навык opencode

`docs/tg-sender-skill.md` содержит определение навыка AI-ассистента opencode для использования этого инструмента через естественный язык. Оно включает шаблоны триггеров, порядок определения получателя, примеры команд и правила экранирования в PowerShell.

## Лицензия

MIT
