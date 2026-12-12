# Azure Task Manager API

[![Build, test and deploy](https://github.com/DeadRipper/AzureTaskManagerApi/actions/workflows/deploy.yml/badge.svg)](https://github.com/DeadRipper/AzureTaskManagerApi/actions/workflows/deploy.yml)

A RESTful Task Manager API built with **Azure Functions v4** (.NET 10, isolated worker model). Demonstrates HTTP triggers, dependency injection, clean architecture, and CI/CD deployment via GitHub Actions.

## Tech Stack

- **.NET 10** — isolated worker model
- **Azure Functions v4** — HTTP-triggered serverless functions
- **GitHub Actions** — automated build & deploy to Azure
- **Application Insights** — logging and monitoring

## Project Structure

```
AzureTaskManagerApi/
├── Functions/
│   └── TaskFunctions.cs       # HTTP-triggered function endpoints
├── Models/
│   └── TaskItem.cs            # Domain model
├── DTOs/
│   └── TaskDtos.cs            # Request/Response DTOs
├── Services/
│   ├── ITaskService.cs        # Service interface
│   └── InMemoryTaskService.cs # In-memory implementation (swap for Cosmos DB / SQL)
├── Program.cs                 # Entry point, DI configuration
├── host.json                  # Azure Functions host config
└── local.settings.json        # Local dev settings (not committed)
```

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/tasks` | Get all tasks (supports filtering) |
| GET | `/api/tasks/{id}` | Get task by ID |
| POST | `/api/tasks` | Create a new task |
| PUT | `/api/tasks/{id}` | Update an existing task |
| DELETE | `/api/tasks/{id}` | Delete a task |
| GET | `/api/health` | Health check |

### Query Parameters (GET /api/tasks)

| Parameter | Type | Description |
|-----------|------|-------------|
| `isCompleted` | `bool` | Filter by completion status |
| `priority` | `int` | Filter by priority: `0` = Low, `1` = Medium, `2` = High |

### Example Requests

**Create a task**
```http
POST /api/tasks
Content-Type: application/json

{
  "title": "Implement Cosmos DB integration",
  "description": "Replace in-memory store with Azure Cosmos DB",
  "priority": 2
}
```

**Get only high-priority incomplete tasks**
```http
GET /api/tasks?isCompleted=false&priority=2
```

**Update a task**
```http
PUT /api/tasks/{id}
Content-Type: application/json

{
  "title": "Implement Cosmos DB integration",
  "description": "Done!",
  "isCompleted": true,
  "priority": 2
}
```

## Running Locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Azure Functions Core Tools v4](https://learn.microsoft.com/en-us/azure/azure-functions/functions-run-local)
- [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite) (local Azure Storage emulator)

### Steps

```bash
# Clone the repo
git clone https://github.com/DeadRipper/AzureTaskManagerApi.git
cd AzureTaskManagerApi/AzureTaskManagerApi

# Start Azurite (in a separate terminal)
azurite

# Run the function app
func start
```

The API will be available at `http://localhost:7071/api/`.

## Deploying to Azure

### 1. Create Azure Resources

```bash
# Login
az login

# Create a resource group
az group create --name rg-taskmanager --location westeurope

# Create a storage account
az storage account create --name stgtaskmanager --location westeurope --resource-group rg-taskmanager --sku Standard_LRS

# Create the Function App
az functionapp create \
  --resource-group rg-taskmanager \
  --consumption-plan-location westeurope \
  --runtime dotnet-isolated \
  --runtime-version 8 \
  --functions-version 4 \
  --name your-function-app-name \
  --storage-account stgtaskmanager
```

### 2. Configure GitHub Actions

1. In Azure Portal, go to your Function App → **Get publish profile** → download the file
2. In your GitHub repo, go to **Settings → Secrets → Actions**
3. Add a new secret: `AZURE_FUNCTIONAPP_PUBLISH_PROFILE` → paste the publish profile content
4. Update `AZURE_FUNCTIONAPP_NAME` in `.github/workflows/deploy.yml`

Push to `main` and GitHub Actions will build and deploy automatically.

## Extending This Project

Ideas to make it production-ready:

- [ ] Swap `InMemoryTaskService` for **Azure Cosmos DB** or **Azure SQL**
- [ ] Add **authentication** with Azure AD / JWT Bearer tokens
- [ ] Add **xUnit unit tests** for the service layer
- [ ] Add **Timer Trigger** function for sending daily task reminders
- [ ] Add **Queue Trigger** for async task processing

## License

MIT
