# DB1 seed data spec

The DB1 seed is a fixed development dataset used by the reset in `docs/DB_RESET.md`. It is defined by `WayPlot.infrastructure.Data.Seed.Db1SeedSpec`.

## Databases and demo logins

| Database | Tenant | Admin | Agents | Branch manager |
| --- | --- | --- | --- | --- |
| `WayPlot_Master` | platform | `superadmin` | — | — |
| `WayPlot_TenantA` | Tier A, Santos Land Brokers | `admin.a` | `ana.a`, `ben.a` | — |
| `WayPlot_TenantB` | Tier B, Reyes Realty | `admin.b` | `ana.b`, `ben.b` | — |
| `WayPlot_TenantC` | Tier C, Bayside Developers | `admin.c` | `ana.c`, `ben.c` | `mgr.mandaluyong.c` |

Only usernames are reported by the reset tool. Passwords are not printed or documented.

## Deterministic data

Every seeded row id is derived from `Db1SeedSpec.Id(tenantKey, kind, index)`: the first 16 bytes of SHA-256 over `wayplot-db1/{tenantKey}/{kind}/{index:D3}`, with RFC 4122 version/variant bits set. Re-running the reset produces the same ids.

The fixed seed date is 2026-11-24 09:00 UTC. A fixed clock and time provider are injected so service-generated timestamps are stable.

## Tenant dataset

Each tenant receives:

- 3 owners, 12 parcels, 30 contacts and 30 leads.
- Leads split evenly across `New`, `Contacted`, `Viewing`, `Negotiation`, `Closed` and `Lost`. These values come from the active-stage contract, not from hard-coded pipeline order. The fifth Negotiation lead has a close request.
- 12 logged interactions on open leads.
- 1 referral bonus for the first agent.
- Commission rules: 5% commission, 70/30 agent/company split, fixed ₱1,000 referral bonus, paid on confirmation.
- 6 deals with deterministic ids:
  1. `Current`, unconfirmed and active, awaiting admin confirmation.
  2. `Current`, confirmed, all commissions `Pending`.
  3. `Overdue`, with one confirmed payment, agent commission `Approved`, company commission `Paid`.
  4. `FullyPaid`, with confirmed payments equal to the net price and both commissions `Paid`.
  5. `Cancelled`, with both commissions `Cancelled`.
  6. `Defaulted`, with both commissions `Cancelled`.

Deal money stays within the original parcel price: discount is below price, reservation fee is within the net price, down payment is at least the reservation fee, and an installment plan remains after the down payment.

The second agent has no payouts so the invariants can prove that an unassigned agent exists.

## Invariants

`Db1SeedInvariants.Check` reads the database through `Db1DatabaseInspector` and verifies the dataset independently of the seeder's own success result: active stage coverage, deal status coverage, confirmation and commission states, payout coverage, money bounds, parcel status agreement, row counts and interaction/referral presence. Results are printed as `INVARIANTS PASSED` or `INVARIANTS FAILED` per tenant.
