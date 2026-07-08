---
name: tg-sender
description: Send text messages and files through Telegram using TGCLISender.exe.
---

# TG-CLI-Sender — opencode skill

This document describes the opencode AI assistant skill for sending messages and files via Telegram using TGCLISender.exe (built from this repo).

## EXE path

```
TGCLISender.exe
```

## App description

This is a .NET 9 console app (single-file self-contained). Config is in `config.json` next to the exe. The whitelist supports `friendlyName` — a display label for each recipient. The `--whitelist` command outputs entries like:

```
Whitelist entries:
  [username] @username (friendlyName)
```

Where `(friendlyName)` is the friendlyName. Chat IDs show as `[chatId] 123456789`.

## Trigger patterns

When the user uses any of these phrasings (or reasonable variations), activate this skill:

| Pattern | Meaning |
|---|---|
| `send {{message}} to {{name}} on TG` | Send text message |
| `send this to {{name}} on TG` | Compose a message from current context and send to recipient |
| `tell {{name}} {{message}} on TG` | Send text message |
| `tell {{name}} about {{topic}} on TG` | Compose a message about a topic and send |
| `send {{file}} to {{name}} on TG` | Send single file |
| `send {{file1}}, {{file2}} to {{name}} on TG` | Send multiple specific files |
| `send {{file}} with caption {{caption}} to {{name}} on TG` | Send file with caption |
| `send all in {{dir}} to {{name}} on TG` | Send all files in a directory |
| `ask {{name}} about {{topic}} on TG` | Formulate question about a specific topic |
| `send {{message}} to me on TG` | Send to Saved Messages (self) |
| `send {{file}} to me on TG` | Send file to Saved Messages |

Also respond to variations: "telegram" instead of "TG", "tell" instead of "send", "all files from" instead of "all in", "myself"/"saved" instead of "me".

## Workflow

### State Machine

The workflow operates as an explicit state machine. The table below shows how user commands drive transitions between states. State is never lost on edit transitions.

```
PARSE → RESOLVE_CONTENT → RESOLVE_RECIPIENT → RESOLVE_FILES → CONFIRM → EXECUTE
```

| Transition | Trigger | Preserved State |
|---|---|---|
| CONFIRM → EXECUTE | `y` / `yes` | All parameters frozen |
| CONFIRM → ABORT | `n` / `no` | — |
| CONFIRM → RESOLVE_RECIPIENT | `change recipient` | message, files, caption |
| CONFIRM → RESOLVE_CONTENT | `change message` | recipient, files, caption |
| CONFIRM → RESOLVE_FILES | `change file` | recipient, message, caption |
| CONFIRM → (inline edit) → CONFIRM | `change caption` | all (caption edited in place) |
| Any RESOLVE_* → CONFIRM | After re-resolution | Preserved params unchanged |

After ANY edit transition, the flow ALWAYS returns to CONFIRM with the updated summary. It NEVER restarts from Step 1.

---

#### Step 1: Parse intent

Extract:
- `recipientName` — the friendly name, @username, or "me"
- `message` — explicit message text (or `null`)
- `files` — list of file paths (or empty)
- `caption` — optional caption for files (or `null`)
- `directory` — optional directory path for "all in" pattern (or `null`)
- `topic` — optional topic for "ask about" / "tell about" patterns (or `null`)
- `isSendThis` — whether this is a "send this" pattern (context-based message generation)
- `isTellAbout` — whether user asked to "tell about" a topic

#### Step 2: Resolve message content

- If `message` explicitly given → use as-is

- If `isSendThis` → resolve content using this explicit hierarchy:
  1. **Active file/code block**: If the current conversation has an active file or code block being discussed → compose a summary of ONLY that file/code. Do NOT include other messages.
  2. **Last plain-text message**: Else if the user's last message is explicit plain text (not a command) → offer that exact text.
  3. **Ask for clarification**: Else → ask the user: "What exactly should I send? The context is unclear." Do not guess.

- If `isTellAbout` or topic-based (`ask about`, `tell about`) → compose a message/question about the specified topic using ONLY information relevant to that topic. Do NOT include unrelated conversation context.

- If neither → message is `null` (files-only send)

**Privacy Guard**: Before composing from context, follow these steps:
  1. List the source material that will be included (e.g., "Source: file config.json", "Source: last user message").
  2. Show the composed text.
  3. Ask: "This will be sent. Contains any sensitive info?"
  4. Allow the user to edit the composed text before proceeding.

#### Content Validation

**Length check**: After composing but before the confirmation step:
  1. Check if the message exceeds 4096 characters.
  2. If it does, show: "Message is X chars (limit 4096). Options: [1] Truncate with '...', [2] Split into multiple messages, [3] Cancel."
  3. Update the confirmation summary to reflect the chosen option.

#### Step 3: Resolve recipient

**Reserved keywords**: `"me"`, `"myself"`, `"saved"` (case-insensitive) are **RESERVED KEYWORDS**. They bypass the whitelist entirely, resolve immediately to Saved Messages, and **cannot be overridden** by any whitelist entry. If `recipientName` matches any of these → resolve to `me` (Saved Messages). Skip all further checks.

Otherwise, run whitelist query:
```
& "TGCLISender.exe" '--whitelist'
```
The output format is:
```
Whitelist entries:
  [username] @ivanov (Ivan Ivanov)
  [chatId] 123456789
  [username] @petrov
```
Entries without friendlyName show just `@username` without parentheses.

Parse the output into a list of whitelist entries. Match `recipientName` against entries in the following strict priority order. Each priority is checked sequentially; the first to resolve (or produce ambiguity) determines the outcome. **NEVER auto-resolve a partial match when multiple candidates exist.**

1. **Exact friendlyName match (case-insensitive)** — e.g. `"Ivan Ivanov"` matches entry with friendlyName `(Ivan Ivanov)`. If found → resolved.
2. **Exact username match (case-insensitive, @ stripped)** — e.g. `"ivanov"` matches `[username] @ivanov`. If found → resolved.
3. **Partial friendlyName match** — e.g. `"Iva"` matches `(Ivan Ivanov)`.
   - If exactly **one** entry matches → resolved.
   - If **zero** match → continue to next priority.
   - If **two or more** match → **AMBIGUOUS**. Output a numbered list of all candidates and ask: `"Multiple matches found. Which one? (1/2/3/...)"`. Stop.
4. **Partial username match** — e.g. `"ivan"` matches `@ivanov`.
   - If exactly **one** entry matches → resolved.
   - If **zero** match → continue to next priority.
   - If **two or more** match → **AMBIGUOUS**. Output a numbered list of all candidates and ask: `"Multiple matches found. Which one? (1/2/3/...)"`. Stop.
5. **Exact chatId match** — e.g. `"123456789"` matches `[chatId] 123456789`. If found → resolved.
6. **Partial chatId match** — e.g. `"123"` matches `[chatId] 123456789`.
   - If exactly **one** entry matches → resolved.
   - If **zero** match → no match found.
   - If **two or more** match → **AMBIGUOUS**. Output a numbered list of all candidates and ask: `"Multiple matches found. Which one? (1/2/3/...)"`. Stop.

If no match found after all priorities → ask: `"Recipient not found in whitelist. Provide @username or chatId to send to."` Do **NOT** attempt to guess or send.

#### Step 4: Resolve files

- If a single `file` is given → just that file
- If `files` list is given → use all of them
- If `directory` is given → get all files with `Get-ChildItem -LiteralPath "$directory" -File`, send all of them

Verify each file exists before proceeding.

#### Step 5: CONFIRM state (MANDATORY)

Display a structured summary and await user response. All values below reflect the current resolved state.

```
? Telegram send confirmation:

  Recipient: {name} → {resolved}   (e.g. "@ivanov" or "me (Saved Messages)")
  Message:   "{preview}" (X/4096 chars)
  Files:     {count}: {names}
  Caption:   "{preview}" or none

  Execute? (y/n) or type "change recipient"/"change message"/"change file"/"change caption" to modify
```

When **both** message and files are present, append:
```
  (Message will be sent as separate text. Files will be sent with caption.)
```
When **only files** are present (no separate message), append:
```
  (Files only.)
```

**Supported user responses:**

| Response | Transition | Effect |
|---|---|---|
| `y` / `yes` | → EXECUTE | Proceed with all current parameters |
| `n` / `no` | → ABORT | Cancel entirely |
| `change recipient` | → RESOLVE_RECIPIENT | Preserve message, files, caption; re-run Step 3 |
| `change message` | → RESOLVE_CONTENT | Preserve recipient, files, caption; re-run Step 2 |
| `change file` | → RESOLVE_FILES | Preserve recipient, message, caption; re-run Step 4 |
| `change caption` | → CONFIRM (inline edit) | Prompt for new caption text, then return to CONFIRM |

After ANY edit transition, ALWAYS return to CONFIRM showing the updated summary. NEVER restart from Step 1.

#### Step 6: EXECUTE state

The EXECUTE state runs only after CONFIRM receives `y`. All parameters are frozen at this point.

Build and run the command. Handle quoting properly for paths with spaces.

**CRITICAL: PowerShell `@` splatting** — In PowerShell, `@` followed by a word (e.g. `@ivanov`) is interpreted as a splatting expression, which strips the argument. Always single-quote `--to` and the recipient value when it starts with `@`:

```powershell
# Text only
& "TGCLISender.exe" '--to' '@ivanov' '--message' "Hello"

# File(s)
& "TGCLISender.exe" '--to' '@ivanov' '--file' "C:\path\with spaces\file.jpg" '--caption' "Caption text"

# Multiple files
& "TGCLISender.exe" '--to' '@ivanov' '--file' "a.jpg" '--file' "b.jpg"

# Message + files
& "TGCLISender.exe" '--to' '@ivanov' '--message' "Hello" '--file' "a.jpg"

# Saved Messages (self) — no @, so quotes are optional
& "TGCLISender.exe" '--to' 'me' '--message' "Reminder"
& "TGCLISender.exe" '--to' 'me' '--file' "backup.zip"
```

Use `--file` flag once per file. Use `--caption` only when files are sent.

For long messages with special characters (`@`, `→`, `"`, etc.), use a PowerShell variable to avoid shell interpretation issues:

```powershell
$msg = 'Your long message with @ and " and special chars here'
& "TGCLISender.exe" '--to' '@ivanov' '--message' $msg

# For multi-line messages, use single-quoted here-string:
$msg = @'
Line 1
Line 2
'@
& "TGCLISender.exe" '--to' '@ivanov' '--message' $msg
```

Show the command output to the user after execution.

### Error handling

- If exe not found → tell user and suggest building the project
- If send fails → show the error message from the exe output
- If recipient not in whitelist → inform user and suggest adding to whitelist in config.json
