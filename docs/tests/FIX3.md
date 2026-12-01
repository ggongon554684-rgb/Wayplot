# FIX3 checklist

Runtime checks are unchecked; this run did not start the app or connect to a database.

## Commission and referral rules cannot be saved

- [ ] First-time save (no rules saved yet) writes version 1 and shows "Commission rules saved as version 1."
- [ ] A second save bumps the version and shows the new version in history.
- [ ] A stale dialog (rules changed elsewhere) shows "Commission rules changed concurrently. Reload and try again." and does not overwrite.
- [ ] A read-only workspace refuses the save with the subscription read-only message.
- [ ] Closing the lead/customer after a successful save creates commission and referral payouts.

## Default rules keep Closed deals working

- [ ] With no saved rules, confirming Closed creates a 5% commission split 50/50 between Agent and Company and a ₱100 fixed referral bonus when a referrer is present.
- [ ] The rules dialog shows "Default rules (version 0). Save to keep these rules for future deals." and saving writes version 1.
- [ ] Saving real rules replaces the fallback for all later deals and for the fully-paid backfill.

## Closed customer cannot be sold again

- [ ] Request Closed from a Closed or Lost lead is refused with "This customer is already finished; a sale cannot be requested again."
- [ ] Request Closed from the configured closing stage still works.
- [ ] Confirm Closed still refuses an already finished lead with "This lead is already finished."

## CSV guide

- [ ] See [FIX3-CSV-GUIDE.md](FIX3-CSV-GUIDE.md) for the file format, mapping, validation, duplicate handling, and step-by-step import checks.

## Changes

1. `CommissionService.TryReadRules` now treats a null or blank rules `Setting` value as "no rules saved yet", so the first save is not refused as corrupt history. `SaveRulesAsync` already reads with `GetByKeyAsync` (tracked), so EF carries the `Version` token; a new regression test guards that behaviour, and no save-path signature changed.
2. `PipelineRules.CanRequestClosed` is the shared lifecycle rule for sale requests. `DealService.RequestClosedAsync` uses it under the pipeline lock: Closed/Lost leads get a clear finished-customer refusal, while a genuine closing-stage configuration race keeps its existing refresh message. Pipeline stages still come only from the configured provider and no enum members were changed.
3. Added `docs/tests/FIX3-CSV-GUIDE.md` with a valid UTF-8 sample CSV, header aliases, field rules, consent/source/parcel behaviour, duplicate handling, rejected-row export, role permissions, and step-by-step UI usage.
4. `CommissionService` now supplies in-memory default rules when no rules row exists: 5% commission, 50% Agent / 50% Company / 0% Branch Manager, ₱100 fixed referral, AfterDownPayment. They are used for Closed-deal payouts, the fully-paid backfill, and the rules dialog's version 0 display; nothing is persisted until an Admin saves. This removes the blocking "Set valid commission and referral rules before confirming Closed" failure while keeping configured rules authoritative.
5. Added database-free regression tests for first save, first-save history, tracked version token, stale version, read-only refusal, default rules display, default payout generation, and Closed/Lost sale refusals.

## Assumptions

- "Controller" means the desktop presenter/service save path; the API currently has only `AuthController` and the desktop app saves rules through `CommissionsPresenter` into `CommissionService`.
- "Cannot be sold when customer is closed" means the lead is at `LeadStage.Closed` or `LeadStage.Lost`; a confirmed deal is already terminal at the deal level.

## Verification

- `dotnet test WayPlot.Tests/WayPlot.Tests.csproj`: passed, 85 passed, 0 failed, 0 skipped.
- `dotnet build WayPlot/WayPlot.csproj`: succeeded, 0 warnings and 0 errors.
- Could not verify actual SQL persistence, EF concurrency-token round trip against SQL Server, dialog runtime behaviour, tooltips, CSV import against a live database, or end-to-end deal/payout creation without starting the app or connecting to a database.
- The UI service `LeadService.GetAllowedMovesAsync` still produces its existing "Closed can only be requested from {stage}." disabled reason for a Closed lead. `LeadService.cs` already had uncommitted changes from another run, so this run did not edit it; the service now refuses the sale with the clear reason when the request is submitted.
