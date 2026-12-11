# Phase 4d — one writer of the audience and its count

Status: implemented, uncommitted. Visual review deferred (S16): no screenshots, no harness runs.

## What changed

`SaveCampaignAsync` is now the only code path that writes a campaign's audience rows or its
`RecipientCount`.

### Removed

- `ICampaignService.SelectAudienceAsync(Guid, CampaignAudienceSelection)` and its implementation.
- `ApiCampaignService.SelectAudienceAsync` and the `POST api/v1/campaigns/{id}/audience` route.
- The `CampaignAudienceSelection` request record, which nothing else used.
- The `RecipientCount` write in `SubmitAsync`. Submit still runs `CampaignAudience.Preview` and still
  refuses an empty audience with `Nobody in this audience has consented…` or `This audience is
  empty…`, but it no longer changes the stored count.

### Kept

- `SaveCampaignAsync` writes the campaign, the promotions, the audience rows and the count in one
  `ExecuteInTransactionAsync` with one save.
- Export, submit and mark-as-sent still re-read consent. The snapshot is a record of when the audience
  was chosen, never a promise to send.

### Behaviour the reader may notice

A campaign's recipient count now changes only when the campaign is saved. If the audience shrinks
between the save and the submit, the list keeps the saved count until the next save. The submit
message still names the number of people eligible at that moment.

## Files changed

- `WayPlot.domain/Services/Campaigns/ICampaignService.cs` — method removed.
- `WayPlot.domain/Services/Campaigns/CampaignService.cs` — method removed; submit no longer writes the
  count.
- `WayPlot.domain/Contracts/Campaigns/CampaignContracts.cs` — `CampaignAudienceSelection` removed.
- `WayPlot/Api/Campaigns/ApiCampaignService.cs` — method removed.
- `WayPlot.api/Controllers/Shared/Campaigns/CampaignsController.cs` — `/audience` route removed.
- `WayPlot.Tests/Campaigns/CampaignTests.cs` — `Choosing_the_audience_stores_the_consent_snapshot` replaced by
  `Only_the_save_path_stores_the_audience_and_the_consent_snapshot`.
- `docs/DESIGN_CONTRACT.md` — the one-writer rule.

## Automated checks

| Command | Result |
| --- | --- |
| `dotnet build WayPlot` | 0 warnings, 0 errors |
| `dotnet build WayPlot.api` | 0 warnings, 0 errors |
| `dotnet test WayPlot.Tests` | 986 passed, 0 failed |

## Manual checklist

1. **Campaigns**, **New campaign**: fill name, reason, message, audience. Save.
   - [ ] The row shows a recipient count.
2. Remove a person's consent, then **Submit** the draft without saving again.
   - [ ] The submit succeeds or refuses on the real consent, and the list count stays as saved.
3. Re-open and save the draft.
   - [ ] The count follows the new eligible number.
4. Call `POST /api/v1/campaigns/{id}/audience` from a REST client.
   - [ ] It returns 404: the route no longer exists.

## What I could not verify

- Visual review deferred (S16).
- The app and the API were not started, so the screen and the 404 were not seen. The rule is covered
  by the service test only.
- No schema change in this run, so no database update was needed.
