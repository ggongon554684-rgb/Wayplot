# Pipeline summary and approved-contact visibility checklist

Branch: `copilot/pipeline-summary` (isolated worktree from HEAD, so the other run's uncommitted work is untouched).

Runtime checks are unchecked: this run did not start the app or connect to a database.

## Approved customer must stay in Contacts

- [ ] Open Contacts, select the **Customers** filter, approve a Closed request for one of those customers, and confirm the row is still listed (its Kind now reads `Client`).
- [ ] The **Clients** filter still shows only clients; **Landowners** still shows only landowners; **All** still shows everyone.
- [ ] Confirm the contact's record, deals and balance can still be opened after approval.

## Pipeline tab replaced by Pipeline summary

- [ ] The shell shows **Pipeline summary** and no longer shows a **Pipeline** tab.
- [ ] The summary lists every lead with Stage, Contact, Parcel, Agent, Days in stage, Last activity, Closed request and Deal status.
- [ ] The "Leads by stage" chips show the configured stage names and per-stage counts, in provider order.
- [ ] Stage names come from configuration: rename a configurable stage, refresh, and the chip and rows use the new name.
- [ ] Search, parcel filter and agent filter reload the summary; **Include closed and lost** is on by default and can be turned off.
- [ ] Selecting a lead and pressing Enter (or double-clicking) opens that contact in the Contacts tab.
- [ ] Tenant Admin sees **Configure stages** and can save stage changes; Agent and Branch Manager do not see the button.
- [ ] A muted/disabled control shows its tooltip reason; keyboard Tab order reaches filters, Refresh and the list.

## Changes

1. `ContactService.MatchesKindFilter` (new) keeps an approved `Client` visible under the **Customers** filter. `Client` remains set automatically on deal confirmation — no established rule was changed, and `ListPeopleAsync` is the only caller affected.
2. `PipelineSummaryPresenter` (new) loads `PipelineBoardDto` through the existing `LeadService.GetPipelineBoardAsync`, so role/scope checks, the `IPipelineStageProvider` stage names/order and the configured closing stage all stay authoritative. It exposes stage-configuration methods through the existing `PipelineConfigService`.
3. `PipelineSummaryView` + Designer (new) replace the board with a read-only list, per-stage count chips, filters, a refresh button, and an admin-only Configure stages button. Select-and-Enter / double-click hands the contact id back to the shell.
4. `MainShellPresenter`, `MainShell` and `Program.cs` swap the `pipeline` tab for `pipeline-summary` and register the new view/presenter.

## Assumptions

- "Must not disappear" means the approved contact remains visible in Contacts under **Customers**; the `Client` status label is kept because deal confirmation sets it automatically and the balance column depends on it.
- "Remove the pipeline tab" means replace it in the shell. The old `PipelineView`/`PipelinePresenter` source files are retained as unreferenced code; deleting them was not required to remove the tab.
- Closed and lost leads are included by default in the summary so no lead is hidden; the checkbox can hide leads older than 30 days.

## Verification

- `dotnet build WayPlot/WayPlot.csproj`: succeeded, 0 warnings, 0 errors.
- `dotnet test WayPlot.Tests/WayPlot.Tests.csproj`: passed, 89 passed, 0 failed, 0 skipped (85 pre-existing plus 4 new visibility tests).
- Could not verify: runtime rendering, tooltips, filter behaviour, stage-configuration save, or the Contacts reload after approval against a live database. No app or database was started.
