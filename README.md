# Nexus Commerce

Multi-vendor marketplace backend (.NET 10, Clean Architecture, modular monolith) on an existing SQL Server schema.

## Status
Module 1 (Foundation) in progress. No business endpoints yet.

## Layout
- `src/NexusCommerce.Domain` / `Application` / `Infrastructure` / `Api`
- `tests/NexusCommerce.UnitTests` / `IntegrationTests` / `ArchitectureTests`
- `docs/LocalSetup.md` (added in S-13), `database/amendments/` (SQL amendments only after owner approval), `postman/`

## Build
    dotnet build NexusCommerce.sln

## Test (no database required)
    dotnet test tests/NexusCommerce.UnitTests
    dotnet test tests/NexusCommerce.ArchitectureTests

Database tests need local SQL Server; see `docs/LocalSetup.md` once delivered.
Secrets are never committed. Use user-secrets or environment variables.
