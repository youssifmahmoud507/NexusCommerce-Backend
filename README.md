# Nexus Commerce

Multi-vendor marketplace backend (.NET 10, Clean Architecture, modular monolith) on an existing SQL Server schema.

## Status
Module 1 (Foundation) implemented and under review. No business endpoints yet.

## Layout
All projects and documents sit at the repository root (`src/` and `tests/` are only solution folders in `NexusCommerce.slnx`).
- `NexusCommerce.Domain`, `NexusCommerce.Application`, `NexusCommerce.Infrastructure`, `NexusCommerce.Api` - source projects
- `NexusCommerce.UnitTests`, `NexusCommerce.IntegrationTests`, `NexusCommerce.ArchitectureTests` - test projects
- `LocalSetup.md`, `Module_01_Delivery_Notes_and_Amendment.md` - setup guide, delivery notes and plan amendment
- `NexusCommerce.postman_collection.json`, `NexusCommerce.local.postman_environment.json` - Postman files
- `Generate-TriggerCatalog.ps1` - helper script
- `local.runsettings.example` - placeholder template for local database test settings
- `read.md` - placeholder for SQL amendments (none approved)

The solution file is `NexusCommerce.slnx` (the Visual Studio default; the dotnet CLI builds it directly).

## Build and test
    dotnet build NexusCommerce.slnx
    dotnet test NexusCommerce.slnx --filter "Layer!=Database"

Database tests need a local SQL Server and `local.runsettings` in the repository root (copy `local.runsettings.example`; see `LocalSetup.md`).
Secrets are never committed: `*.runsettings` files are git-ignored and only `local.runsettings.example` (placeholders) is tracked.
