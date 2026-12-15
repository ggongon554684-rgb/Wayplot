# Phase 4b — the proper campaign flow, BI click-through, and the Campaigns screen split

Status: implemented, uncommitted. Visual review deferred (S16): no screenshots, no harness runs.
Branch: `copilot/phase-0-pass-b-checklist` (the tree still holds the uncommitted Phase 0, 3 and 4
work, so no new branch was cut). Nothing is committed.

## 1. Creating a campaign, in the order the rules ask for

Before this run the editor sent one `SaveDraftAsync` call. The campaign was never written as a draft
first, and the consent snapshot from `SelectAudienceAsync` was never taken by the screen.

The Campaigns screen now creates a campaign in this order, from one presenter call:

1. `CampaignService.CreateDraftAsync` writes the draft: name, reason, channel, offer, parcel, dates.
   No audience exists yet.
2. `CampaignService.SaveDraftAsync` stored the message, promotions and the audience filter. (Phase 4c
   folded this and step 3 into one `SaveCampaignAsync` call inside one transaction.)
3. `CampaignService.SelectAudienceAsync` ran the audience rules again and stored one
   `CampaignAudience` row per eligible person with `ConsentSnapshotAtUtc`. `RecipientCount` followed.
   (Phase 4c folded steps 2 and 3 into `SaveCampaignAsync`; Phase 4d removed `SelectAudienceAsync`
   altogether, so the save is the only writer.)

`CampaignsPresenter.SaveAsync(CampaignDraft)` does these three steps. The view still makes one call
and shows one message, so the sequence is not the screen's business. If the draft saves but the
audience does not, the message says exactly that: `The draft was saved, but its audience was not
stored. …`

A draft may now be saved before the message is written:

- `CampaignService.Validate` no longer refuses an empty body. It still enforces the 2000-character
  limit and every other draft rule.
- `SubmitAsync` still refuses an empty body with `Write the message before submitting it.`, after the
  audience check, so the reader is told the first thing that stops the campaign.
- `CampaignDialog.Save` no longer refuses an empty message. It still requires a name and a reason.

The "Create campaign from this" path uses the same presenter call, so it also snapshots the audience.

## 2. BI analysis on every click

Both BI surfaces now explain a row and both offer the same hand-offs:

| Click | Table | Row explanation | Open the record | Create campaign |
| --- | --- | --- | --- | --- |
| KPI card | yes | yes | when the screen exists | yes |
| Chart bar / slice / month | yes, that category only | yes | when the screen exists | yes |
| Chart background / Enter | enlarged chart and every row | yes | when the screen exists | yes (new) |

`BiChartDetailDialog` gained `Create campaign from this`, the same rule as the table dialog: it is
shown only when the Campaigns screen is in the workspace, enabled when a row is selected, and returns
a `BiCampaignSeed` (card key, row key, title, note). `BusinessIntelligenceView.OpenChartDetail` hands
the seed to the shell, which opens Campaigns with the pending draft.

Both dialogs use the same seed shape, so a campaign started from the enlarged chart carries the same
card and row keys as one started from the table.

## 3. MVC split: the Campaigns screen rules left the view

New `WayPlot/Presenters/Shared/Campaigns/CampaignsScreenState.cs`:

- `CampaignFilter` — `Active`, `Finished`, `Cancelled`, `Archived` (moved out of the view).
- `CampaignButtonState(Visible, Enabled, Reason)`.
- `CampaignsScreenState.Matches(CampaignListItem, CampaignFilter)` — the Show filter.
- `CampaignsScreenState.For(selected, canWrite, canReview, canDeleteAny)` — every toolbar button's
  visible, enabled and reason values.

`CampaignsView.ApplyAvailability` now maps that answer to `ButtonAvailability` and keeps only the
button styling. The rules that decide who may press what are in one presentation class, with no
window, service or database, so they are tested headlessly.

Rules kept exactly as before, plus the Phase 4 delete rule:

- No write permission: New, Edit, Submit, Export, Mark sent, Cancel, Delete, Archive are hidden.
- A role that may write but has no selection reads `Select a campaign first.` on a muted button.
- Approve and Reject are visible to a reviewer, muted with `Nothing is waiting for approval. Submit
  the draft first.` unless the row waits for approval.
- Delete: a Tenant Admin may delete any state; an Agent only their own draft, otherwise the button is
  muted with `Agents may delete only their own draft campaigns.`; an archived row reads `This
  campaign is already archived.`

## Files changed

Created:

- `WayPlot/Presenters/Shared/Campaigns/CampaignsScreenState.cs`
- `WayPlot.Tests/Campaigns/CampaignsScreenStateTests.cs`
- `docs/tests/PHASE_4B_CAMPAIGN_FLOW.md`

Modified:

- `WayPlot.domain/Services/Campaigns/CampaignService.cs` — `Validate` allows an empty draft body.
- `WayPlot/Presenters/Shared/Campaigns/CampaignsPresenter.cs` — `SaveAsync` creates the draft, saves
  it, then stores the audience snapshot.
- `WayPlot/Views/Shared/Campaigns/CampaignsView.cs` — `ApplyAvailability` and `MatchesSelectedFilter`
  use the new presentation class; local filter enum removed.
- `WayPlot/Views/Shared/Campaigns/CampaignDialog.cs` — `Save` no longer requires the message.
- `WayPlot/Views/Shared/BusinessIntelligence/BiChartDetailDialog.cs` — `Create campaign from this`,
  `RequestedCampaign`, `ShowChart(..., canCreateCampaign)`.
- `WayPlot/Views/Shared/BusinessIntelligence/BusinessIntelligenceView.cs` — passes the seed from the
  enlarged chart.
- `docs/DESIGN_CONTRACT.md` — one sentence on the draft body rule.

## Methods added

- `CampaignsScreenState.Matches(CampaignListItem, CampaignFilter)`
- `CampaignsScreenState.For(CampaignListItem?, bool, bool, bool)`
- `CampaignButtonState.Shown(bool, string?)`
- `CampaignsView.Availability(Button, CampaignButtonState, ButtonKind)` and the `bool` overload
- `BiChartDetailDialog.CreateCampaign()`
- `BiChartDetailDialog.ShowChart(..., bool canCreateCampaign)` (signature extended, default false)

## Automated checks

| Command | Result |
| --- | --- |
| `dotnet build WayPlot` | 0 warnings, 0 errors |
| `dotnet test WayPlot.Tests` | 984 passed, 0 failed |

New tests:

- `CampaignsScreenStateTests.The_show_filter_keeps_only_its_own_rows` (9 cases)
- `An_archived_campaign_is_listed_only_under_archived`
- `A_tenant_admin_may_delete_a_campaign_in_any_state`
- `An_agent_deletes_only_their_own_draft_and_reads_why_otherwise`
- `The_delete_button_is_muted_on_no_selection_and_on_an_archived_row`
- `A_read_only_session_sees_no_writing_button_at_all`
- `Review_is_offered_only_while_a_campaign_waits_for_approval`
- `Export_and_mark_sent_follow_the_row_and_explain_their_order`
- `Archive_appears_only_when_the_row_can_be_archived`
- `CampaignTests.A_draft_may_be_saved_before_the_message_is_written`

## Manual checklist

1. **New campaign**, Tenant Admin: leave the message empty, fill name and reason, save.
   - [ ] The campaign appears as `Draft` and the list shows a recipient count.
2. Open the draft, write the message, save.
   - [ ] The status stays `Draft`; no error appears.
3. Press **Submit**.
   - [ ] `Waiting for approval`. Select a campaign, press **Delete**: the dialog asks for a reason.
4. **Submit** a draft whose message is empty.
   - [ ] `Write the message before submitting it.`
5. **Business intelligence**, Tenant Admin: click a chart background to enlarge it.
   - [ ] The enlarged view has **Create campaign from this**. Select a row and press it.
   - [ ] Campaigns opens with a draft named after the chart and the row, and a reason that says where
     it came from.
6. Do the same from a KPI table and from one chart bar.
   - [ ] Both give the same behaviour and the same reason wording.
7. Sign in as an Agent.
   - [ ] On another agent's draft, **Delete** is muted and the tooltip says agents may delete only
     their own draft.
8. Sign in as Branch Manager.
   - [ ] No **New campaign**, no **Delete**; the list and **Refresh** still work.

## What I could not verify

- Visual review deferred (S16). The dialogs, the toolbar and the enlarged chart were not seen.
- No database was opened. The `CampaignAudience` rows from step 3 of the flow were not checked in
  SQL; only the service rules are covered by tests.
- The three service calls in `SaveAsync` were not timed. Responsiveness was not measured, and no
  batching was changed.
- The MVC split covers the Campaigns screen only. Views that still import domain services:
  `MainShell`, `BusinessIntelligenceView`, `CampaignsView`, `CampaignDeletionDialog`, `ActionsView`,
  `ActionRulesDialog`, `LeadScoringRulesDialog`, `ParcelMapView`, `ContactsView`, `LeadFileDialog`,
  `LogInteractionDialog`, `RecordLandownerPayoutDialog`, and the unreferenced `PipelineView`. Most use
  DTOs or save handlers, but a screen-by-screen pass is still needed.
