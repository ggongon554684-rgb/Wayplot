# Run CAMP — campaign redesign

Status: implemented and committed on `copilot/campaign-redesign`. Nothing is pushed or merged. The app was not started and no database was touched, so the screen flows below are unverified
and the migration has not been run.

## What changed

### 1. A campaign starts as a draft with a goal, and the audience comes later

- `CreateDraftAsync(CampaignCreateRequest)` writes a `Draft` with `Name`, `Reason`, `Channel`,
  optional `Offer`, `ParcelId`, valid dates and an optional `CampaignGoal`. `AudienceJson` stays
  empty, which is deliberately not `{}` ("everyone").
- The new audience step is `SaveAudienceAsync(Guid, CampaignAudienceSaveRequest)`. It stores the
  confirmed filter in `AudienceJson`, writes one `CampaignAudience` row per eligible person with the
  consent that was true at that moment, and sets `RecipientCount`.
- The screen opens the audience step from **Audience**, on a saved draft, with the saved filter
  preloaded.

### 2. A goal names only a figure the dashboard already computes

`CampaignGoalRules` (pure) offers five parcel metrics and no others:

| Metric | Same rule the dashboard uses |
| --- | --- |
| `LeadsOnParcel` | Leads by region, counted on the inquiry date |
| `OpenLeadsOnParcel` | Open leads KPI |
| `ClosedDealsOnParcel` | Closed value, counted on the confirmation date |
| `CollectedOnParcel` | Collected, counted on the confirmed payment date |
| `PipelineValueOnParcel` | Pipeline value of active Current deals |

"Viewings" is not offered: BI does not compute it. `InvalidReason` refuses an unknown metric, a
target of zero or less, and a window outside 1–365 days.

When the goal is set or changed, `ApplyGoalAsync` reads the same figure for the parcel over the last
90 days and stores two things: `BaselineSnapshot`, the audit sentence a person can read later
(parcel label, figure, dates, read time), and `BaselineMeasure`, the number used for the comparison.
`BaselineMeasure` is an extra column beyond the requested snapshot; it exists so the result does not
have to parse a sentence.

### 3. The result is computed on demand, never stored

`GetResultAsync(Guid)` measures the goal metric from the send time (`MarkedSentAtUtc`, or the oldest
sent log row) to the end of the window, and returns baseline, actual, change, `TargetMet` and a
sentence. Nothing is written, so a corrected payment or a moved lead changes the answer the next time
somebody reads it. The dashboard shows the same numbers in a new `Campaign results` table and chart,
including campaigns whose status is `Deleted`.

### 4. Submit, approve and send check the parcel and the audience again

- Submit refuses a draft with no audience, a last day in the past, and a parcel that is not
  `Available`.
- Approve runs the parcel check again.
- The hand-off (`ExportAsync`) and the mark-as-sent step run it once more. When the lot stopped being
  Available, the campaign goes back to `Draft` with the note
  `Returned automatically: parcel no longer Available.` and nothing is handed off or logged as sent.
- Consent is re-read at the hand-off and at marking sent, so a withdrawn consent becomes a `Skipped`
  row with reason `consent withdrawn` instead of a send.

### 5. Delete keeps the row, the reason and the numbers

- `DeleteAsync` works in every state. A Tenant Admin may delete any campaign; an Agent only their own
  draft; a Branch Manager is read-only; a Super Admin is refused by `TenantAccessPolicy`.
- `Other` needs a note. The call runs in `ExecuteInTransactionAsync`, checks `Version`, cancels any
  prepared (`Exported`) log rows, and stores `DeletionReason`, `DeletionNote`, `DeletedAtUtc`,
  `DeletedByStaffId` and `MetricsSnapshotAtDelete`.
- **Status model:** the campaign gets `Status = CampaignStatus.Deleted` and `IsDeleted` stays false.
  The soft-delete filter would hide an `IsDeleted` row from every BI query, and the dashboard must
  still report why campaigns stop. Reads for the `Deleted` filter and the dashboard accept both the
  new status and old rows that carry `IsDeleted`.
- `GetDeletionBasisAsync` returns the counts (selected, exported, sent, replies, new leads), the lot
  status and a suggested reason: the lot is no longer Available, or the campaign was sent at least
  seven days ago with no reply.

## Schema — one additive migration

`20261211034814_CampaignRedesign`, generated with `dotnet ef migrations add` and applied additively:

- `Campaigns`: `GoalMetric` (TEXT), `GoalTarget`, `GoalWindowDays`, `BaselineSnapshot`
  (max 1000), `BaselineMeasure`, `MetricsSnapshotAtDelete` (max 500).
- `CampaignAudience`: `ConsentSmsAtSelection`, `ConsentEmailAtSelection`, `SelectedAtUtc`,
  `ExcludedReason` (TEXT).
- New index `UX_CampaignAudience_Campaign_Contact`; the old `UX_CampaignAudience_Campaign_Contact_Channel`
  is kept, so the migration only adds.
- Backfill: the per-channel consent flags are rebuilt from the stored `Channel`, `SelectedAtUtc` from
  `ConsentSnapshotAtUtc`, and duplicate `(CampaignId, ContactId)` rows are soft-deleted keeping the
  newest. The data-check queries are in the migration comments.
- Idempotent script: `docs/sql/campaign_redesign.sql`.
- `TenantMigrator.ExpectedLastMigration` and every pin now name `20261211034814_CampaignRedesign`.
  Earlier migrations are untouched.

## Automated checks

`dotnet test WayPlot.Tests/WayPlot.Tests.csproj` — 1004 tests, all pass after the change.

New or updated tests in `WayPlot.Tests/Campaigns/CampaignTests.cs`:

- goal metrics are limited to the five BI figures and "Viewings" is not among them;
- a zero target and a window of 0 or 366 days are refused;
- setting a goal stores the dashboard baseline sentence and the measure;
- the audience step stores only consenting people and replaces rows instead of duplicating them;
- a stale version on the audience save is refused and stores nothing;
- submit refuses a parcel that is not Available;
- marking sent returns the campaign to Draft when the lot stopped being Available;
- the result measures only the window after the send and compares it with the baseline;
- deleting a sent campaign keeps the row with `Status = Deleted` and the metrics snapshot;
- the delete basis suggests `NoResponse` after seven days with no replies;
- the older delete tests now assert the `Deleted` status instead of `IsDeleted`.

`WayPlot.Tests/BusinessIntelligence/BiTests.cs` now pins nine chart cards (the new `Campaign results` card).

## Manual checklist (not run — no app, no database)

1. Open **Campaigns**, press **New**, and check the goal row: metric list, target, window, and the
   hint that names the dashboard figure.
2. Save the draft, press **Audience**, confirm the count, and check the stored rows show the consent
   that was true at that moment.
3. Submit and approve; check the approval card shows the goal text.
4. Prepare the hand-off, then mark sent; check the result block shows baseline, actual, target and
   outcome.
5. Take a lot off **Available**, then submit or approve; check the refusal names the lot and its
   status. Do it again just before marking sent and check the campaign returns to Draft with the note.
6. Delete a sent campaign; check it leaves the working list, appears under the **Deleted** filter, and
   still appears in BI under `Deleted campaigns by reason` and `Campaign results`.
7. Check the delete dialog shows the BI numbers and preselects the suggested reason.
8. As Branch Manager, check every write control is muted; as Super Admin, check no campaign data is
   reachable.

## Not verified

- The migration was not applied to a database, so the backfill statements and the idempotent script
  have not been executed.
- No screenshot or layout check was made for the new goal row, the audience dialog, the result block
  or the BI table.
