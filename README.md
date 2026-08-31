# TaskFlow API

TaskFlow API is a portfolio-ready ASP.NET Core backend for managing projects, project members, and tasks. It demonstrates authentication, authorization, relational data modeling, EF Core queries, pagination, dashboard statistics, and Swagger/OpenAPI documentation.

## Technologies

- ASP.NET Core
- C#
- Entity Framework Core
- SQL Server
- JWT Authentication
- Swagger/OpenAPI

## Features

- User registration and login with hashed passwords.
- JWT Bearer authentication.
- Project CRUD.
- Project member management.
- Task CRUD inside projects.
- Task assignment by project owner.
- Removing a project member automatically unassigns that user's tasks in the project.
- Dynamic task filtering, sorting, and pagination.
- Dashboard statistics for the current user's accessible projects.
- Global exception handling middleware.
- DTO-based API responses that never expose `PasswordHash`.
- Development seed data for quick portfolio demos.

## Database Relationships

```mermaid
erDiagram
    Users ||--o{ Projects : owns
    Users ||--o{ ProjectMembers : joins
    Projects ||--o{ ProjectMembers : has
    Projects ||--o{ TaskItems : contains
    Users ||--o{ TaskItems : assigned

    Users {
        int Id PK
        string FullName
        string Email
        string PasswordHash
        string Role
        datetime CreatedAt
    }

    Projects {
        int Id PK
        string Name
        string Description
        int OwnerId FK
        datetime CreatedAt
    }

    ProjectMembers {
        int Id PK
        int ProjectId FK
        int UserId FK
        datetime JoinedAt
    }

    TaskItems {
        int Id PK
        string Title
        string Description
        string Status
        string Priority
        datetime DueDate
        int ProjectId FK
        int AssignedUserId FK
        datetime CreatedAt
        datetime UpdatedAt
    }
```

## API Endpoints

Authentication:

- `POST /api/auth/register`
- `POST /api/auth/login`

Dashboard:

- `GET /api/dashboard`

Projects:

- `POST /api/projects`
- `GET /api/projects`
- `GET /api/projects/{id}`
- `PUT /api/projects/{id}`
- `DELETE /api/projects/{id}`

Project members:

- `GET /api/projects/{projectId}/members`
- `POST /api/projects/{projectId}/members`
- `DELETE /api/projects/{projectId}/members/{userId}`

Tasks:

- `POST /api/projects/{projectId}/tasks`
- `GET /api/projects/{projectId}/tasks`
- `GET /api/tasks`
- `GET /api/tasks/{id}`
- `PUT /api/tasks/{id}`
- `DELETE /api/tasks/{id}`
- `PATCH /api/tasks/{taskId}/assign`

## Getting Started

Prerequisites:

- .NET SDK 10
- SQL Server
- Visual Studio, Rider, or VS Code

Update the SQL Server connection string in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\MSSQLSERVER01;Database=TaskFlowDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Run the API:

```bash
dotnet restore
dotnet build
dotnet run
```

Open Swagger:

```text
https://localhost:{port}/swagger
```

Development seed accounts are created only when the database has no users:

```text
admin@taskflow.local / Admin123!
member@taskflow.local / Member123!
outsider@taskflow.local / User123!
```

## Database Migration

Create a migration:

```bash
dotnet ef migrations add InitialCreate
```

Apply migrations:

```bash
dotnet ef database update
```

In Development, the app also calls `Database.MigrateAsync()` during startup and inserts demo data if the database is empty.

## Authentication

Login returns a JWT:

```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "admin@taskflow.local",
  "password": "Admin123!"
}
```

Use the returned token as:

```http
Authorization: Bearer {token}
```

Swagger is configured with a Bearer security scheme. Click `Authorize`, paste only the JWT token, and Swagger sends `Authorization: Bearer {token}` automatically.

The JWT key in `appsettings.json` is a development-only placeholder so the project can run locally. Do not use it in production. Production should store `Jwt:Key`, connection strings, and other secrets in environment variables, Azure Key Vault, AWS Secrets Manager, Docker/Kubernetes secrets, or .NET User Secrets for local-only development.

## Project Structure

```text
Controllers/     HTTP endpoints and authorization checks
Data/            EF Core DbContext and development seed data
DTOs/            Request and response contracts
Middleware/      Global exception middleware
Models/          Entity models and navigation properties
Services/        Authentication and JWT token generation
Migrations/      EF Core database migrations
Program.cs       Application startup and request pipeline
```

## Example Requests

Create a project:

```http
POST /api/projects
Authorization: Bearer {token}
Content-Type: application/json

{
  "name": "Portfolio API",
  "description": "Backend project for CV."
}
```

Create a task:

```http
POST /api/projects/1/tasks
Authorization: Bearer {token}
Content-Type: application/json

{
  "title": "Build task filters",
  "description": "Add dynamic LINQ query support.",
  "priority": "High",
  "dueDate": "2026-09-01T00:00:00Z",
  "assignedUserId": 2
}
```

Query tasks:

```http
GET /api/tasks?status=InProgress&priority=High&search=api&page=1&pageSize=10&sortBy=dueDate&sortDirection=asc
Authorization: Bearer {token}
```

Dashboard:

```http
GET /api/dashboard
Authorization: Bearer {token}
```

## Future Improvements

- Add automated integration tests for authorization boundaries.
- Add refresh tokens.
- Add role-based admin endpoints.
- Add soft delete or audit logging.
- Add structured API error responses for validation errors.
- Add Docker Compose for SQL Server and API startup.
- Add CI build workflow for GitHub Actions.
