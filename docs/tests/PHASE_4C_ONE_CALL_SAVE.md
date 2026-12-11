# Phase 4c — one-call campaign save, and the promotions junction table

Status: implemented, applied to the three development tenant databases, uncommitted.
Visual review deferred (S16): no screenshots, no harness runs.

## 1. Saving a campaign is one call and one transaction

`ICampaignService.SaveCampaignAsync(CampaignDraft)` writes the campaign, its promotions and its
audience in one `ExecuteInTransactionAsync` block, with one `SaveAsync`. There is no second call that
could succeed while the first fails.

- A new draft is created inside the same transaction: the campaign row, the `CampaignPromotions` rows
  and the `CampaignAudience` rows are written together.
- An existing draft is checked for edit permission and the `Version` token inside the transaction.
- The audience is computed with `CampaignAudience.Eligible` (same rules as preview and export), its
  consent snapshot is stored, and `RecipientCount` is set from it.
- A failure at any step rolls the whole save back, and the caller reads
  `The campaign could not be saved. Try again.`
- The old three-call chain in `CampaignsPresenter.SaveAsync` is gone: the presenter makes one call.

Endpoint: `POST api/v1/campaigns/save`. The older `/draft`, `/{id}/audience` and `/{id}/delete` routes
stay for compatibility, but the desktop screen no longer chains them.

## 2. Promotions are a junction table (N-05)

- New tenant table `CampaignPromotions` (`Id`, `CampaignId` FK, `Label`), plus the usual audit
  columns, soft-delete filter and `Version`.
- Unique index `UX_CampaignPromotions_Campaign_Label` filtered to `[IsDeleted] = 0`, so one campaign
  cannot hold the same label twice.
- `Campaigns.PromotionsJson` is dropped. The migration backfills first: each JSON array element
  becomes one row per campaign through `OPENJSON`, de-duplicated, then the column is dropped.
- `Campaign.Promotions` is the collection the service reads and replaces. `CampaignDetail.Promotions`
  keeps its shape, so the editor and the screen are unchanged.

## 3. Database update (done)

`dotnet ef database update` ran against every tenant database in `WayPlot_Master`:

| Database | Applied | Campaigns | Promotion rows | `PromotionsJson` left |
| --- | --- | --- | --- | --- |
| `WayPlot_TenantA` | Phase4CampaignDeletion, Phase4cCampaignPromotions | 0 | 0 | no |
| `WayPlot_TenantB` | Phase4CampaignDeletion, Phase4cCampaignPromotions | 7 | 5 | no |
| `WayPlot_TenantC` | Phase4CampaignDeletion, Phase4cCampaignPromotions | 0 | 0 | no |

`TenantB` held the only campaign data. Its 7 campaigns produced 5 promotion rows, because some
campaigns had no promotions and a repeated label counts once.

`TenantMigrator.ExpectedLastMigration` is now `20261210151558_Phase4cCampaignPromotions`.
Idempotent script: `docs/sql/phase4c_promotions.sql`.

## Files changed

Created:

- `WayPlot.infrastructure/Migrations/Tenant/20261210151558_Phase4cCampaignPromotions.cs` and
  `.Designer.cs` (the backfill SQL is written by hand in `Up`)
- `docs/sql/phase4c_promotions.sql`
- `docs/tests/PHASE_4C_ONE_CALL_SAVE.md`

Modified:

- `WayPlot.domain/Entities/Campaigns/Campaigns.cs` — `PromotionsJson` removed; `Promotions` collection and the
  `CampaignPromotion` entity added.
- `WayPlot.domain/Services/Campaigns/CampaignService.cs` — `SaveCampaignAsync`,
  `ReplacePromotionsAsync`, `PromotionsOf`; the JSON helpers are gone.
- `WayPlot.domain/Services/Campaigns/ICampaignService.cs` — `SaveCampaignAsync`.
- `WayPlot.domain/Repositories/Campaigns/ICampaignRepositories.cs` — promotions read/add/remove.
- `WayPlot.infrastructure/Data/TenantDbContext.cs` — `CampaignPromotions` set, configuration, index.
- `WayPlot.infrastructure/Repositories/Campaigns/CampaignRepositories.cs` — promotions, and `Include` on the
  campaign reads.
- `WayPlot.infrastructure/Tenancy/TenantMigrator.cs` — expected last migration.
- `WayPlot/Api/Campaigns/ApiCampaignService.cs` — `SaveCampaignAsync` route.
- `WayPlot.api/Controllers/Shared/Campaigns/CampaignsController.cs` — `POST save`.
- `WayPlot/Presenters/Shared/Campaigns/CampaignsPresenter.cs` — one call.
- `WayPlot.Tests/Campaigns/CampaignTests.cs` — promotion fakes, a failing save, the transaction rollback in the
  fake unit of work, and two new tests.

## Methods added

- `CampaignService.SaveCampaignAsync(CampaignDraft)`
- `CampaignService.ReplacePromotionsAsync(ITenantUnitOfWork, Campaign, IReadOnlyList<string>?)`
- `CampaignService.PromotionsOf(Campaign)`
- `ICampaignRepository.ListPromotionsAsync/AddPromotion/RemovePromotion`
- `ApiCampaignService.SaveCampaignAsync`, `CampaignsController.SaveCampaignAsync`

## Automated checks

| Command | Result |
| --- | --- |
| `dotnet build WayPlot` | 0 warnings, 0 errors |
| `dotnet test WayPlot.Tests` | 986 passed, 0 failed |

New tests:

- `Saving_a_campaign_stores_the_draft_its_promotions_and_its_audience_in_one_call`
- `A_failed_save_stores_no_draft_its_promotions_or_its_audience` — the fake unit of work now restores
  its tables when the operation throws, which is what a real transaction does.

## Manual checklist

1. Start `WayPlot.api` and the app. Sign in as Tenant Admin.
2. **Campaigns**, **New campaign**: name, reason, two promotions, an audience, save.
   - [ ] The list shows one draft with the promotion count and the recipient count.
   - [ ] Re-open it: both promotions and the audience are there.
3. Save the same campaign again after removing a promotion.
   - [ ] Only the new set is shown; no duplicate label appears.
4. Stop SQL Server (or point the app at a bad database), then save a new campaign.
   - [ ] One error message appears, and the campaign list has no new draft.
5. In SSMS, `SELECT * FROM CampaignPromotions`:
   - [ ] One row per label per campaign, and `Campaigns` has no `PromotionsJson` column.

## What I could not verify

- Visual review deferred (S16).
- The tenant databases were migrated, and the row counts above were read from SQL. The app was not
  started, so no campaign was saved through the screen.
- The rollback test runs against the fake unit of work. SQL Server rollback is EF's own behaviour and
  was not exercised by forcing a database failure.
- `TenantB`'s backfill could not be compared with its old JSON, because the column is gone. The count
  (5) is what the migration produced.
