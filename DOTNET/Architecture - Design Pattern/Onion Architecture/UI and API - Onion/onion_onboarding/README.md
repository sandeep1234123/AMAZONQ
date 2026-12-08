# Onion Architecture Sample - Onboarding System

This sample is a minimal **Onion Architecture** implementation for a consumer onboarding / MDM style system,
built for instructional purposes. It includes:

- Domain, Application, Infrastructure, Api projects (scaffold)
- CQRS pattern using MediatR (commands, queries, handlers)
- EF Core `AppDbContext` (scaffold) and a sample SQL migration
- Serilog logging integration
- Swagger in API project
- Migration scripts folder
- Documentation and example flows

> This is a source scaffold — to run the solution you will need .NET SDK installed and add appropriate NuGet packages.

## Projects
- `Domain` - Entities, ValueObjects, Interfaces (no dependencies on other projects)
- `Application` - DTOs, Commands, Queries, Handlers, Interfaces for infrastructure
- `Infrastructure` - EF Core `DbContext`, Repositories, external service clients, configuration to satisfy interfaces
- `Api` - Presentation, controllers, DI composition, Program.cs (Swagger & Serilog)

## How to use
1. Create a solution and add the projects (or open in your IDE and add existing)
2. Add NuGet packages:
   - MediatR
   - Microsoft.EntityFrameworkCore
   - Microsoft.EntityFrameworkCore.Design
   - Microsoft.EntityFrameworkCore.SqlServer (or provider of choice)
   - Serilog.AspNetCore
   - Swashbuckle.AspNetCore
3. Implement connection strings and run EF Core migrations from `Infrastructure` project.
4. Run `dotnet run` from `Api` project.

A short example `dotnet` command list (example):
```bash
dotnet new sln -n OnionOnboardingSample
dotnet new classlib -n Domain
dotnet new classlib -n Application
dotnet new classlib -n Infrastructure
dotnet new webapi -n Api
dotnet sln add Domain/Application/Infrastructure/Api
# then add project references and NuGet packages...
```

See the project templates under their folders for code examples.

