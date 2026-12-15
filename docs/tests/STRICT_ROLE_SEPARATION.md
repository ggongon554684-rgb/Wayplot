# Strict role separation (Run SA2)

Option B of the role review: the running code now matches the use case diagram one for one.
Operational work is Agent-only. Oversight, approval and configuration are Tenant Admin-only.
No role may do both halves of the same workflow.

## The rule

`TenantAccessPolicy` (WayPlot.domain/Common/Security/TenantAccessPolicy.cs) now has two write gates
next to the existing ones:

- `RequireOperationalMutation(action)` — Agent only. A Tenant Admin is refused with
  "only an Agent does this work. Tenant Admins review and approve it."
- `RequireTenantAdmin(action)` — Tenant Admin only. Unchanged, and it now also lets a system
  operation through so seeding still works.
- `CanOperationalWork` — the screen-side flag for the same rule, plus `OperationalUnavailableReason`
  for the mute tooltip.
- `RequireDataMutation` stays for the few writes that belong to both roles (dismiss or restore a
  reminder, refresh deal statuses).

## Who does what now

| Work | Role |
| --- | --- |
| Plot a parcel, edit a parcel, add or remove a photo | Agent |
| Create or edit an owner | Agent |
| Capture, edit or import contacts | Agent |
| Attach a lead, add a lead, switch a lot, set a viewing date, move a stage, log an interaction, convert an inquiry | Agent |
| Request Closed, record a payment | Agent |
| Attach deal or parcel documents | Agent |
| Draft, save, submit, export, send, cancel or archive a campaign | Agent |
| Record a service case | Agent |
| Prepare or mark a payment reminder as texted | Agent |
| Confirm or return a Closed request, cancel or default a deal | Tenant Admin |
| Confirm or return a payment | Tenant Admin |
| Reassign leads, contacts or parcels, change a parcel price, archive a parcel, owner or contact | Tenant Admin |
| Start review, assign, resolve, reopen or archive a service case | Tenant Admin |
| Approve or reject a campaign | Tenant Admin |
| Approve or pay a commission or referral bonus, change commission rules | Tenant Admin |
| Remove a document, configure pipeline stages, scoring, reminder or commission rules | Tenant Admin |
| Manage staff, branches and splits, landlord payouts, archived cases | Tenant Admin |
| Every read the role may see | unchanged |

Branch Manager stays read-only and is still refused every write. Super Admin is still refused all
tenant data.

## Manual checklist

Sign in as `ana.a` (Agent) and `admin.a` (Tenant Admin) on the seeded demo tenant.

- [ ] As `ana.a`, plot a parcel and add a photo. The map draws and the photo saves.
- [ ] As `ana.a`, capture a contact, edit it, and import a CSV.
- [ ] As `ana.a`, attach the contact to the parcel, move the lead stage, and log an interaction.
- [ ] As `ana.a`, request Closed on the lead and record a payment. Both save and wait for review.
- [ ] As `ana.a`, open a campaign and save a draft. It saves.
- [ ] As `ana.a`, look for "Confirm Closed", "Confirm payment", "Reassign", "Change price",
      "Archive", "Approve campaign" and commission approval. None of them are clickable.
- [ ] As `admin.a`, open the map. "Plot parcel" is muted with the reason that this is Agent work,
      and no edit, shape edit, owner edit or photo control is offered. "Change price", "Reassign"
      and "Archive" are still offered, because oversight keeps those.
- [ ] As `admin.a`, open Contacts. "Capture" and "Import" are muted with the same reason.
- [ ] As `admin.a`, open Deals. "Request Closed" and "Record payment" are hidden; "Confirm Closed"
      and "Confirm payment" are offered.
- [ ] As `admin.a`, confirm the Closed request and confirm the payment. Both succeed.
- [ ] As `admin.a`, open Campaigns. The draft from `ana.a` shows "Approve" and "Reject" only.
- [ ] As `admin.a`, reassign a lead and change a parcel price. Both succeed.
- [ ] Sign in as `branch.a` (Branch Manager). Every write control is muted as read-only.
- [ ] Sign in as `admin.a` in a suspended workspace. Every write is muted with the read-only
      subscription message.

## Screen fixes found by walking the app (2026-12-12)

A walk as `admin.a`, `admin.b` and `admin.c` found four controls that still offered staff work to
a Tenant Admin. All four are fixed:

- Campaigns "New campaign" was enabled. The desktop uses the API client, and
  `WayPlot/Api/Campaigns/ApiCampaignService.cs` still used the old shared rule. It now uses
  `CanOperationalWork`, so the button is muted with the Agent-work reason.
- Actions "Prepare reminder" used the same stale rule in `WayPlot/Api/Campaigns/ApiMessageService.cs`.
  It now uses `RequireOperationalMutation`.
- The parcel map drawing toolbar ("New parcel", "Undo", "Finish", "Cancel") was muted but still on
  screen. A role that never plots now loses the whole toolbar (`ParcelMapPresenter.CanPlotRole`); a
  read-only workspace keeps it and mutes it with the reason.
- Parcel map "Documents..." stays for a Tenant Admin on purpose, because reading documents is
  oversight. The add control inside the dialog is refused with the Agent-work reason.

## What the tests cover

`WayPlot.Tests/Security/StrictRoleSeparationTests.cs` checks the two gates directly on
`TenantAccessPolicy` with a fake user:

- only an Agent passes `RequireOperationalMutation`, and only a Tenant Admin passes
  `RequireTenantAdmin`;
- `CanPlotParcel`, `CanEditParcel` and `CanEditContact` are Agent-only, and an Agent edits only their
  own parcel or contact;
- a Branch Manager and a Super Admin are refused both halves;
- a read-only Agent is refused with the subscription message;
- a system operation passes both gates, so seeding still writes;
- the screen flag `CanOperationalWork` and the mute reason match the service rule.

The existing suites were updated to the new rule: the campaign authoring tests run as an Agent, the
campaign tests that delete a non-draft campaign run as a Tenant Admin, the record-payment presenter
tests expect the control only for an Agent, the contacts screen tests expect capture and import to be
hidden from a Tenant Admin, and the controller role tables in the API tests expect the same split.

**Not verified:** the manual checklist above was not run. The app and API were not started and no
database was touched during this run.
