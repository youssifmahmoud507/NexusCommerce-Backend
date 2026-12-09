# Nexus Commerce

Multi-vendor marketplace backend (.NET 10, Clean Architecture, modular monolith) on an existing SQL Server schema.

## Status
Module 1 (Foundation) implemented; not yet reviewed. No business endpoints yet.

## Layout
- `src/` - Domain, Application, Infrastructure, Api
- `tests/` - UnitTests, IntegrationTests, ArchitectureTests
- `docs/LocalSetup.md` - database, logins, secrets, run and test
- `database/amendments/` - SQL amendments (none approved)
- `postman/` - base collection and environment
- `tools/` - helper scripts

## Build and test
    dotnet build NexusCommerce.sln
    dotnet test --filter "Layer!=Database"

Secrets are never committed. See `docs/LocalSetup.md`.