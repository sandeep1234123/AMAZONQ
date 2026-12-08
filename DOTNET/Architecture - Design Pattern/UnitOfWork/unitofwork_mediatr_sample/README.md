UnitOfWork + MediatR Architecture sample (API + React UI) for .NET 8 using PostgreSQL
----------------------------------------------------------------------------------
Projects:
  - api/UnitOfWorkApi: .NET 8 Web API with EF Core (Npgsql), MediatR, Repository + UnitOfWork, Swagger
  - ui/react-app: Minimal React app that lists/creates AuditLogs

Default connection string (both API and docker-compose):
  Host=localhost;Port=5432;Database=UnitOfWorkMeadiatRArchitecture;Username=postgres;Password=root

What it does on startup:
  - API applies EF Core migrations via Database.Migrate(), creating database & tables if missing.
  - Docker Compose file will bring up a postgres container if you need one.

How to run locally:
  1. Option A (use local PostgreSQL):
     - Ensure PostgreSQL is running and reachable at the connection string above.
     - Run the API:
         cd api
         dotnet restore
         dotnet run
     - Run the React UI:
         cd ui/react-app
         npm install
         npm start

  2. Option B (use Docker Compose to create Postgres):
     - Ensure Docker is running.
     - From repo root:
         docker compose up -d
     - Then run the API and UI as above.

API endpoints (examples):
  GET  https://localhost:7243/api/audit    - list logs
  POST https://localhost:7243/api/audit    - create log (JSON body)
