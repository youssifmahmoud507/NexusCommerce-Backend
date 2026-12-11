# Nexus Commerce

Multi-vendor marketplace backend (.NET 10, Clean Architecture, modular monolith) on an existing SQL Server schema.

## Status
Module 1 (Foundation) implemented and under review. No business endpoints yet.

## Layout
- `src/` - Domain, Application, Infrastructure, Api
- `tests/` - UnitTests, IntegrationTests, ArchitectureTests
- `docs/` - LocalSetup, Module 1 delivery notes and plan amendment
- `postman/` - base collection and environment
- `tools/` - helper scripts
- `database/amendments/` - SQL amendments (none approved)

The solution file is `NexusCommerce.slnx` (the Visual Studio default; the dotnet CLI builds it directly).

## Build and test
    dotnet build NexusCommerce.slnx
    dotnet test NexusCommerce.slnx --filter "Layer!=Database"

Database tests need a local SQL Server and `tests/local.runsettings` (see `docs/LocalSetup.md`).
Secrets are never committed.
