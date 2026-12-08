UnitOfWorkArchitecture sample (API + UI) for .NET 8 using PostgreSQL (Npgsql)
-------------------------------------------------------------------------

Projects:
  - api/UnitOfWorkApi: Minimal Web API demonstrating Repository + UnitOfWork + EF Core
  - ui/UnitOfWorkUi: Razor Pages UI that demonstrates listing/filtering AuditLogs using the same DbContext

Connection string (default):
  Host=localhost;Port=5432;Database=UnitOfWorkArchitecture;Username=postgres;Password=root;

What it does on startup:
  - Applies pending EF Core migrations automatically (calls Database.Migrate()).
  - Creates database and tables if they don't exist.

How to run:
  1. Ensure .NET 8 SDK is installed.
  2. Ensure PostgreSQL is running and accessible at the connection string above (or update appsettings.json files).
  3. From repository root, run:
     cd api
     dotnet restore
     dotnet run

     In another terminal:
     cd ui
     dotnet restore
     dotnet run

  4. API endpoints:
     GET  https://localhost:7243/api/audit    (list)
     POST https://localhost:7243/api/audit    (create)  with JSON body

Notes:
  - This is a minimal, copy-paste starter. You will need to run `dotnet ef migrations add Initial` if you want explicit migration files,
    but the projects call `Database.Migrate()` at startup which will create schema automatically.
  - If you want explicit migrations added, install dotnet-ef and run from the project:
      dotnet tool install --global dotnet-ef
      dotnet ef migrations add Initial -p api -s api
