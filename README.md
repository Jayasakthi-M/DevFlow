# DevFlow

**DevFlow** is a full-stack task and workflow management application built with **.NET 10**, **ASP.NET Core Web API**, **Entity Framework Core**, **SQL Server**, **xUnit**, and a responsive SaaS dashboard.

---

## Key Features

- **Workspace Overview**: Real-time KPI summary cards, SVG status breakdown donut chart, priority distribution bars, and recent tasks.
- **Task Lifecycle Management**: Create, edit, delete, and transition tasks (`Todo`, `InProgress`, `InReview`, `Completed`) with automatic `CompletedAt` and `UpdatedAt` tracking.
- **Search, Filtering & Sorting**: Filter by keyword, status, priority, category, assignee, project, or overdue status, with server-side sorting and pagination.
- **Project Organization**: Create and manage color-coded projects linked to tasks.
- **My Tasks & Completed Views**: Focused views for personal deliverables and completed history.
- **Structured Logging & Error Handling**: Global exception middleware returning RFC 7807 `ProblemDetails` with `traceId` and structured console/JSON logging.
- **Automated Testing & CI**: 21 xUnit unit, repository, and API integration tests automated via GitHub Actions.

---

## Architecture & Technology Stack

DevFlow follows **Clean Architecture** and **SOLID** principles across four source projects and one test project:

| Layer | Project | Responsibility |
| --- | --- | --- |
| **Domain** | `DevFlow.Domain` | Core entities (`WorkTask`, `Project`) and enums (`WorkTaskStatus`, `TaskPriority`) |
| **Application** | `DevFlow.Application` | DTOs, validation attributes, service/repository interfaces, business services, exceptions |
| **Infrastructure** | `DevFlow.Infrastructure` | `DevFlowDbContext`, EF Core configurations, SQL Server setup, migrations, repositories |
| **Presentation / API** | `DevFlow.Api` | REST controllers, `GlobalExceptionMiddleware`, static SaaS dashboard (`wwwroot/`) |
| **Tests** | `DevFlow.Tests` | xUnit unit tests (Moq), repository tests (EF InMemory), API integration tests (`WebApplicationFactory`) |

**Technology Stack:**
- **.NET 10** (`net10.0`) & **ASP.NET Core Web API**
- **Entity Framework Core 10.0.5** & **SQL Server / LocalDB**
- **xUnit**, **Moq**, **Microsoft.AspNetCore.Mvc.Testing**
- **HTML5 / CSS3 / Vanilla ES Modules** (served from `DevFlow.Api/wwwroot`)
- **GitHub Actions** CI Pipeline

---

## Folder Structure

```text
DevFlow/
├── .github/
│   ├── ISSUE_TEMPLATE/
│   │   ├── bug_report.md
│   │   └── feature_request.md
│   ├── workflows/
│   │   └── ci.yml
│   └── PULL_REQUEST_TEMPLATE.md
├── src/
│   ├── DevFlow.Domain/
│   │   ├── Entities/          # Project.cs, WorkTask.cs
│   │   └── Enums/             # TaskPriority.cs, WorkTaskStatus.cs
│   ├── DevFlow.Application/
│   │   ├── Common/            # Exceptions.cs, PagedResult.cs
│   │   ├── DTOs/              # Projects/ProjectDtos.cs, Tasks/TaskDtos.cs
│   │   ├── Interfaces/        # Repository & Service contracts
│   │   ├── Services/          # ProjectService.cs, TaskService.cs
│   │   └── DependencyInjection.cs
│   ├── DevFlow.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── Configurations/# ProjectConfiguration.cs, WorkTaskConfiguration.cs
│   │   │   ├── Migrations/    # InitialCreate migration & snapshot
│   │   │   ├── Repositories/  # ProjectRepository.cs, TaskRepository.cs
│   │   │   └── DevFlowDbContext.cs
│   │   └── DependencyInjection.cs
│   └── DevFlow.Api/
│       ├── Controllers/       # HealthController.cs, ProjectsController.cs, TasksController.cs
│       ├── Middleware/        # GlobalExceptionMiddleware.cs
│       ├── wwwroot/           # index.html, css/styles.css, js/api.js, js/app.js
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── appsettings.Testing.json
│       ├── appsettings.Production.json
│       └── Program.cs
├── tests/
│   └── DevFlow.Tests/
│       ├── Integration/       # ApiEndpointsTests.cs
│       ├── Repositories/      # TaskRepositoryTests.cs
│       └── Services/          # ProjectServiceTests.cs, TaskServiceTests.cs
├── .env.example
├── .gitignore
├── DevFlow.sln
└── README.md
```

---

## Prerequisites & Installation

1. **.NET 10 SDK** (`10.0.x` or later)
2. **SQL Server** or **SQL Server Express LocalDB** (`MSSQLLocalDB`)
3. **EF Core CLI** (optional, for running migrations):
   ```powershell
   dotnet tool install --global dotnet-ef
   ```

Restore and build the solution:

```powershell
dotnet restore DevFlow.sln
dotnet build DevFlow.sln
```

---

## Database Setup

1. Ensure SQL Server LocalDB is running (for Development):
   ```powershell
   sqllocaldb start MSSQLLocalDB
   ```
2. Apply EF Core migrations to create `DevFlowDb`:
   ```powershell
   dotnet ef database update --project src/DevFlow.Infrastructure --startup-project src/DevFlow.Api
   ```

---

## Running the Application

Start the API and dashboard together:

```powershell
dotnet run --project src/DevFlow.Api/DevFlow.Api.csproj --urls http://127.0.0.1:5099
```

- **Dashboard UI**: `http://127.0.0.1:5099`
- **Health Check**: `http://127.0.0.1:5099/api/health`
- **OpenAPI Document (Development)**: `http://127.0.0.1:5099/openapi/v1.json`

---

## API Documentation

All endpoints return JSON and use `JsonStringEnumConverter` for enum values (`Todo`, `InProgress`, `InReview`, `Completed`; `Low`, `Medium`, `High`, `Critical`). Errors return RFC 7807 `ProblemDetails` with a `traceId`.

### Health

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/health` | Checks API health and SQL Server connectivity |

**Response (`200 OK`):**
```json
{
  "service": "DevFlow API",
  "status": "Healthy",
  "databaseConnected": true,
  "timestampUtc": "2026-12-19T10:00:00Z"
}
```

### Tasks

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/tasks` | List tasks with search, filtering, sorting, and pagination |
| `GET` | `/api/tasks/summary` | Get dashboard KPI counts |
| `GET` | `/api/tasks/{id}` | Get a single task by ID |
| `POST` | `/api/tasks` | Create a new task |
| `PUT` | `/api/tasks/{id}` | Update an existing task |
| `PATCH` | `/api/tasks/{id}/status` | Transition task status |
| `DELETE` | `/api/tasks/{id}` | Delete a task |

**Query Parameters for `GET /api/tasks`:**
`search`, `status`, `priority`, `category`, `assignee`, `projectId`, `overdueOnly`, `sortBy` (`createdAt`, `dueDate`, `priority`, `status`, `title`), `sortDescending` (`true`/`false`), `page`, `pageSize` (1–100).

**Create Task Request (`POST /api/tasks`):**
```json
{
  "title": "Finalize release checklist",
  "description": "Verify database migrations and smoke tests",
  "status": "InProgress",
  "priority": "High",
  "category": "Engineering",
  "assignee": "Alex Morgan",
  "dueDate": "2026-12-25T00:00:00Z",
  "projectId": null
}
```

**Task Response (`201 Created` / `200 OK`):**
```json
{
  "id": "e5c8af16-d6e7-4147-a5d5-e814dc6e4769",
  "title": "Finalize release checklist",
  "description": "Verify database migrations and smoke tests",
  "status": "InProgress",
  "priority": "High",
  "category": "Engineering",
  "assignee": "Alex Morgan",
  "dueDate": "2026-12-25T00:00:00Z",
  "createdAt": "2026-12-19T10:00:00Z",
  "updatedAt": null,
  "completedAt": null,
  "projectId": null,
  "projectName": null,
  "projectColorHex": null
}
```

**Update Status Request (`PATCH /api/tasks/{id}/status`):**
```json
{
  "status": "Completed"
}
```

### Projects

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/projects` | List all projects with task counts |
| `GET` | `/api/projects/{id}` | Get a project by ID |
| `POST` | `/api/projects` | Create a new project |
| `PUT` | `/api/projects/{id}` | Update a project |
| `DELETE` | `/api/projects/{id}` | Delete a project (tasks remain with `ProjectId = null`) |

**Create Project Request (`POST /api/projects`):**
```json
{
  "name": "Core Platform",
  "description": "Platform engineering deliverables",
  "colorHex": "#4F46E5"
}
```

---

## Running Tests

Run all 21 unit, repository, and API integration tests:

```powershell
dotnet test DevFlow.sln --verbosity normal
```

Test suites included in `tests/DevFlow.Tests`:
- `Services/TaskServiceTests.cs` — task creation, trimming, status/CompletedAt transitions, validation, pagination clamping, deletion.
- `Services/ProjectServiceTests.cs` — project CRUD and duplicate-name `ConflictException` handling.
- `Repositories/TaskRepositoryTests.cs` — EF Core search, filtering, sorting, pagination, overdue filtering, and summary aggregation.
- `Integration/ApiEndpointsTests.cs` — full HTTP pipeline via `WebApplicationFactory<Program>` in `Testing` environment, verifying `200`/`201`/`204`/`400`/`404`/`409` responses and static dashboard delivery.

---

## Environment Configuration & Secrets

- **Development** (`appsettings.Development.json`): Uses LocalDB (`DevFlowDb`) and readable single-line structured console logging.
- **Testing** (`appsettings.Testing.json`): Isolated test settings (`DevFlowTestDb` or InMemory via `WebApplicationFactory`).
- **Production** (`appsettings.Production.json`): Leaves `ConnectionStrings:DefaultConnection` empty and enables JSON structured console logging.

Never commit real passwords or connection strings. Copy `.env.example` or set environment variables directly on your host:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ConnectionStrings__DefaultConnection = "Server=YOUR_SERVER;Database=DevFlowDb;User Id=YOUR_USER;Password=YOUR_PASSWORD;TrustServerCertificate=True;"
```

For GitHub Actions CD/deployments, store credentials in **Repository Settings → Secrets and variables → Actions** (e.g., `DB_CONNECTION_STRING`) and reference them via `${{ secrets.DB_CONNECTION_STRING }}`.

---

## Git Branching & GitHub Actions CI

- `main` holds stable, reviewed code.
- New changes are developed on feature branches (e.g., `feature/github-ci-pipeline`) and merged via Pull Request using `.github/PULL_REQUEST_TEMPLATE.md`.
- `.github/workflows/ci.yml` runs automatically on `push` and `pull_request` to `main`:
  1. Checks out code (`actions/checkout@v4`)
  2. Installs .NET 10 SDK (`actions/setup-dotnet@v4`)
  3. Caches NuGet packages (`actions/cache@v4`)
  4. Runs `dotnet restore`, `dotnet build --configuration Release`, `dotnet test --configuration Release`, and `dotnet publish --configuration Release`
  5. Uploads test results (`.trx`) and the published `./publish` artifact.

---

## Deployment Preparation (Release Publishing)

To create a self-contained or framework-dependent Release package locally:

```powershell
dotnet publish src/DevFlow.Api/DevFlow.Api.csproj --configuration Release --output ./publish
```

Before starting the published app in Production:
1. Set `ASPNETCORE_ENVIRONMENT=Production`.
2. Set `ConnectionStrings__DefaultConnection` to your production SQL Server instance.
3. Apply EF Core migrations to the target database.
4. Run `dotnet ./publish/DevFlow.Api.dll`.

---

## Screenshots

The following screenshots demonstrate the DevFlow application, test execution, and successful GitHub Actions CI pipeline.

- ![DevFlow Overview Dashboard](docs/screenshots/overview-dashboard.png) — KPI cards, status donut chart, and priority distribution.
- ![DevFlow All Tasks & Filtering](docs/screenshots/all-tasks.png) — Search, filters, and inline status updates.
- ![xUnit Test Execution](docs/screenshots/test-results.png) — Output of `dotnet test DevFlow.sln` showing 21/21 passing tests.
- ![GitHub Actions CI Run](docs/screenshots/github-actions-ci.png) — Green CI workflow run with uploaded artifacts.
