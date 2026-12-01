# DB1 development database reset

`WayPlot.reset` is a developer-only console tool. It is not referenced by the WinForms app or the API startup path. It lives outside this repository, in the sibling `wayplot-tools` folder (`..\wayplot-tools\WayPlot.reset`), so the repository holds only the five application projects.

## Scope

The only databases the tool may touch are:

- `WayPlot_Master`
- `WayPlot_TenantA`
- `WayPlot_TenantB`
- `WayPlot_TenantC`

The only server it accepts is `(localdb)\MSSQLLocalDB`. Any other server is refused before a connection is opened. Connection strings, passwords, keys and credentials are never printed.

## Command

```powershell
..\..\wayplot-tools\WayPlot.reset\bin\Debug\net10.0\WayPlot.reset.exe --reset --server "(localdb)\MSSQLLocalDB" --confirm "RESET DB NOW"
```

Or through the wrapper:

```powershell
.\scripts\reset-db.ps1 -Server '(localdb)\MSSQLLocalDB' -Confirm 'RESET DB NOW'
```

`--backup` is optional and writes `.bak` files under the local application data folder. It does not change the reset scope.

`--reset` is mandatory. The exact confirmation phrase `RESET DB NOW` is mandatory; an interactive prompt is supported but an interactive answer must still match exactly.

## What happens

1. Databases are dropped and recreated with `DROP DATABASE`/`CREATE DATABASE`. The DDL runs on SQL Server's system `master` database, never on `WayPlot_Master`, so the target database is never the connection's current database. This is the fix for error 3702 (`Cannot drop database ... because it is currently in use`).
2. `WayPlot_Master` is migrated and seeded with plans, tenants and demo logins.
3. All three tenant databases are migrated and staff are provisioned.
4. Each tenant is seeded through the existing domain services using the fixed spec in `WayPlot.infrastructure/Data/Seed`.
5. The tool prints row counts for the master database and each tenant, invariant results for each tenant, and the list of demo usernames. It then stops.

No schema migration files were added. Schema creation uses the existing EF Core migration/ensure-created path already used by the product.

## Safety notes

- The reset is irreversible unless `--backup` was used.
- The tool refuses a server other than LocalDB and refuses a mismatched confirmation phrase.
- The tool prints usernames only; it never prints passwords or connection details.
- A failed invariant check makes the process exit with code 1 even if all databases were recreated.
