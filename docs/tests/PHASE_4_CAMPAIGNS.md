# Phase 4 — Draft-first campaigns, delete with a reason, and the dashboard hand-off

Status: implemented, uncommitted. Visual review deferred (S16): no screenshots, no harness runs.
Branch: `copilot/phase-0-pass-b-checklist` (the tree still held the uncommitted Phase 0 and Phase 3
work, so no new branch could be cut without losing it). Nothing is committed.

## What changed

### 1. A campaign starts as a draft with a reason and no audience

- `ICampaignService.CreateDraftAsync(CampaignCreateRequest)` writes a `Draft` with `Name`, `Reason`
  (required, 500 characters), `Channel`, optional `Offer`, `ParcelId` and valid dates.
  `AudienceJson` is stored empty, which is deliberately not the same as `{}` ("everyone").
- `CampaignDraft` gains `Reason` and the two origin fields; `Validate` refuses a blank reason, so the
  editor cannot save a campaign without one.
- `SubmitAsync` refuses a campaign whose `AudienceJson` is empty with
  `Choose the audience before submitting the campaign.` The check runs before the body check, so the
  reason the draft cannot move on is the audience.

### 2. The audience is chosen later and its consent is snapshotted

- New tenant table `CampaignAudience` (`CampaignAudienceMember`): `CampaignId`, `ContactId`,
  `Channel`, `ConsentSnapshotAtUtc`, plus the usual audit columns, soft-delete filter and `Version`.
  Unique index `UX_CampaignAudience_Campaign_Contact_Channel` filtered to `[IsDeleted] = 0`, so
  re-choosing the audience replaces rows instead of duplicating a person.
- `SelectAudienceAsync(Guid, CampaignAudienceSelection)` re-ran `CampaignAudience.Eligible` (same
  rules as preview and export), replaced the stored rows, and set `RecipientCount`. Superseded: the
  save is now the only writer (see [PHASE_4D_ONE_AUDIENCE_WRITER.md](./PHASE_4D_ONE_AUDIENCE_WRITER.md)).
- The snapshot is a record of what was true when the audience was chosen. Every export and
  mark-as-sent still re-reads consent, so a withdrawn consent is never overridden by an old row.

### 3. Deleting a campaign requires a reason and keeps the row

- `CampaignDeletionReason` (appended enum, text column): `NoResponse`, `NoLeadsGenerated`,
  `LotNoLongerAvailable`, `PriceOrOfferChanged`, `WrongAudience`, `SentInError`, `Other`.
- `DeleteAsync(Guid, CampaignDeleteRequest)`: a Tenant Admin may delete a campaign in any state; an
  Agent only a draft they created; a Branch Manager is refused as read-only; a Super Admin is
  refused by `TenantAccessPolicy`. `Other` needs a note. Runs inside
  `ExecuteInTransactionAsync` and checks the `Version` token.
- The row is kept: `IsDeleted`, `DeletionReason`, `DeletionNote`, `DeletedAtUtc`, `DeletedByStaffId`.
  Deletion is not expressed by `IsDeleted` alone, so the reason survives the global soft-delete
  filter.
- `LoadDeletionReasonsAsync()` counts deleted campaigns per reason (counts only, no names).

### 4. The dashboard reports why campaigns were deleted

- `BiRecords` / `BiSource` gain `DeletedCampaigns`; `BusinessIntelligenceQueries` loads them through
  `IgnoreQueryFilters()` with the caller's scope (Agent: own rows, Branch: own branch).
- `BiCalculator` adds the `campaigns-deleted` donut chart ("Deleted campaigns by reason") and the
  `campaigns-deleted` table (`Deleted`, `Campaign`, `Channel`, `Reason`, `Note`).
  `BiRowAnalysis` explains that row and the next step.
- The dashboard now has eight chart cards; the reflow test pins eight.

### 5. "Create campaign from this"

- The drilldown dialog (`BiDrilldownDialog`) has a `Create campaign from this` button, shown only when
  the Campaigns screen is in the workspace. It is enabled when a row is selected and returns a
  `BiCampaignSeed` (card key, row key, title, note).
- `BusinessIntelligenceView.CreateCampaignRequested` hands the seed to the shell;
  `MainShell.StartCampaignFromDashboard` switches to **Campaigns** with a pending seed.
- `CampaignsView.PendingCampaignSeed` opens the editor on the first load: the draft is written with
  the reason and the origin (`OriginKpiKey`, `OriginRowKey`), then the editor opens so the message and
  audience are chosen there.

### 6. Fitting the filter row at 1100 px

- The dashboard filter card now holds two flow rows in a `TableLayoutPanel`: the filters on the left
  and the buttons on the right. The filters wrap inside their row, and the buttons move to a second
  row when the window cannot hold both (`FilterCardLayout.PlaceActions`).
- `BusinessIntelligenceView.RefreshFilterCard` measures the wrapped rows on every layout pass and
  sets the card's content height and the page row height from them. Nothing is clipped at the 765 px
  the shell leaves this view in the 1100 px window.

### 7. Migration and pins

- One additive tenant migration: `20261210144257_Phase4CampaignDeletion`
  (7 new `Campaigns` columns, 2 indexes, the `CampaignAudience` table, 1 FK).
- `TenantMigrator.ExpectedLastMigration` is bumped to that migration.
- Idempotent script: `docs/sql/phase4.sql` (134 lines, generated with `dotnet ef migrations script
  --idempotent` from `20261202071749_ArchiveServiceCases` to the new migration).
- No earlier migration was edited. `WayPlot.sync` was not touched.

## Automated checks

| Command | Result |
| --- | --- |
| `dotnet build WayPlot.domain` | 0 warnings, 0 errors |
| `dotnet build WayPlot.infrastructure` | 0 warnings, 0 errors |
| `dotnet build WayPlot.api` | 0 warnings, 0 errors |
| `dotnet build WayPlot` | 0 warnings, 0 errors |
| `dotnet test WayPlot.Tests` | 966 passed, 0 failed |

New tests (in `CampaignTests` and `BiTests`):

- `A_draft_can_be_started_with_a_reason_and_no_audience`
- `Starting_a_draft_without_a_reason_is_refused`
- `Choosing_the_audience_stores_the_consent_snapshot`
- `A_draft_with_no_audience_cannot_be_submitted`
- `A_tenant_admin_deletes_any_state_with_a_reason_and_the_row_is_kept`
- `An_agent_deletes_only_their_own_draft`
- `The_other_reason_needs_a_note`
- `A_branch_manager_cannot_delete_and_a_super_admin_is_refused`
- `Deleted_campaigns_stay_on_the_dashboard_with_their_reason`
- `Filter_card_grows_to_hold_every_filter_at_the_minimum_window`

## Manual checklist

Work on a copy or a development database. These steps change data.

1. Sign in as Tenant Admin. Open **Business intelligence**. Make the window as small as it allows.
   - [ ] The filter card shows every filter and both buttons. Nothing is cut off, and the card is
     taller than one row of filters.
   - [ ] Widen the window: the buttons move back beside the filters, and the card shrinks to one
     filter row.
2. Open a KPI card, select a row, press **Create campaign from this**.
   - [ ] The Campaigns screen opens, and the editor shows the campaign name and a reason that names
     the card and the row.
   - [ ] Save the draft. The list shows the new draft with `Draft`.
3. Select the draft, press **Submit** before choosing an audience.
   - [ ] The screen says `Choose the audience before submitting the campaign.`
4. Choose an audience in the editor and save, then submit.
   - [ ] The status becomes `Waiting for approval`.
5. As Tenant Admin, select a campaign in any state and press **Delete**.
   - [ ] The dialog lists the seven reasons. Pressing **Delete** with `Other reason` and no note
     keeps the button muted and says a note is needed.
   - [ ] Choose `No leads generated`, add a note, press **Delete**. The campaign leaves the list.
6. Open **Business intelligence** and press the `Deleted campaigns by reason` chart.
   - [ ] The donut has a slice for `No leads generated`, and its table lists the campaign with the
     reason and the note.
7. Sign in as an Agent who created a draft.
   - [ ] **Delete** is enabled on their own draft only. On any other row it is muted with a reason.
   - [ ] On their own submitted campaign it is muted.
8. Sign in as Branch Manager.
   - [ ] The Campaigns screen is read-only: no **New campaign**, no **Delete**.
9. Sign in as Super Admin.
   - [ ] No campaign data is reachable (the screen is not in the workspace).
10. Database check (`docs/sql/phase4.sql` shows the same objects):
    - [ ] `Campaigns` has `Reason`, `OriginKpiKey`, `OriginRowKey`, `DeletionReason`, `DeletionNote`,
      `DeletedAtUtc`, `DeletedByStaffId`.
    - [ ] `CampaignAudience` exists with its unique index.
    - [ ] A deleted row still exists with `IsDeleted = 1` and a `DeletionReason`.

## What I could not verify

- Visual review deferred (S16). No screenshot or pixel check was made, so the filter card's look and
  the new dialog's look were not seen.
- No database was opened. The migration was generated, not applied, so its SQL was not run against a
  real database. `docs/sql/phase4.sql` is the same script EF produced.
- The dashboard hand-off was not clicked through; only the domain rules and the layout heights are
  covered by tests.
- The API routes (`/create`, `/{id}/audience`, `/{id}/delete`, `/deletion-reasons`) were built but not
  called against a running `WayPlot.api`.
