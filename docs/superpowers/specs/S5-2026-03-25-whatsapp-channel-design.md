# S5 -- WhatsApp Channel Design Specification

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Architecture](#architecture)
  - [Service Topology](#service-topology)
  - [Layer Sharing](#layer-sharing)
  - [Data Flow Diagram](#data-flow-diagram)
- [Webhook Contract](#webhook-contract)
  - [GET /webhook -- Verification Handshake](#get-webhook----verification-handshake)
  - [POST /webhook -- Inbound Message Processing](#post-webhook----inbound-message-processing)
  - [Inbound Payload Structure](#inbound-payload-structure)
  - [Processing Pipeline](#processing-pipeline)
- [Conversation Engine](#conversation-engine)
  - [Flow Registry](#flow-registry)
  - [Data Contracts](#data-contracts)
  - [Routing Rules](#routing-rules)
- [Interactive Message Patterns](#interactive-message-patterns)
  - [Pattern 1: Reply Buttons](#pattern-1-reply-buttons)
  - [Pattern 2: List Message](#pattern-2-list-message)
  - [Pattern 3: Text Input](#pattern-3-text-input)
  - [Fallback Handling](#fallback-handling)
- [Conversation Flows (Phase 1)](#conversation-flows-phase-1)
  - [Main Menu Flow](#main-menu-flow)
  - [Goal Progress Flow](#goal-progress-flow)
  - [PIN Setup Flow](#pin-setup-flow)
  - [Future Flows](#future-flows)
- [PIN Authentication](#pin-authentication)
  - [Hashing Algorithm](#hashing-algorithm)
  - [Verification Process](#verification-process)
  - [Lockout Policy](#lockout-policy)
  - [First-Time PIN Setup](#first-time-pin-setup)
  - [Employee PIN Fields](#employee-pin-fields)
- [HR Admin WhatsApp Management](#hr-admin-whatsapp-management)
  - [Visible Fields](#visible-fields)
  - [Actions](#actions)
- [Session Management](#session-management)
  - [ConversationSession Entity](#conversationsession-entity)
  - [MessageLog Entity](#messagelog-entity)
  - [Session Lifecycle](#session-lifecycle)
  - [Upsert Pattern](#upsert-pattern)
- [Outbound Messages](#outbound-messages)
  - [WhatsApp API Client](#whatsapp-api-client)
  - [Request Format](#request-format)
- [Configuration](#configuration)
  - [Application Settings Structure](#application-settings-structure)
  - [Service Registration](#service-registration)
- [Development and Testing Setup](#development-and-testing-setup)
  - [Step 1 -- Meta Developer Account Setup](#step-1----meta-developer-account-setup)
  - [Step 2 -- Configure PMS WhatsApp Service](#step-2----configure-pms-whatsapp-service)
  - [Step 3 -- Start the WhatsApp Service](#step-3----start-the-whatsapp-service)
  - [Step 4 -- ngrok Tunnel Setup](#step-4----ngrok-tunnel-setup)
  - [Step 5 -- Configure Meta Webhook](#step-5----configure-meta-webhook)
  - [Step 6 -- Test End-to-End](#step-6----test-end-to-end)
  - [Step 7 -- Troubleshooting](#step-7----troubleshooting)
- [Security Considerations](#security-considerations)
  - [Token Management](#token-management)
  - [PIN Security](#pin-security)
  - [Webhook Resilience](#webhook-resilience)
  - [Production Deployment](#production-deployment)

---

## Version History

[^ toc](#table-of-contents)

| Version | Date       | Summary                                           |
|---------|------------|---------------------------------------------------|
| 1.0     | 2026-03-25 | Initial spec based on Phase 1 implementation      |
| 1.1     | 2026-03-25 | Added [HR Admin WhatsApp Management](#hr-admin-whatsapp-management) section -- web UI access management via Employee detail form, Reset PIN and Unlock API endpoints |
| 1.2     | 2026-03-25 | Added conversation flow map diagram (PNG + interactive HTML) to [Conversation Flows (Phase 1)](#conversation-flows-phase-1) section. Diagrams stored in S5-whatsapp-channel/ subdirectory. |
| 1.3     | 2026-03-25 | Added [Interactive Message Patterns](#interactive-message-patterns) section -- three reusable WhatsApp message patterns (Reply Buttons, List Message, Text Input) with API payload structures and fallback handling |

---

## Overview

[^ toc](#table-of-contents)

The WhatsApp channel serves the 80% blue-collar workforce who do not use the web app. It is a separate deployable ASP.NET Core service (`PMS.WhatsApp`) that receives webhooks from the WhatsApp Cloud API, routes conversations through a flow engine, and sends responses back via the Facebook Graph API.

PIN-based authentication (4-digit) secures access. Every employee is identified by their phone number, and every message -- inbound and outbound -- is logged for audit.

The WhatsApp service is a first-class channel alongside the web app. It shares the same Domain, Application, and Infrastructure layers as the main API, ensuring consistent business logic across channels.

---

## Architecture

[^ toc](#table-of-contents)

### Service Topology

[^ toc](#table-of-contents)

PMS.WhatsApp is a standalone ASP.NET Core service, separate from PMS.Api. It runs as its own process with its own HTTP listener. In production, both services share the same PostgreSQL database.

```
PMS.Api (port 5191)          PMS.WhatsApp (port 5000)
     |                              |
     +--------- shared -------------+
     |                              |
  PMS.Application                PMS.Application
  PMS.Infrastructure             PMS.Infrastructure
  PMS.Domain                     PMS.Domain
```

### Layer Sharing

[^ toc](#table-of-contents)

The WhatsApp service references the shared layers directly:

- **Domain** -- Entities (Employee, ConversationSession, MessageLog), enums (SessionStatus, MessageDirection)
- **Application** -- Query handlers (e.g., ListGoalsQueryHandler) used by conversation flows
- **Infrastructure** -- PmsDbContext, service registrations via `AddInfrastructure()`

The WhatsApp service does NOT go through the PMS.Api HTTP endpoints. It accesses Application-layer handlers directly. This is the one exception to the "all clients through API" rule -- the WhatsApp service is itself a presentation layer, equivalent to the API.

### Data Flow Diagram

[^ toc](#table-of-contents)

Complete message lifecycle from user to response:

```
User's Phone (WhatsApp)
  --> WhatsApp Cloud API (Meta servers)
  --> ngrok tunnel (development only)
  --> PMS.WhatsApp service (port 5000)
  --> WebhookController.Receive()
  --> Find employee by phone number
  --> Upsert ConversationSession
  --> Log inbound MessageLog
  --> Check PIN auth (first-time setup if needed)
  --> ConversationEngine.ProcessAsync()
  --> IConversationFlow.HandleAsync()
  --> ConversationResponse
  --> WhatsAppApiClient.SendTextMessageAsync()
  --> Facebook Graph API v18.0
  --> WhatsApp Cloud API
  --> User's Phone
```

---

## Webhook Contract

[^ toc](#table-of-contents)

The service exposes a single endpoint at `/webhook` that handles both verification and inbound messages.

### GET /webhook -- Verification Handshake

[^ toc](#table-of-contents)

When Meta configures the webhook, it sends a GET request to verify ownership.

**Query parameters:**

| Parameter         | Description                                    |
|-------------------|------------------------------------------------|
| hub.mode          | Always "subscribe" for verification            |
| hub.verify_token  | Must match the token configured in the service |
| hub.challenge     | A string the service must echo back            |

**Behavior:**

- If `hub.mode` is "subscribe", return 200 OK with the `hub.challenge` value as the response body.
- Otherwise, return 403 Forbidden.

Note: The current implementation does not validate `hub.verify_token` against the configured token -- it only checks that `hub.mode` equals "subscribe". This is acceptable for development but should be tightened for production.

### POST /webhook -- Inbound Message Processing

[^ toc](#table-of-contents)

All inbound messages arrive as POST requests with a JSON payload from the WhatsApp Cloud API.

**Critical rule:** Always return 200 OK, regardless of whether processing succeeds or fails. WhatsApp retries on non-200 responses, which can cause duplicate message processing and retry storms.

The controller wraps the entire processing pipeline in a try/catch that swallows exceptions and still returns 200.

### Inbound Payload Structure

[^ toc](#table-of-contents)

The WhatsApp Cloud API sends messages in a nested structure. The service extracts the relevant fields:

```
{
  "entry": [
    {
      "changes": [
        {
          "value": {
            "messages": [
              {
                "from": "27821234567",     // sender phone number
                "text": {
                  "body": "1"             // message text
                }
              }
            ]
          }
        }
      ]
    }
  ]
}
```

The service reads:
- `entry[0].changes[0].value.messages[0].from` -- the sender's phone number
- `entry[0].changes[0].value.messages[0].text.body` -- the message text

Currently only text messages are supported. Other message types (images, voice notes, locations) are not handled and will cause the processing to fail silently (caught by the try/catch, 200 returned).

### Processing Pipeline

[^ toc](#table-of-contents)

The POST handler follows this exact sequence:

1. Parse the phone number and message text from the payload
2. Look up the employee by phone number (via PinAuthService)
3. If no employee found, send "not registered" message and return
4. Find or create an active ConversationSession for this phone number
5. Log the inbound message as a MessageLog entry
6. Save to database (session + message log)
7. If the employee has no PIN set up, redirect to PIN setup flow and return
8. Build a ConversationContext and pass to the ConversationEngine
9. Send the engine's response back via WhatsAppApiClient

---

## Conversation Engine

[^ toc](#table-of-contents)

The ConversationEngine is the central router that dispatches messages to the correct conversation flow.

### Flow Registry

[^ toc](#table-of-contents)

The engine receives all registered `IConversationFlow` implementations via dependency injection and builds an in-memory dictionary keyed by each flow's `FlowId` string.

Flows are registered in `Program.cs` as scoped services:

- `MainMenuFlow` (flow ID: "main-menu")
- `GoalProgressFlow` (flow ID: "goal-progress")

### Data Contracts

[^ toc](#table-of-contents)

**ConversationContext** -- input to every flow:

| Field         | Type    | Description                                         |
|---------------|---------|-----------------------------------------------------|
| EmployeeId    | Guid    | The authenticated employee's ID                     |
| PhoneNumber   | string  | The sender's phone number                           |
| CurrentFlowId | string? | The flow the session is currently in (null = none)  |
| FlowState     | string? | JSON blob of flow-specific state (null = none)      |

**ConversationResponse** -- output from every flow:

| Field            | Type    | Default | Description                                    |
|------------------|---------|---------|------------------------------------------------|
| Message          | string  | --      | Text to send back to the user                  |
| NextFlowId       | string? | null    | Flow to transition to (null = stay in current) |
| FlowState        | string? | null    | Updated flow state to persist                  |
| EndConversation  | bool    | false   | Whether to end the session                     |

### Routing Rules

[^ toc](#table-of-contents)

1. If the session has a `CurrentFlowId`, use it.
2. If `CurrentFlowId` is null, default to "main-menu".
3. If the flow ID is not found in the registry, fall back to "main-menu".

---

## Interactive Message Patterns

[^ toc](#table-of-contents)

Three reusable patterns for WhatsApp Cloud API interactive messages. All flows in PMS use one of these patterns. Each pattern also accepts text input as a fallback -- users who type instead of tapping buttons are still supported.

### Pattern 1: Reply Buttons

[^ toc](#table-of-contents)

Up to 3 buttons per message. User taps a button to respond.

**When to use:** Fixed choices with 3 or fewer options -- menus, confirmations, navigation actions.

**Used in:** Main Menu (3 options), Goal Detail (Update/Back/Menu), Progress Update confirmation (Confirm/Cancel), PIN setup success (show menu).

**API payload structure:**

| Field | Value |
|-------|-------|
| messaging_product | whatsapp |
| to | recipient phone number |
| type | interactive |
| interactive.type | button |
| interactive.body.text | message text |
| interactive.action.buttons[] | array of up to 3 buttons |
| interactive.action.buttons[].type | reply |
| interactive.action.buttons[].reply.id | unique button ID (e.g., "goals", "reviews") |
| interactive.action.buttons[].reply.title | display text (max 20 chars) |

**Inbound response:** When user taps a button, the webhook receives `messages[0].interactive.button_reply.id` and `messages[0].interactive.button_reply.title`.

### Pattern 2: List Message

[^ toc](#table-of-contents)

Expandable list with up to 10 items grouped in sections. Each item has a title and optional description.

**When to use:** Variable-length selections where items need descriptions -- goal lists, review lists, feedback items.

**Used in:** Goal Progress (list of employee's goals with progress percentages and due dates).

**API payload structure:**

| Field | Value |
|-------|-------|
| messaging_product | whatsapp |
| to | recipient phone number |
| type | interactive |
| interactive.type | list |
| interactive.body.text | message text |
| interactive.action.button | button label (e.g., "View Goals") |
| interactive.action.sections[] | array of sections |
| interactive.action.sections[].title | section header |
| interactive.action.sections[].rows[] | array of items (max 10 total across all sections) |
| interactive.action.sections[].rows[].id | unique row ID (e.g., goal GUID) |
| interactive.action.sections[].rows[].title | display text (max 24 chars) |
| interactive.action.sections[].rows[].description | subtitle text (max 72 chars) |

**Inbound response:** When user selects an item, the webhook receives `messages[0].interactive.list_reply.id` and `messages[0].interactive.list_reply.title`.

### Pattern 3: Text Input

[^ toc](#table-of-contents)

Plain text message. User types a free-form response.

**When to use:** Numeric input, PIN entry, or any response that cannot be expressed as a fixed set of choices.

**Used in:** PIN setup (4-digit PIN), Progress update (0-100 number), fallback for all interactive messages (users who type "1" instead of tapping a button).

**API payload structure:**

| Field | Value |
|-------|-------|
| messaging_product | whatsapp |
| to | recipient phone number |
| type | text |
| text.body | message text |

**Inbound response:** Standard `messages[0].text.body` string.

### Fallback Handling

[^ toc](#table-of-contents)

All flows that send reply buttons or list messages must also handle text input as a fallback. This supports:

- Users who type instead of tapping (e.g., typing "1" or "goals" instead of tapping the button)
- Devices or WhatsApp versions that may not render interactive messages
- Testing via curl or API tools

The ConversationEngine normalizes both interactive replies and text input into a single string before passing to flows.

---

## Conversation Flows (Phase 1)

[^ toc](#table-of-contents)

The diagram below shows the complete conversation flow map for Phase 1, including forward navigation (solid arrows), back navigation (dashed orange arrows), and error paths (red arrows). Each node shows its flow ID, message type (reply buttons, list message, or text), and available actions.

![Conversation Flow Map](S5-whatsapp-channel/conversation-flows.png)

[View interactive flow diagram (HTML)](S5-whatsapp-channel/conversation-flows.html)

### Main Menu Flow

[^ toc](#table-of-contents)

**Flow ID:** "main-menu"

The entry point for all conversations. Presents numbered options and routes to sub-flows based on user input.

**User input mapping:**

| Input         | Response                                            | Next Flow       |
|---------------|-----------------------------------------------------|-----------------|
| "1" or "goals"   | "Loading your goals..."                          | goal-progress   |
| "2" or "reviews" | "Reviews module coming in Phase 2."              | (stays on menu) |
| "3" or "feedback" | "Feedback module coming in Phase 3."            | (stays on menu) |
| Anything else | Full menu text with numbered options                | (stays on menu) |

Input matching is case-insensitive and trimmed.

**Menu text:**

```
Welcome to PMS! Choose an option:

1. Goals - View and update your goals
2. Reviews - Check your reviews
3. Feedback - Give or view feedback

Reply with a number to continue.
```

### Goal Progress Flow

[^ toc](#table-of-contents)

**Flow ID:** "goal-progress"

Lists the employee's goals with progress percentages. Uses the Application layer's `ListGoalsQueryHandler` directly.

**Behavior:**

- Queries goals filtered by the employee's ID
- If no goals exist: "You have no active goals. Reply 0 for main menu."
- If goals exist: numbered list with title and progress percentage for each
- User can reply "0" to return to the main menu

**Example output:**

```
Your goals:

1. Complete safety certification -- 75%
2. Reduce machine downtime -- 30%

Reply 0 for main menu.
```

### PIN Setup Flow

[^ toc](#table-of-contents)

**Flow ID:** "pin-setup"

Not yet implemented as a full IConversationFlow. Currently handled inline in the WebhookController: when an employee has no PIN configured (`HasPinSetup` is false), the controller sets the session's `CurrentFlowId` to "pin-setup" and sends a prompt to choose a 4-digit PIN.

Future implementation will extract this into a proper flow with:
- PIN entry and confirmation
- Validation (must be exactly 4 digits)
- Success message and redirect to main menu

### Future Flows

[^ toc](#table-of-contents)

Planned for later phases:

- **Goal Detail Flow** -- drill into a specific goal, update progress
- **Review Submission Flow** -- complete self-review questions via chat
- **Feedback Flow** -- give or view feedback
- **PIN Verification Flow** -- verify PIN before sensitive operations

---

## PIN Authentication

[^ toc](#table-of-contents)

### Hashing Algorithm

[^ toc](#table-of-contents)

PINs are hashed using PBKDF2-SHA256:

- **Salt:** 16 bytes, cryptographically random (via `RandomNumberGenerator`)
- **Iterations:** 100,000
- **Hash length:** 32 bytes
- **Storage format:** `{base64-salt}:{base64-hash}` (single string in Employee.PinHash)

### Verification Process

[^ toc](#table-of-contents)

1. Split the stored hash on ":" to extract salt and expected hash
2. Derive a hash from the provided PIN using the same salt and parameters
3. Compare using `CryptographicOperations.FixedTimeEquals()` (constant-time)
4. On success: reset failed attempt counter and clear any lockout
5. On failure: increment failed attempts, lock if threshold reached

### Lockout Policy

[^ toc](#table-of-contents)

| Parameter           | Value      |
|---------------------|------------|
| Max failed attempts | 3          |
| Lockout duration    | 15 minutes |

After 3 failed PIN attempts, the employee's account is locked for 15 minutes. The lockout is tracked via `PinLockedUntil` on the Employee entity. During lockout, the employee receives a message indicating how many minutes remain.

When lockout is applied, the failed attempt counter is reset to 0 (the lockout timestamp is what enforces the block).

### First-Time PIN Setup

[^ toc](#table-of-contents)

When an employee sends their first message and has no PIN configured (`PinHash` is null):

1. The WebhookController detects `HasPinSetup` is false
2. Sets the session's `CurrentFlowId` to "pin-setup"
3. Sends: "Welcome! For security, please set up a 4-digit PIN. Reply with your chosen PIN:"
4. The PIN setup service validates (exactly 4 digits) and hashes

### Employee PIN Fields

[^ toc](#table-of-contents)

Fields on the Employee entity related to WhatsApp authentication:

| Field             | Type      | Description                                        |
|-------------------|-----------|----------------------------------------------------|
| PinHash           | string?   | PBKDF2 hash in "salt:hash" format, null if not set |
| PinFailedAttempts | int       | Counter of consecutive failed PIN entries           |
| PinLockedUntil    | DateTime? | UTC timestamp when lockout expires, null if clear   |

Computed properties:

| Property     | Logic                                                     |
|--------------|-----------------------------------------------------------|
| HasPinSetup  | True when PinHash is not null                             |
| IsPinLocked  | True when PinLockedUntil has a value in the future        |

Constants:

| Constant        | Value | Description             |
|-----------------|-------|-------------------------|
| MaxPinAttempts  | 3     | Attempts before lockout |

---

## HR Admin WhatsApp Management

[^ toc](#table-of-contents)

HR Admins can manage employee WhatsApp access directly from the Employee detail form in the web UI. A "WhatsApp Access" sub-section appears under System Settings, visible only to users with the HRAdmin role.

### Visible Fields

[^ toc](#table-of-contents)

| Field | Display | Description |
|-------|---------|-------------|
| PIN Status | MudChip -- "Set" (green) or "Not Set" (gray) | Whether the employee has configured a WhatsApp PIN |
| Failed PIN Attempts | Plain field-value | Current count of consecutive failed PIN entries |
| Account Locked | MudChip -- "Locked" (red) with remaining time, or "Unlocked" (green) | Whether the employee is currently locked out due to failed PIN attempts |

### Actions

[^ toc](#table-of-contents)

| Action | API Endpoint | Behaviour |
|--------|-------------|-----------|
| Reset PIN | `PUT /api/v1/employees/{id}/reset-pin` | Clears PinHash (employee must set up a new PIN on next WhatsApp message), resets PinFailedAttempts to 0 |
| Unlock | `PUT /api/v1/employees/{id}/unlock` | Clears PinLockedUntil, resets PinFailedAttempts to 0. Button is disabled when the account is not locked |

Both actions are restricted to HRAdmin role via API authorization. The employee receives no notification -- they will encounter the PIN setup flow or find their account unlocked on their next WhatsApp interaction.

---

## Session Management

[^ toc](#table-of-contents)

### ConversationSession Entity

[^ toc](#table-of-contents)

Inherits from `BaseEntity` (Id, CreatedAt, UpdatedAt, IsDeleted, DeletedAt).

| Field          | Type          | Description                                          |
|----------------|---------------|------------------------------------------------------|
| EmployeeId     | Guid          | FK to Employee                                       |
| PhoneNumber    | string        | The employee's WhatsApp number                       |
| Status         | SessionStatus | Active, Completed, or Expired                        |
| CurrentFlowId  | string?       | ID of the active conversation flow                   |
| FlowState      | string?       | JSON blob for flow-specific state data               |
| LastActivityAt | DateTime      | UTC timestamp of last message (defaults to now)      |

**Navigation properties:**

| Property  | Type                      | Description                    |
|-----------|---------------------------|--------------------------------|
| Employee  | Employee                  | The session's employee         |
| Messages  | ICollection\<MessageLog\> | All messages in this session   |

**SessionStatus enum values:** Active, Completed, Expired

**Methods:**

- `IsExpired(TimeSpan timeout)` -- returns true if the session is Active and idle longer than the timeout
- `Expire()` -- sets status to Expired, clears flow ID and flow state
- `Complete()` -- sets status to Completed, clears flow ID and flow state
- `RecordActivity()` -- updates LastActivityAt to now

### MessageLog Entity

[^ toc](#table-of-contents)

Inherits from `BaseEntity`.

| Field       | Type             | Description                                     |
|-------------|------------------|-------------------------------------------------|
| Direction   | MessageDirection | Inbound or Outbound                             |
| PhoneNumber | string           | The external phone number                       |
| MessageText | string           | Full text of the message                        |
| Timestamp   | DateTime         | UTC timestamp (defaults to now)                 |
| SessionId   | Guid?            | FK to ConversationSession (nullable)            |

**Navigation properties:**

| Property | Type                 | Description                          |
|----------|----------------------|--------------------------------------|
| Session  | ConversationSession? | The session this message belongs to  |

**MessageDirection enum values:** Inbound, Outbound

Note: Currently only inbound messages are logged. Outbound messages sent via WhatsAppApiClient are not yet recorded in the MessageLog table.

### Session Lifecycle

[^ toc](#table-of-contents)

```
[New message arrives]
  --> No active session? --> Create new (Status = Active)
  --> Active session exists? --> RecordActivity() (update LastActivityAt)

[Idle timeout reached]
  --> Background job calls Expire() --> Status = Expired

[Flow sets EndConversation = true]
  --> Complete() --> Status = Completed
```

Sessions expire after a configurable inactivity period, handled by a Hangfire background job that scans for stale active sessions.

### Upsert Pattern

[^ toc](#table-of-contents)

When a message arrives, the controller queries for an existing active session matching the phone number:

```
Find first ConversationSession where
  PhoneNumber = sender's number AND Status = Active
```

- If found: call `RecordActivity()` to update the timestamp
- If not found: create a new session with the employee's ID, phone number, and Active status

---

## Outbound Messages

[^ toc](#table-of-contents)

### WhatsApp API Client

[^ toc](#table-of-contents)

The `WhatsAppApiClient` sends text messages via the Facebook Graph API v18.0. It uses `HttpClient` (registered via `AddHttpClient<>()` for proper lifecycle management) and reads configuration values for the phone number ID and access token.

**Endpoint:**

```
POST https://graph.facebook.com/v18.0/{PhoneNumberId}/messages
```

**Authentication:** Bearer token in the Authorization header.

### Request Format

[^ toc](#table-of-contents)

```json
{
  "messaging_product": "whatsapp",
  "to": "<recipient-phone-number>",
  "type": "text",
  "text": {
    "body": "<message-text>"
  }
}
```

Currently only plain text messages are supported. Future phases may add:
- Interactive list messages (for menu selections)
- Button messages (for quick replies)
- Template messages (for proactive notifications)

---

## Configuration

[^ toc](#table-of-contents)

### Application Settings Structure

[^ toc](#table-of-contents)

The `appsettings.json` file for the WhatsApp service:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "<postgresql-connection-string>"
  },
  "WhatsApp": {
    "PhoneNumberId": "<your-meta-phone-number-id>",
    "AccessToken": "<your-meta-access-token>",
    "VerifyToken": "<your-chosen-verify-token>"
  }
}
```

| Key                                | Description                                              |
|------------------------------------|----------------------------------------------------------|
| ConnectionStrings:DefaultConnection | PostgreSQL connection string (shared with PMS.Api)       |
| WhatsApp:PhoneNumberId             | The phone number ID from Meta developer dashboard        |
| WhatsApp:AccessToken               | Temporary access token from Meta (expires every 24h)     |
| WhatsApp:VerifyToken               | Any string you choose for webhook verification           |

**Important:** Never commit real tokens to git. Use user secrets or environment variables for sensitive values.

### Service Registration

[^ toc](#table-of-contents)

The `Program.cs` registers all services:

- `AddInfrastructure()` -- shared infrastructure (EF Core, DbContext, etc.)
- `AddScoped<IConversationFlow, MainMenuFlow>()` -- main menu flow
- `AddScoped<IConversationFlow, GoalProgressFlow>()` -- goal progress flow
- `AddScoped<ConversationEngine>()` -- conversation router
- `AddScoped<WhatsAppApiClient>()` -- outbound message sender
- `AddScoped<PinAuthService>()` -- PIN authentication
- `AddHttpClient<WhatsAppApiClient>()` -- typed HTTP client for Graph API

The service is minimal -- controllers, infrastructure, and WhatsApp-specific services. No Swagger, no CORS, no authentication middleware (authentication is PIN-based within the conversation).

---

## Development and Testing Setup

[^ toc](#table-of-contents)

This section documents the complete process for getting the WhatsApp channel running locally for development and testing.

### Step 1 -- Meta Developer Account Setup

[^ toc](#table-of-contents)

1. Go to [developers.facebook.com/apps/](https://developers.facebook.com/apps/)
2. Create a new app with "Business" type
3. Add the "WhatsApp" product to your app
4. In WhatsApp -> Getting Started:
   - Note the **Phone Number ID** displayed (this is your test sender number)
   - Generate a **Temporary Access Token** (valid for 24 hours)
5. Under "To" field, add your personal phone number to the allowed recipients list
   - You will receive an OTP on WhatsApp to verify
   - Only verified numbers can receive messages during development
6. Choose a **Verify Token** -- this can be any string you want (e.g., "pms-webhook-2026")

### Step 2 -- Configure PMS WhatsApp Service

[^ toc](#table-of-contents)

Update `src/PMS.WhatsApp/appsettings.json` with your values:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=pms;Username=pms;Password=<your-password>"
  },
  "WhatsApp": {
    "PhoneNumberId": "<your-phone-number-id>",
    "AccessToken": "<your-temporary-access-token>",
    "VerifyToken": "<your-chosen-verify-token>"
  }
}
```

**Do not commit real tokens to git.** Add sensitive config to `.gitignore` or use `dotnet user-secrets` for local development.

### Step 3 -- Start the WhatsApp Service

[^ toc](#table-of-contents)

```bash
dotnet watch --project src/PMS.WhatsApp
```

The service starts on port 5000 by default.

Verify the webhook endpoint is responding:

```
GET http://localhost:5000/webhook?hub.mode=subscribe&hub.verify_token=<your-token>&hub.challenge=test
```

Expected response: the string `test` with status 200.

### Step 4 -- ngrok Tunnel Setup

[^ toc](#table-of-contents)

Meta's webhook requires a publicly accessible HTTPS URL. Use ngrok to tunnel to your local service.

1. Install ngrok:
   ```bash
   brew install ngrok
   ```

2. Authenticate with your ngrok account:
   ```bash
   ngrok config add-authtoken <your-ngrok-token>
   ```

3. Start the tunnel:
   ```bash
   ngrok http 5000
   ```

4. Copy the public HTTPS URL from the ngrok output (e.g., `https://abc123.ngrok-free.app`)

### Step 5 -- Configure Meta Webhook

[^ toc](#table-of-contents)

1. In the Meta developer dashboard, go to WhatsApp -> Configuration
2. Under "Webhook", click Edit
3. Set the **Callback URL** to: `https://<your-ngrok-url>/webhook`
4. Set the **Verify Token** to the same string from your appsettings.json
5. Click "Verify and Save" -- Meta will send a GET request to verify
6. Subscribe to the **"messages"** webhook field

### Step 6 -- Test End-to-End

[^ toc](#table-of-contents)

1. Ensure PostgreSQL is running and the database has been migrated
2. Ensure the employee record in the database has a phone number matching your WhatsApp number (international format, no "+" prefix -- e.g., "27821234567")
3. Send a WhatsApp message from your phone to the test number shown in the Meta dashboard
4. You should receive the main menu response
5. Test the following flows:
   - First-time PIN setup (if no PIN configured)
   - Typing "1" to view goals
   - Typing "0" to return to the main menu
   - Unknown input to see the menu again

### Step 7 -- Troubleshooting

[^ toc](#table-of-contents)

**Access token expired:**
The temporary access token from Meta expires every 24 hours. Regenerate it in the Meta developer dashboard under WhatsApp -> Getting Started.

**ngrok URL changed:**
The free ngrok tier assigns a new URL on every restart. Update the webhook callback URL in the Meta dashboard each time you restart ngrok.

**No response received:**
- Check the PMS.WhatsApp console output for errors
- Verify the ngrok tunnel is active and forwarding to port 5000
- Confirm the employee's phone number in the database matches the sender's WhatsApp number (international format, no "+" prefix)

**Database connection issues:**
- Ensure PostgreSQL is running
- Verify the connection string in appsettings.json
- Run migrations if needed: `dotnet ef database update --project src/PMS.Infrastructure --startup-project src/PMS.WhatsApp`

**Webhook verification fails:**
- Ensure the verify token in appsettings.json matches what you entered in the Meta dashboard
- Check that the ngrok URL is correct and the service is running

---

## Security Considerations

[^ toc](#table-of-contents)

### Token Management

[^ toc](#table-of-contents)

- The WhatsApp access token and phone number ID must never be committed to git
- Use `dotnet user-secrets` or environment variables for local development
- In production, use a secrets manager (e.g., Azure Key Vault, AWS Secrets Manager)
- The access token should be stored as a configuration secret, not in appsettings.json

### PIN Security

[^ toc](#table-of-contents)

- PBKDF2-SHA256 with 100,000 iterations is industry-standard for PIN hashing
- 16-byte random salt per PIN prevents rainbow table attacks
- Constant-time comparison via `CryptographicOperations.FixedTimeEquals()` prevents timing attacks
- 4-digit PINs have a small keyspace (10,000 combinations) -- the lockout policy is essential to prevent brute force

### Webhook Resilience

[^ toc](#table-of-contents)

- The POST /webhook endpoint always returns 200 OK, even on processing errors
- This prevents WhatsApp from retrying failed messages, which would cause duplicate processing
- All exceptions are caught and swallowed in the controller
- Future improvement: add structured logging inside the catch block for error diagnosis

### Production Deployment

[^ toc](#table-of-contents)

- ngrok tunnels are for development only -- production requires a real domain with TLS
- The service should be deployed behind a reverse proxy (e.g., nginx) with proper TLS termination
- Consider validating the `hub.verify_token` parameter in the GET /webhook handler (currently not checked)
- Consider validating the X-Hub-Signature header on POST requests to confirm messages are genuinely from Meta
- Rate limiting should be applied to prevent abuse
- Outbound messages should be logged to the MessageLog table for complete audit trails
