# Tenant C layout — the Branching module

Status: implemented on branch `copilot/tier-c-branching` (migration `20261211150109_AddBranchCommissionSplits`, `Branches & splits` screen, `BranchesController`, `ApiBranchService`, per-branch commission splits in `CommissionService`, and Tier C Business Intelligence branch filter + `Branches roll-up` chart/table). See `docs/tests/TIER_C_BRANCHING.md` for live verification steps.

Source: the use-case map for the WayPlot CRM system (Tier C adds Branching on top of Tier B).

## What Tenant C adds

Tier C is Tier B plus **Branching**: one company runs several offices, each with its own agents
and parcels, and the owner sees roll-up figures. Five use cases sit in the map:

| Use case | Who | Screen |
| --- | --- | --- |
| Manage branch agents and parcels | Branch Manager | Branches & splits |
| Manage branches and commission splits | Tenant Admin | Branches & splits |
| View branch pipeline and reports | Branch Manager | Branch reports |
| View roll-up reports across branches | Tenant Admin | Business intelligence (branch filter) |
| View branch collections and commissions | Branch Manager | Branch collections |

## What the code already has

- `Branch` entity with `Name` only (`WayPlot.domain/Entities/Admin/TenantWorkspace.cs`).
- `Staff.BranchId`, and the Team screen can move a staff member to another branch when the plan has
  `Branching` (`StaffService.ChangeBranchAsync`).
- `ITenantFeatures.Branching` is true from `Tier.C` and gates the branch controls that exist.
- `TenantAccessPolicy` already narrows a Branch Manager's reads to the own branch.
- `TenantMigrator` creates the demo branches for a Tier C tenant.
- Business intelligence reads are branch-scoped for a Branch Manager
  (`BusinessIntelligenceScopeTests`).

## What is missing

1. No branch screen. There is no nav entry for branches at all.
2. No commission split per branch. Commission rules hold the company/agent split only, so a Branch
   Manager's share cannot be expressed.
3. No branch filter on business intelligence for a Tenant Admin, so the roll-up view cannot be
   narrowed to one branch.
4. No branch collections view. Collections and commissions can be filtered by branch only through
   the existing scoped reads, not chosen.

## Shell layout

Add one nav section, **Branches**, Tier C, shown to a Tenant Admin and a Branch Manager:

| Key | Title | Section | Order | Roles | Feature |
| --- | --- | --- | --- | --- | --- |
| `branches` | Branches & splits | `NavSection.Branches` | 10 | Tenant Admin, Branch Manager | `Branching` |
| `branch-reports` | Branch reports | `NavSection.Branches` | 20 | Tenant Admin, Branch Manager | `Branching && BusinessIntelligence` |
| `branch-collections` | Branch collections | `NavSection.Branches` | 30 | Tenant Admin, Branch Manager | `Branching && DealsPayments` |

Agents see none of these. Tier A and B hide the whole section, and a Branch Manager without Tier C
reads the standard `TierTooLowReason` through `ModuleAccess`, so no new muting code is needed.

## First screen: Branches & splits

Master and detail, the same shape as Team and Campaigns, so the design system is reused as is.

```
┌ Branches ────────────────────────────────────────────────────────────────┐
│ [ New branch ]  [ Rename ]  [ Deactivate ]        Search: [__________]   │
├───────────────────────┬──────────────────────────────────────────────────┤
│ Name                  │  Manila office                                   │
│ Agents   Parcels      │  Manager      Maria Santos                       │
│ ─────────────────     │  Agents       4 active                           │
│ Manila office   4  12 │  Parcels      12 in this branch                  │
│ Cebu office     2   5 │  ── Commission split ────────────────────────    │
│                       │  Company      [ 50 ] %                           │
│                       │  Branch       [ 30 ] %                           │
│                       │  Agent        [ 20 ] %     Total: 100 %          │
│                       │  [ Save split ]   muted: "You can see this      │
│                       │                     branch, only the owner      │
│                       │                     can change its split."      │
├───────────────────────┴──────────────────────────────────────────────────┤
│ 12 branches · 1 selected                                                 │
└──────────────────────────────────────────────────────────────────────────┘
```

Rules for this screen:

- The list shows every branch for a Tenant Admin; a Branch Manager sees only the own branch and the
  two mutating buttons are muted with one reason: *"Only the owner can manage branches."*
- `Company % + Branch % + Agent %` must equal 100. **Save split** stays muted until it does, and the
  reason names the missing points: *"The split adds up to 90 %. Add 10 %."*
- A branch with agents cannot be deactivated until those agents move. The reason names the count.
- Rename and deactivate ask for confirmation and send the `Version` token, so a stale row is refused
  with the standard conflict message.
- Every call is async and inside try/catch, and every button that cannot act shows why.

## Data the slice needs (one additive migration)

| Table | Columns | Why |
| --- | --- | --- |
| `BranchCommissionSplits` | `BranchId`, `CompanyPercent`, `BranchPercent`, `AgentPercent`, audit columns, `Version`, `IsDeleted` | A branch split is a row per branch, not a column on `Branch`, and a percentage pair cannot be stored as text. |

`BranchCommissionSplits` follows the same shape as `CampaignPromotions`: FK `Restrict`, unique index
on `BranchId` filtered to `[IsDeleted] = 0`. A CHECK `CK_BranchCommissionSplits_Total` can hold
`CompanyPercent + BranchPercent + AgentPercent = 100`.

## Service contracts the slice needs

| Method | Who | Rule |
| --- | --- | --- |
| `IBranchService.ListAsync()` | Tenant Admin, Branch Manager | Scoped: Branch Manager sees the own branch only. |
| `IBranchService.SaveSplitAsync(Guid, BranchSplitRequest)` | Tenant Admin | Percentages add to 100, no negatives, `Version` token, Tier C only. |
| `IBranchService.RenameAsync(Guid, string, int)` | Tenant Admin | Name is required, 80 characters, unique among live branches, `Version` token. |
| `IBranchService.DeactivateAsync(Guid, int)` | Tenant Admin | Refused while active agents or live parcels point at the branch. |

All four return `ServiceResult<T>` and run through `TenantAccessPolicy` and
`ExecuteInTransactionAsync`.

## Tests for the slice

1. `ListAsync` returns one branch for a Branch Manager with `Tier.C`, and refuses `Tier.B`.
2. `SaveSplitAsync` stores 50/30/20 and refuses 50/30/10 with a message naming 100.
3. `RenameAsync` refuses a duplicate name and a stale `Version`.
4. `DeactivateAsync` refuses a branch with one active agent, and succeeds for an empty branch.
5. `ModuleAccess` hides `branches` for Tier B and for an Agent.

## Order I propose

1. **Branches & splits** — the table, the service, the screen. It unblocks the other two.
2. **Branch filter on business intelligence** — one filter, reuses the existing calculator.
3. **Branch collections and commissions** — reads the money tables already scoped by branch.

## Questions before code

1. Should the Branch Manager share come from the branch split only, or also per agent as today?
2. Should a Tenant Admin be able to open the Branches screen of another tenant from Master? The plan
   says no; confirm.
3. Are three percentages enough, or do you need a per-parcel override later?
