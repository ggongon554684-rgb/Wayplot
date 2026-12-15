# Use case alignment (Run SA2) — what we did

This is the record of the work that made the running app match the WayPlot use case diagram.
Branch: `copilot/strict-role-separation`. Nothing was pushed.

## The rule from the diagram

| Role | Does |
| --- | --- |
| Agent / Staff | Plot and label parcels with photos, capture lead and referral source, import contacts from CSV, manage contacts, search leads, send and log messages, log viewings, move leads, request Closed, record payments, attach documents, create promo campaign, receive reminders |
| Tenant Admin | Manage agents and roles, assign or reassign leads and parcels, configure pipeline stages, review and confirm Closed deals, confirm payments, set commission and referral rules, approve and pay commissions, cancel or default a deal, record landowner payouts, configure scoring rules, view dashboards, configure reminder rules, approve promo campaigns, manage branches and commission splits |
| Branch Manager | View branch agents, parcels, pipeline, reports, collections and commissions. Read only. |
| Super Admin | Approve tenant registration, manage subscriptions and plans, view platform analytics. No tenant data. |

No role does both halves of one workflow. An Agent makes the record. A Tenant Admin reviews it.

## Commits on this branch

| Commit | What it does |
| --- | --- |
| `2052f1a` | Tier C branching work, committed first so this run started from a clean tree |
| `42c49fb` | Strict role separation: the two write gates, every service, every API controller, the presenters, the tests and the contract doc |
| `dd4d57b` | Price, reassign and archive stay with the Tenant Admin after the parcel edit gate became Agent-only |
| `7e2d244` | Hide the parcel drawing toolbar and "New campaign" from a Tenant Admin, and stop the desktop clients using the old shared rule |

## How the split is enforced

`TenantAccessPolicy` (WayPlot.domain/Common/Security/TenantAccessPolicy.cs) has two write gates:

- `RequireOperationalMutation(action)` — Agent only. A Tenant Admin is refused with
  "only an Agent does this work. Tenant Admins review and approve it."
- `RequireTenantAdmin(action)` — Tenant Admin only.

Both let `IsSystemOperation` through, so seeding and migrations still write, and both still refuse a
read-only workspace. `CanOperationalWork` and `OperationalUnavailableReason` give the screens the same
answer, so a muted control and the service refusal never disagree.

A few writes stay shared because they have no maker and checker: dismiss or restore a reminder,
refresh deal statuses, record a service case, resolve an inquiry, and delete a campaign (an Agent may
delete only their own draft, a Tenant Admin may delete any state).

## Where the rule is applied

1. **Services** (WayPlot.domain/Services): parcel, parcel photo, contact, contact import, lead,
   interaction, deal, document, commission, campaign, message and service case.
2. **API controllers** (WayPlot.api/Controllers): `[Authorize(Roles = ...)]` matches the service, so a
   wrong role is refused at the door and again in the service.
3. **Presenters** (WayPlot/Presenters): the screen asks the same policy before it offers a control.
4. **Desktop API clients** (WayPlot/Api): these run when the desktop talks to the API, and they must
   ask the same question. Two of them still used the old rule and were fixed in `7e2d244`.

## What we saw in the running app

Desktop started against the API, signed in as `admin.a`, `admin.b` and `admin.c`.

Correct on screen for a Tenant Admin:

- Parcel map: read only. No plot, no edit details, no shape edit, no owner edit, no photo add. Change
  price, Reassign, Archive and Documents are offered.
- Contacts: no New contact, no Import CSV. The agent filter is offered.
- Deals: no Record payment, no Request Closed. Confirm Closed, Return request, Cancel deal, Default
  deal and Landowner payouts are offered.
- Campaigns: Approve and Reject. No New campaign.
- Actions: no Prepare reminder.

Found and fixed by the walk: campaign "New campaign", the parcel drawing toolbar, "Prepare
reminder", and a stale owner-edit gate on the map.

## Tenant state at the time of the walk

| Tenant | Tier | Status | Result |
| --- | --- | --- | --- |
| Santos Land Brokers | A | Active | walked, correct. No Campaigns module, which is right for Tier A |
| Reyes Realty | B | Failed | could not be judged. Read-only banner, and the database is two migrations behind (`ContactReferrals` missing) |
| Bayside Developers | C | Active | walked, correct |

## What is not done

- The manual checklist in `docs/tests/STRICT_ROLE_SEPARATION.md` was only partly walked. The sign-out,
  read-only and Branch Manager passes were not done.
- The Actions list was not opened. "Prepare reminder" is fixed in code and covered by a client test,
  but not seen on screen.
- Tenant B needs a working subscription and its migrations applied before anyone can walk it.
- The Branch Manager diagram oval still says "Manage branch agents and parcels". The code keeps Branch
  Manager read-only, so the oval should say "View branch agents and parcels".
- No separate "staff" folder was made. The views stay in their module folders, and this document plus
  the checklist is the map from use case to screen.

## How to run it

```
dotnet build WayPlot\WayPlot.csproj
dotnet build WayPlot.api\WayPlot.api.csproj
dotnet test WayPlot.Tests\WayPlot.Tests.csproj --blame-hang --blame-hang-timeout 120s
```

The API needs `JWT__KEY` set (user secrets or environment). The demo logins use the password
`Demo#2026`, and the seeded accounts are `admin.a` / `ana.a` / `ben.a`, `admin.b` / `ana.b`, and
`admin.c` / `ana.c` / `mgr.mandaluyong.c`.

`--blame-hang` is needed on this machine: one UI test takes about 70 seconds and a plain run stalls.
