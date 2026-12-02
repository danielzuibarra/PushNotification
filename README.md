# FnPushNotification

An Azure Functions application built with the .NET 10 isolated worker model. It consumes notification messages from Azure Service Bus, stores them in Azure Table Storage, and sends them to connected clients through Azure SignalR Service. The repository also contains **NotificationsVisualizer**, a small ASP.NET Core Razor Pages application that displays notifications in a browser.

> **Project status:** This repository is a demonstration/prototype. The notification API currently uses a hardcoded user ID, and the HTTP endpoints are anonymous except for the message seeding endpoint. Add authentication and authorization before using it with real users or data.

## Demo

<img src="https://github.com/danielzuibarra/PushNotification/blob/master/fnpushnotification-demo.gif" alt="FnPushNotification demo" width="480">

### Demo flow

1. The NotificationsVisualizer opens with an empty notification list.
2. A `POST` request is sent to `/api/messages/seed` to enqueue sample notifications in Azure Service Bus.
3. The `processPushNotification` Azure Function reads each message from the queue.
4. The function stores each notification in the `Notifications` table in Azure Table Storage and sends it to the corresponding user through Azure SignalR Service.
5. The visualizer receives the `newNotification` event in real time, displays a toast message, and adds the notification to the list.
6. The demo includes three notification types:
   - **Type 0:** A generic notification that requires no further action. Clicking it deletes the notification without opening another view.
   - **Type 9:** Clicking it deletes the notification and opens the dedicated Type 9 view, which displays the request ID.
   - **Type 12:** Clicking it deletes the notification and opens the dedicated Type 12 view, which displays the request ID.
7. The notification list can be loaded again from the API, which retrieves the user's stored notifications from Table Storage.
8. Finally, the user clicks **Mark all as read**. The visualizer sends one request to delete all notifications for that user, clears the list, and displays a toast confirming that the notifications were deleted.

### Notification types

| Type | Behavior |
|---|---|
| `0` | Generic notification; clicking it deletes the notification without navigation. |
| `9` | Opens the Type 9 view with the request ID. |
| `12` | Opens the Type 12 view with the request ID. |

## Contents

- [Architecture](#architecture)
- [Technologies](#technologies)
- [Prerequisites](#prerequisites)
- [Azure resources](#azure-resources)
- [Configuration](#configuration)
- [Run locally](#run-locally)
- [Functions and API](#functions-and-api)
- [Message format](#message-format)
- [Example requests](#example-requests)
- [Docker](#docker)
- [Security and limitations](#security-and-limitations)
- [Project structure](#project-structure)
- [Tests](#tests)
- [Contributing](#contributing)
- [License](#license)
- [Author](#author)

## Architecture

```mermaid
flowchart LR
    P[Producer or seed endpoint] -->|JSON message| Q[(Azure Service Bus queue)]
    Q -->|ServiceBusTrigger| F[processPushNotification]
    F -->|TableOutput| T[(Azure Table Storage: Notifications)]
    F -->|SignalROutput: newNotification| S[Azure SignalR Service]
    V[NotificationsVisualizer] -->|POST /api/negotiate| N[negotiate]
    N -->|connection info| V
    V <-->|SignalR connection| S
    V -->|GET and DELETE /api/notifications/...| F
```

`processPushNotification` writes each notification to the `Notifications` table and publishes a SignalR event named `newNotification`, addressed to the notification's `IdUser`. The visualizer also calls the HTTP endpoints to load and delete stored notifications.

## Technologies

- .NET 10
- Azure Functions v4, isolated worker
- Azure Service Bus
- Azure Table Storage (`Azure.Data.Tables`)
- Azure SignalR Service
- ASP.NET Core Razor Pages for `NotificationsVisualizer`
- OpenTelemetry with the Azure Monitor exporter (optional)
- Docker (a Dockerfile is included for the Functions project)

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Azure Functions Core Tools v4](https://learn.microsoft.com/azure/azure-functions/functions-run-local)
- An Azure subscription and the resources listed in [Azure resources](#azure-resources)
- Docker, if you want to build the Functions container
- Visual Studio with .NET/Azure workloads (optional)

## Azure resources

Create or obtain the following resources before running the Functions project:

1. An Azure Storage account. The Functions host uses it for `AzureWebJobsStorage`; the application also stores notifications in a table named `Notifications`.
2. An Azure Service Bus namespace and queue. The queue name is configured as `ServiceBusQueueName`.
3. An Azure SignalR Service resource and hub name.

The table client targets `Notifications`. Create the table in advance if it does not exist; this application does not create it on startup.

## Configuration

Create `FnPushNotification/local.settings.json` for local Functions development. Do not commit this file or put real connection strings in source control. Use the following template and replace each placeholder:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "<storage-connection-string>",
    "AzureWebJobsServiceBus": "<service-bus-connection-string>",
    "ServiceBusQueueName": "<queue-name>",
    "AzureSignalRConnectionString": "<signalr-connection-string>",
    "SignalRHubName": "<hub-name>",
    "APPLICATIONINSIGHTS_CONNECTION_STRING": "<optional-application-insights-connection-string>"
  }
}
```

| Setting | Purpose |
|---|---|
| `AzureWebJobsStorage` | Storage connection string used by the Functions host and the `Notifications` table client. |
| `AzureWebJobsServiceBus` | Service Bus connection string used by the trigger and seed endpoint. |
| `ServiceBusQueueName` | Queue consumed by `processPushNotification` and used by the seed endpoint. |
| `AzureSignalRConnectionString` | SignalR connection used for negotiation and outbound messages. |
| `SignalRHubName` | SignalR hub name. |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Optional. When set, enables OpenTelemetry export to Azure Monitor. |

For the visualizer, `NotificationsVisualizer/appsettings.json` contains `FunctionApi:ApiConnectionString`, currently set to `http://localhost:7060`. Keep this value aligned with the Functions host URL. For local development, the Functions launch profile uses port `7060`; alternatively, change the visualizer setting if you run Functions on another port. Do not store credentials in this setting.

> **Manual setup:** Confirm whether the Azure Table `Notifications` should be provisioned manually or through infrastructure/deployment automation, and document that process here.

## Run locally

Open two terminals from the repository root.

**Terminal 1 — Azure Functions:**

```powershell
cd FnPushNotification
func start --port 7060
```

The Functions host will be available at `http://localhost:7060`. The `local.settings.json` file must be in this project directory.

**Terminal 2 — notification visualizer:**

```powershell
dotnet run --project NotificationsVisualizer --launch-profile http
```

Open the URL printed by ASP.NET Core (the `http` profile defaults to `http://localhost:5012`). The visualizer connects to the Functions API URL configured in `NotificationsVisualizer/appsettings.json`.

You can also open `FnPushNotification.slnx` in Visual Studio and start the projects using the available launch profiles. Configure both projects to run if you want to use the browser visualizer together with the Functions host.

## Functions and API

The default Azure Functions HTTP route prefix is `/api`.

| Function | Method and route | Authorization | Description |
|---|---|---|---|
| `negotiate` | `POST /api/negotiate` | Anonymous | Returns SignalR connection information to a client. |
| `GetUserNotifications` | `GET /api/notifications/user` | Anonymous | Returns notifications for the hardcoded demonstration user `1235`. |
| `DeleteNotificationsByUser` | `DELETE /api/notifications/user` | Anonymous | Deletes notifications for the hardcoded demonstration user `1235`. |
| `DeleteNotificationByRow` | `DELETE /api/notifications/row/{rowKey}` | Anonymous | Deletes one notification by its table `RowKey`. |
| `SeedServiceBusMessages` | `POST /api/messages/seed?count=N` | Function key | Enqueues test messages. `count` defaults to `8` when missing or invalid. |
| `processPushNotification` | Service Bus trigger on `ServiceBusQueueName` | N/A | Reads a queue message, writes it to Table Storage, and publishes `newNotification` through SignalR. |

The seed route requires a function key when called over HTTP. Get a key from the local Functions host output or pass the `code` query parameter. In production, configure authorization for the other HTTP endpoints as well.

## Message format

The queue message body must be JSON with these properties:

```json
{
  "IdUser": 1235,
  "Type": 9,
  "Message": "You have a new request in our system 1234",
  "IdRequest": 1234
}
```

The test message generator uses `Type` values `0`, `9`, and `12`. Messages are deserialized without case sensitivity. The function assigns the table `PartitionKey` (`Notification`) and a generated `RowKey` when processing a message.

## Example requests

With both projects running, seed the queue (include a function key if the host requires one):

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:7060/api/messages/seed?count=8&code=<function-key>"
```

List notifications for the demonstration user:

```powershell
Invoke-RestMethod -Method Get -Uri "http://localhost:7060/api/notifications/user"
```

Delete all notifications for that user:

```powershell
Invoke-RestMethod -Method Delete -Uri "http://localhost:7060/api/notifications/user"
```

Delete one notification by its `RowKey`:

```powershell
Invoke-RestMethod -Method Delete -Uri "http://localhost:7060/api/notifications/row/<row-key>"
```

## Docker

Build the Functions image from the repository root so the Dockerfile can access the project files:

```powershell
docker build -t fnpushnotification -f FnPushNotification/Dockerfile .
```

Provide the required application settings to the container at runtime using your deployment platform's secret/configuration mechanism. Do not bake connection strings into the image.

> **Manual setup:** Add the documented `docker run` or container deployment command once the intended local/container deployment workflow and required environment variables are decided.

## Security and limitations

- `negotiate` and the notification CRUD endpoints use anonymous authorization in the current code.
- The query and delete endpoints use the hardcoded user ID `1235`; they do not identify the caller. Do not expose them to untrusted users.
- The negotiate function includes a code comment noting that user filtering requires authentication and authorization. Implement identity validation and ensure SignalR user IDs are derived from trusted claims.
- The seed endpoint uses function-level authorization and is intended for test data generation.
- Keep `local.settings.json`, Azure credentials, and connection strings out of Git. Use managed identity or a secret store where supported for deployed environments.
- The visualizer's API URL is configured in appsettings and should be set to the deployed Functions URL for non-local use.

## Project structure

```text
.
├── FnPushNotification/
│   ├── Models/
│   │   └── NotificationEntity.cs
│   ├── FunctionPushNotification.cs       # Service Bus trigger, SignalR negotiation/output
│   ├── FunctionNotificationTable.cs      # Notification query and delete endpoints
│   ├── FunctionSeedServiceBusMessages.cs # Test message generator
│   ├── GetMessageResult.cs               # Table and SignalR output bindings
│   ├── Program.cs
│   ├── host.json
│   └── Dockerfile
├── NotificationsVisualizer/              # ASP.NET Core Razor Pages browser client
├── FnPushNotification.slnx
└── README.md
```

`NotificationsVisualizer` presents a notification bell/list, listens for the `newNotification` SignalR event, and provides sample pages for notification types 9 and 12. Its API URL is configured using `FunctionApi:ApiConnectionString`.


## Contact

- **Author:** [Daniel Zuñiga](https://danielzuibarra.com/)
- **GitHub:** [@danielzuibarra](https://github.com/danielzuibarra)
- **Email:** danielzuibarra@gmail.com
- **LinkedIn:** [danielzuibarra](https://www.linkedin.com/in/danielzuibarra/)
