# Setup & Run (developer notes)

1. Ensure .NET 8+ SDK is installed (adjust target framework if needed).
2. Restore packages:
   - Add MediatR and Serilog and EF Core packages via `dotnet add package` commands in each project.
3. If using SQL Server or another provider, update `Program.cs` to use `UseSqlServer()` and set connection string.
4. Run migrations or execute the SQL in `Infrastructure/Migrations/001_create_customers_table.sql` manually.
5. Start the API:
```bash
cd Api
dotnet run
```
6. Open Swagger at `https://localhost:{port}/swagger` (development only).

