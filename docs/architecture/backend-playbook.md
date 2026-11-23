# Backend Clean Architecture Playbook

This playbook is the single reference for how backend code is organised in Phineas.
Every new feature follows the existing Users slice:
`UsersController`/`AuthController` -> `IAppUserService`/`AppUserService` -> `IAppUserRepository`/`AppUserRepository`.

## Request flow and dependencies

```mermaid
flowchart LR
    Browser["React client"] -->|HTTP + JWT| Controller["Api: Controller"]
    Controller --> Service["Application: Service"]
    Service --> Port["Application: Repository port (interface)"]
    Port -.implemented by.-> Repository["Infrastructure: EF Core repository"]
    Repository --> EF["EF Core / Npgsql"]
    EF --> DB[("PostgreSQL")]
```

Dependency direction: Api -> Application -> Domain; Infrastructure -> Application and Domain; Api references Infrastructure only in `Program.cs`.

## Layers

| Project | References | Contains |
|---|---|---|
| `Phineas.Domain` | nothing | `Entities/*`, `Enums/*`, `Constants/UserRoleNames`, `Rules/*` |
| `Phineas.Application` | Domain, FluentValidation, DI and logging abstractions | `Common/*`, `Users/*`, `Dashboard/*`, feature folders, `AddPhineasApplication()` |
| `Phineas.Infrastructure` | Application, Domain, EF Core, Npgsql | `Persistence/PhineasDbContext`, `Persistence/Repositories/*`, `Migrations`, `AddPhineasInfrastructure()` |
| `Phineas.Api` | Application, Infrastructure (composition root only) | `Authorization/*`, `Endpoints/*`, `Middleware/ApiExceptionHandler`, `Program.cs` |
| `Phineas.Tests` | all | `Application/`, `Domain/`, `Infrastructure/`, `Api/`, `Support/` |
| `Phineas.Identity` | - | Empty stub, not in the solution. Do not use it. |

## Dependency rules

- **Domain** references nothing. No EF attributes, no ASP.NET types, no `DateTime.Now`.
- **Application** references Domain only. It never references EF Core, Npgsql, ASP.NET, SignalR, HTTP clients or the file system. It declares ports (interfaces) for everything external.
- **Infrastructure** implements Application ports (EF repositories, storage, AI provider, notifier). It is the only layer that knows EF Core and Npgsql.
- **Api** contains no business rules: bind the request, call one Application service, map the result to HTTP.
- Entities are never returned by a service or a controller. Services return DTO records.

## File recipe for a feature (example: Vehicles)

```text
Phineas.Domain/Entities/Vehicle.cs
Phineas.Domain/Rules/VehicleStatusRules.cs
Phineas.Application/Vehicles/DTOs/VehicleResponse.cs
Phineas.Application/Vehicles/Validators/SaveVehicleRequestValidator.cs
Phineas.Application/Vehicles/Interfaces/IVehicleRepository.cs
Phineas.Application/Vehicles/Interfaces/IVehicleService.cs
Phineas.Application/Vehicles/Services/VehicleService.cs
Phineas.Application/Vehicles/Exceptions/VehicleNotFoundException.cs
Phineas.Infrastructure/Persistence/Repositories/VehicleRepository.cs
Phineas.Api/Endpoints/Vehicles/VehiclesController.cs
Phineas.Api/Endpoints/Vehicles/Contracts/VehicleInputRequest.cs
Phineas.Tests/Application/Vehicles/VehicleServiceTests.cs
Phineas.Tests/Infrastructure/VehicleRepositoryTests.cs
```

- DTOs are `sealed record` types with a `Request`, `Response` or `Result` suffix.
- Services are `internal sealed` classes with a primary constructor.
- Exceptions are `sealed`, one per failure kind.
- Namespaces follow folders, for example `Phineas.Application.Vehicles.DTOs`.

## Implementation order (checklist for every issue)

1. **Domain**: entity change or rule.
2. **Persistence mapping**: edit the matching `Configure...` method in `PhineasDbContext`, then run `dotnet ef migrations add <PascalCaseName> --project backend/Phineas.Infrastructure --startup-project backend/Phineas.Api`. Check the generated migration only contains what you intended, then apply it with `dotnet ef database update` and the same two flags.
3. **Application**: DTOs -> validator -> repository port -> service interface -> exceptions -> service -> register in `AddPhineasApplication()`.
4. **Infrastructure**: repository -> register in `AddPhineasInfrastructure()`.
5. **Api**: contract record -> controller action -> exception mapping in `ApiExceptionHandler` -> `docs/api/openapi.yml`.
6. **Tests**: service tests (Moq), repository tests (real PostgreSQL), then a manual check with `backend/Phineas.Api/Phineas.Api.http`.

## Code templates

### Service

```csharp
internal sealed class VehicleService(
    IVehicleRepository repository,
    IValidator<SaveVehicleRequest> validator) : IVehicleService
{
    public async Task<VehicleResponse> CreateAsync(
        SaveVehicleRequest request,
        CancellationToken cancellationToken)
    {
        await validator.ValidateOrThrowAsync(request, cancellationToken);
        var vehicle = BuildVehicle(request);
        await repository.AddAsync(vehicle, cancellationToken);
        return MapResponse(vehicle);
    }
}
```

Order inside a use case: normalise input, check business rules, build the entity, call the repository, map to a DTO.

### Repository

```csharp
internal sealed class VehicleRepository(PhineasDbContext dbContext) : IVehicleRepository
{
    public Task<Vehicle?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Vehicles.SingleOrDefaultAsync(vehicle => vehicle.Id == id, cancellationToken);
}
```

Read-only queries use `AsNoTracking()`. A method that only returns another task does not use `async`/`await`.

### Controller

- Attributes: `[ApiController]`, `[Authorize(Policy = AuthorizationPolicies.<Policy>)]`, `[Route("api/v1/<feature>")]`, `[Produces("application/json")]`, `[Tags("<Feature>")]`.
- XML doc comment on the class and on every public member (`GenerateDocumentationFile` is on).
- `[EndpointName]` and one `[ProducesResponseType]` per documented status code.
- `CancellationToken cancellationToken` is always the last parameter.

### Registration

```csharp
services.AddScoped<IVehicleService, VehicleService>();
services.AddScoped<IValidator<SaveVehicleRequest>, SaveVehicleRequestValidator>();
services.AddScoped<IVehicleRepository, VehicleRepository>();
```

The first two lines go in `Application/DependencyInjection.cs`, the third in `Infrastructure/DependencyInjection.cs`.

## Error handling

Services throw feature exceptions and never return HTTP codes. `Phineas.Api/Middleware/ApiExceptionHandler` maps them to Problem Details.

| Exception | HTTP |
|---|---|
| `RequestValidationException` | 400 with an `errors` dictionary |
| `<Feature>NotFoundException` | 404 |
| `Duplicate...`, `...Conflict...`, `...HasDependencies...` | 409 |
| Business rule violation (invalid transition, forbidden operation) | 409 or 422, stated in the issue |
| Missing or invalid token | 401 (authentication middleware) |
| Role not allowed | 403 (authorization policy) |

Unexpected exceptions are not caught: they become the default 500 Problem Details and are logged.

## Async rules

- Every I/O method returns `Task`/`Task<T>`, ends with `Async` and takes `CancellationToken cancellationToken` as its last parameter. Pass it to every EF call.
- Never use `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` or `async void`.
- Never run two EF queries concurrently on the same `DbContext`. Await them one after the other.
- Do not add `async`/`await` to a method that only returns another task.
- Do not add `ConfigureAwait(false)`.
- Stream large content (documents) instead of buffering it.
- Side effects (SignalR, e-mail) are awaited after the database commit. A failure there is logged, not rethrown.

## Persistence conventions

- One private static `Configure<Aggregate>` method per aggregate in `PhineasDbContext`. Tables and columns are snake_case automatically (`UseSnakeCaseNamingConvention`).
- Enums are stored as strings: `HasConversion<string>().HasMaxLength(32)`.
- Constraints are named `ck_<table>_<rule>`, indexes `ix_<table>_<columns>`.
- Reads use `AsNoTracking()`. Lists are always paged and ordered deterministically with a unique tiebreaker (`ThenBy(x => x.Id)`).
- One `SaveChangesAsync` is one database transaction. When a use case needs several atomic writes, expose one repository method that performs them together.
- Never edit a migration that is already merged: add a new one.

## Testing conventions

- xUnit, Moq and FluentAssertions. Test names follow `Method_Condition_ExpectedResult`.
- Application and Domain tests mock ports with Moq and never touch a database.
- Repository tests use a real PostgreSQL database through `PostgresDatabaseFixture`, `[PostgresFact]` and `[Collection("postgres")]`.
- The test folder layout mirrors the source: `Phineas.Tests/Application/<Feature>`, `Domain`, `Infrastructure`, `Api`.
- Run `dotnet build`, `dotnet test` and `dotnet format --verify-no-changes` on `backend/Phineas.slnx` before pushing; CI runs the same three checks.

## Existing code that must not be copied

- `AuthController` calls `IDevelopmentDataSeeder`, an infrastructure concern inside a controller.
- `AppUserService` uses `ArgumentException` for validation. New code uses `RequestValidationException` through `ValidateOrThrowAsync`.
