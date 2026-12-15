# DB1 checklist

## Build and static checks

- [ ] `dotnet build WayPlot\WayPlot.csproj` succeeds with no warnings and no errors.
- [ ] `dotnet build ..\wayplot-tools\WayPlot.reset\WayPlot.reset.csproj` succeeds with no warnings and no errors.
- [ ] `dotnet test WayPlot.Tests\WayPlot.Tests.csproj` passes.
- [ ] No NuGet package was added and no migration/schema file was added for DB1.
- [ ] The reset project is in `WayPlot/WayPlot.slnx` but is not referenced by the app or API startup.

## Reset guardrails

- [ ] `--reset` is required; without it nothing is touched.
- [ ] A server other than `(localdb)\MSSQLLocalDB` is refused before any connection is opened.
- [ ] A confirmation other than `RESET DB NOW` is refused and nothing is changed.
- [ ] Only `WayPlot_Master`, `WayPlot_TenantA`, `WayPlot_TenantB` and `WayPlot_TenantC` are dropped/recreated.
- [ ] No connection string, password, key or credential appears in the output.
- [ ] DDL runs from the SQL system `master` database, so `Cannot drop database ... because it is currently in use` does not recur.

## Reset output

- [ ] Row counts are printed for `WayPlot_Master`.
- [ ] Row counts are printed for each of the three tenant databases.
- [ ] Each tenant prints `INVARIANTS PASSED` or a clean failure list.
- [ ] Demo usernames are printed and contain usernames only: `superadmin`, tenant admins, agents and the Tier C branch manager.
- [ ] Completion confirms all four databases were recreated, then stops.

## Dataset

- [ ] Sign in works with `superadmin`, each tenant admin, each agent and `mgr.mandaluyong.c`.
- [ ] Each tenant has leads in all active stages, including a close request in Negotiation.
- [ ] Each tenant has one deal in every required status: Current, Overdue, FullyPaid, Cancelled and Defaulted.
- [ ] The unconfirmed deal is active and awaiting admin confirmation; only confirmed deals have commissions.
- [ ] Commission states include Pending, Approved, Paid and Cancelled, and Approved counts as pending for review.
- [ ] The Overdue deal has a confirmed payment.
- [ ] The second agent has no payouts.
- [ ] Parcel status agrees with deal state and confirmed payments do not exceed the net price.
- [ ] Tier C has two branches and the branch manager is scoped to Mandaluyong.

## Not verified by automated tests

- Database recreation, sign-in with the demo logins, and UI visibility of the seeded rows require running the reset against LocalDB; the automated suite checks the spec and invariants without a database.
