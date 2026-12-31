# EmployeeManagement.Api

ASP.NET Core Web API for Employee Management / HRMS workflows, built with Entity Framework Core and PostgreSQL (`Npgsql`).

## Tech Stack

- **Runtime / Framework:** .NET (ASP.NET Core Web API)
- **ORM:** Entity Framework Core
- **Database:** PostgreSQL (`Npgsql`)
- **API Docs:** OpenAPI / Swagger (if enabled in your startup/program config)

## Project Structure

```text
EmployeeManagement.Api/
├── Controllers/       # API endpoints
├── Models/            # Entities & DTOs
├── Data/              # DbContext & migrations
├── Services/          # Business logic
├── appsettings.json
└── Program.cs
