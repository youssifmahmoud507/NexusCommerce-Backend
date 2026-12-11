# Local setup (Module 1)

Everything here is environment setup, not a change to the SQL package. The application never installs or alters
the schema. **The SQL package has been statically checked but never executed; every step below is the owner's
to run and report.**

## 1. Prerequisites
- .NET 10 SDK (see `global.json`), Visual Studio, SQL Server 2022 (the package minimum is 2019), `sqlcmd`.
- No Docker is needed.

## 2. Databases (names are proposals)
`NexusCommerce_Dev` (development), `NexusTest_RcsiOff` and `NexusTest_RcsiOn` (tests).

```sql
CREATE DATABASE NexusCommerce_Dev;
CREATE DATABASE NexusTest_RcsiOff;
CREATE DATABASE NexusTest_RcsiOn;
ALTER DATABASE NexusTest_RcsiOff SET READ_COMMITTED_SNAPSHOT OFF WITH ROLLBACK IMMEDIATE;
ALTER DATABASE NexusTest_RcsiOn  SET READ_COMMITTED_SNAPSHOT ON  WITH ROLLBACK IMMEDIATE;
```
Choose the RCSI mode of `NexusCommerce_Dev` as your environment needs.

## 3. Install the SQL package
From the package's `sql` folder, for each database:

sqlcmd -S . -d NexusCommerce_Dev -E -b -i install.sql
(or run the files in `manifest.txt` order). The final `verify_schema.sql` should pass. Report its result to the team.

## 4. Logins and role mapping
Use two separate logins. Never use `sa`, `dbo` or a sysadmin login for the application.

```sql
-- server level
CREATE LOGIN nexus_app_login WITH PASSWORD = N'<strong-password-1>', CHECK_POLICY = ON;
CREATE LOGIN nexus_ops_login WITH PASSWORD = N'<strong-password-2>', CHECK_POLICY = ON;

-- repeat inside EACH database (Dev, Test_RcsiOff, Test_RcsiOn)
USE NexusCommerce_Dev;
CREATE USER nexus_app_user FOR LOGIN nexus_app_login;
CREATE USER nexus_ops_user FOR LOGIN nexus_ops_login;
ALTER ROLE nexus_app ADD MEMBER nexus_app_user;
ALTER ROLE nexus_ops ADD MEMBER nexus_ops_user;
```
The test observation login (owner) is used only to read metadata in tests, never to create business data.

## 5. Application secrets (user-secrets, never committed)

cd src/NexusCommerce.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:NexusApp" "Server=localhost;Database=NexusCommerce_Dev;User ID=nexus_app_login;Password=<strong-password-1>;Encrypt=True;TrustServerCertificate=True"
dotnet user-secrets set "ConnectionStrings:NexusOps" "Server=localhost;Database=NexusCommerce_Dev;User ID=nexus_ops_login;Password=<strong-password-2>;Encrypt=True;TrustServerCertificate=True"

`TrustServerCertificate=True` is accepted only in the Development and Testing environments.
The two strings must differ outside Testing.

## 6. Run
`dotnet run --project NexusCommerce.Api` (profile `https`).
- `GET /health/live` -> 200.
- `GET /health/ready` -> 200 only when both logins connect **and** each has the expected permissions
  (App can run `usp_PlaceOrder` and `usp_ClaimGuestOrder` but not `usp_PrepareSettlement`; Ops the reverse for the
  last two; neither is db_owner or sysadmin). Otherwise 503; in Development the body lists why.
- `GET /openapi/v1.json` and `/swagger` are available outside Production.

## 7. Tests
- Without a database: `dotnet test NexusCommerce.slnx --filter "Layer!=Database"`.
- With a database (reported as Passed or Failed instead of Skipped): copy `local.runsettings.example` to
  `local.runsettings` in the repository root (git-ignored), fill in the connection strings for the RCSI modes you have, then in
  Visual Studio choose Test > Configure Run Settings > Select Solution Wide runsettings File, or on the command line:
  `dotnet test NexusCommerce.slnx --settings local.runsettings --filter "Layer=Database"`.
  Without the variables these tests are reported as Skipped with the reason, never as passed.

## 8. What is still unverified
SQL package execution, the T-SQL permission functions used by the readiness check, `Order.GuestAccessTokenHash`
permission denial, and the trigger/OUTPUT behavior until the first real write (Module 3).

