# Backend Challenge API

Backend Challenge API is an ASP.NET Core Web API project developed for the VietProDev Backend Challenge. The project is the foundation of a Mini ERP system that manages sales, purchasing, inventory, and internal administration.

## Technologies

- .NET 8
- ASP.NET Core Web API
- PostgreSQL
- Entity Framework Core
- Swagger / OpenAPI

## Project Structure

```
BackendChallenge.Api
├── Controllers
├── Data
├── Program.cs
├── appsettings.json
└── README.md
```

## Prerequisites

Before running the project, make sure you have installed:

- .NET 8 SDK
- PostgreSQL
- Visual Studio 2022 or Visual Studio Code

## Database Configuration

This project uses PostgreSQL.

Configure the connection string using **User Secrets** or **Environment Variables** instead of storing sensitive information inside `appsettings.json`.

Example:

```text
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=backend_challenge_db;Username=postgres;Password=your_password
```

## Run the Project

Restore packages:

```bash
dotnet restore
```

Build project:

```bash
dotnet build
```

Run application:

```bash
dotnet run
```

## Swagger

After the application starts, open:

```
https://localhost:<port>/swagger
```

Swagger provides interactive API documentation.

## Health Check

Challenge 0 requires a Health Check endpoint.

Example:

```
GET /api/health
```

Expected Response:

```json
{
  "success": true,
  "message": "API is running"
}
```

## Git Workflow

- Create a feature branch for each challenge.
- Open a Pull Request into the `main` branch.
- Do not push directly to `main` .

Example branch:

```
feat/challenge_00_project_setup
```
