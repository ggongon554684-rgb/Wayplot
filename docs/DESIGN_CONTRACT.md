# WayPlot Design Contract

## Conventions

- Services return `ServiceResult<T>` and expose success/failure through `Ok`, `Message`, and `Value`.
- `TenantAccessPolicy` performs role and scope checks. Super Admin is refused tenant access; Branch Manager reads are branch-scoped. The only Branch Manager write is assigning work (leads, contacts, parcels) to Agents inside its own branch.
- Repository entities are tracked for mutations and short-lived unit-of-work contexts are disposed after operations. Mutations use `ExecuteInTransactionAsync` and the entity `Version` concurrency token.
- Existing domain events such as `LeadCaptured`, `LeadStageChanged`, `DealChanged`, `PaymentConfirmed`, and `PayoutChanged` remain the change-event surface.
- Admin setting and assignment changes also dispatch `TenantSettingChanged`, `PipelineConfigChanged`, `StaffChanged`, `ContactChanged`, and `ParcelChanged` events.
- Later screens use the domain DTOs and service methods below instead of entities.

## Contact duplicate rules

Non-deleted contacts have unique phone numbers under `UX_Contact_Phone` and unique non-null emails under `UX_Contact_Email`; blank and null emails do not collide. Contact capture trims and lowercases email through `TryNormalizeEmail` before lookup or save. `FindByPhoneOrEmailAsync` still tries phone first. If a concurrent capture wins either unique index, the losing capture looks up the contact again in a fresh unit of work and records the existing duplicate inquiry instead of exposing a database error.

## Parcel and staff rules

- Agents and Tenant Admins may create parcels. Tenant Admins may edit any parcel; Agents may edit only parcels assigned to them. Only Tenant Admins may change parcel prices or archive parcels. Tenant Admins may reassign any parcel; a Branch Manager may reassign a parcel only to an Agent in its own branch.
- Branch Managers with an assigned branch may read parcel lists, details, and owners tenant-wide by design (Run E); parcel reads are not branch-filtered. A Branch Manager's only parcel write is reassignment.
- `TenantStaffProvisioner` provisions/reconciles tenant Staff rows from Master logins. `SessionStarter` creates a missing Staff row or updates its login identity fields at sign-in. `Staff.BranchId` is the only branch source for tenant scope; `SessionStarter` copies it into the session.
- Payment receipt numbers are unique among non-deleted payments (`UX_Payment_Receipt`).
- `Parcel.AreaSqm` is stored metadata (the draw flow may prefill it); the service checks only that it is greater than zero and does not compare it with polygon geometry.
- Tier A has no parcel review or approval step.

## B3 methods and rules

| Area | Method | Caller | Rule |
|---|---|---|---|
| Deal summary | `DealService.GetDealSummaryAsync(Guid)` | Scoped roles | Agent sees only own deals; Admin/Branch scope applies. |
| Deal summaries | `DealService.GetDealSummariesForContactAsync(Guid)` | Scoped roles | Newest deal cards for one contact; Agent sees own deals only. |
| Status refresh | `DealService.RefreshDealStatusesAsync()` | Agents/Tenant Admins refresh; Branch Managers get a no-op; Super Admin and unauthenticated callers are refused | Sets confirmed nonterminal deals `Current` or `Overdue` as of `TimeProvider`; Version conflicts skip. Branch Managers get `Success(false)` with no writes; other refusals use the standard mutation message. |
| People | `ContactService.ListPeopleAsync(PeopleFilter)` | Tenant-readable roles | Contacts follow Run E; owners follow parcel visibility; merge only by normalized digits. |
| Add lead | `LeadService.AddLeadForContactAsync(Guid, Guid, string?, Guid?)` | Agent/Admin | Available parcel, one open lead per lot, Agent owns assignment; Admin uses supplied/contact agent or refuses. |
| Switch lot | `LeadService.SwitchLotAsync(Guid, Guid, string?)` | Agent/Admin | Eligible open lead only; creates new lead and loses old lead in one transaction. |
| Pipeline | `LeadService.GetPipelineBoardAsync(PipelineFilter)` | Scoped roles | `IPipelineStageProvider` supplies New, active configurable stages by sort order, Closed, Lost; Closed/Lost default to last 30 days. |
| Allowed moves | `LeadService.GetAllowedMovesAsync(Guid)` | Scoped roles | The provider's position defines the next one-step move; Lost remains available under its existing rule and Closed remains the deal request flow. |
| Pipeline configuration | `PipelineConfigService.GetAsync`, `GetAllForAdminAsync`, `SaveAsync` | Pipeline-readable roles / Tenant Admin saves | Stores versioned history in Setting `PipelineStages`; JSON stage keys are text. New is first, Closed/Lost are fixed last, and the last active configurable stage is the closing stage. A stage with open leads cannot be switched off; at least one configurable stage stays active. Save uses the Setting Version token and raises `PipelineConfigChanged`. Saves, stage moves and Closed requests serialize on a tenant-database transaction lock; the save checks SQL open-lead counts and writes the Setting under that lock. |
| Timeline | `LeadService.GetLeadTimelineAsync(Guid)` | Scoped roles | Merges history, interactions and existing deal fields, newest first and local time. |
| Reassignment | `LeadService.ReassignLeadAsync`, `ReassignContactAsync` | Tenant Admin; Branch Manager inside its branch | Active Agents only; Tier C cross-branch moves refuse; a Branch Manager cannot move a record outside its branch or to an Agent of another branch; history/deals/payouts are preserved. |
| Bulk reassignment | `LeadService.ReassignAllFromAgentAsync`, `PreviewReassignAllFromAgentAsync` | Tenant Admin | Read-only count preview, then one move of every contact, open lead and parcel; Tier C cross-branch moves refuse. |
| Staff | `StaffService.ListStaffAsync()` | Admin/BranchManager | Admin sees tenant staff; Branch Manager sees the own branch and scoped counts. |
| Staff mutations | `StaffService.DeactivateAsync(Guid, int)`, `ReactivateAsync(Guid, int)`, `ChangeBranchAsync(Guid, Guid, int)` | Tenant Admin | Soft-deactivate only; refuse self and last active Tenant Admin; Agents with open leads or available parcels must be reassigned first. Branch changes require Tier C and an existing branch. Version conflicts refuse cleanly. |
| Branch list | `StaffService.ListBranchesAsync()` | Tenant Admin, Tier C | Only existing tenant branches are returned for staff assignment. |
| Review queue | `DealService.GetAdminReviewQueueAsync()` | Tenant Admin | Lists unconfirmed Closed requests and payments awaiting confirmation. Confirmation and return actions use the existing DealService methods. |
| Commission rules | `CommissionService.GetRulesAsync`, `SaveRulesAsync` | Tenant Admin | Versioned history; JSON writes `CommissionCalculationType` and `CommissionPayableTiming` as text while accepting legacy numeric enum values. Commission amount overrides may target an active Agent or existing parcel; an Agent override wins when both match. Shares and referral rules remain global. |
| Company profile | `CompanyProfileService.GetAsync`, `SaveAsync(CompanyProfileRequest)` | Tenant-readable roles / Tenant Admin saves | Stores name, contact numbers, email and document address in the `CompanyProfile` Setting JSON with Version, ChangedAtUtc and ChangedBy. Length limits: 150, 200, 254 and 500 characters respectively. |

## SC1 service cases

| Area | Method | Caller | Rule |
|---|---|---|---|
| Case list | `ServiceCaseService.ListForPartyAsync(Guid?, Guid?)` | Agent, Tenant Admin, Branch Manager | Requires a contact or owner. Uses existing Run E/FIX1 repository scopes; an Agent cannot see complaints naming them. Branch Manager complaint details and resolution notes are omitted. |
| Complaint review list | `ServiceCaseService.ListOpenComplaintsAsync()` | Tenant Admin and scoped read roles | Returns unresolved complaints in the caller's scope; Agent-subject complaints are excluded. Tenant Admin Review uses this list. |
| Record case | `ServiceCaseService.RecordAsync(RecordServiceCaseRequest)` | Agent, Tenant Admin | Requires a contact or owner; links must match the party. Closed/Lost leads and landowners are valid. Feedback requires a 1–5 rating and is created Resolved without resolution fields. |
| Complaint review | `StartReviewAsync(Guid)`, `AssignAsync(Guid, Guid)` | Tenant Admin | Only an Open complaint can start review. Assignment is limited to an active Tenant Admin or Agent who is not the subject. |
| Resolve | `ResolveAsync(Guid, string?)` | Recording Agent for own Inquiry; Tenant Admin for Complaint | Inquiry resolves from Open. Complaint resolves only from InReview; a resolution note is required. If the subject is a Tenant Admin, another active Tenant Admin must resolve it. |
| Reopen | `ReopenAsync(Guid)` | Tenant Admin | A resolved Inquiry or Complaint returns to Open and clears resolution time and actor. Feedback cannot be reopened. |
| Inquiry conversion | `ConvertInquiryToLeadAsync(Guid, Guid, string?)` | Agent within Run E scope; Tenant Admin | Contact Inquiry only; parcel must be Available. Existing `LeadService.AddLeadForContactAsync` and case resolution share one unit of work and transaction. |

- `ServiceCase` is separate from `Interaction`: interactions remain the historical log; service cases represent work that needs handling. New Complaint/Feedback entries through `InteractionService.LogAsync` return “Use Record case.” Existing interaction rows are read-only and are not backfilled.
- `ServiceCaseKind` and `ServiceCaseStatus` are stored as text. The table uses restricted staff/party/link FKs, no seed data, a party check and a rating/kind check. Case changes raise `ServiceCaseChanged`; transactions use entity Version concurrency.
- Super Admin is refused tenant case data. Branch Managers require their assigned branch, are read-only, and receive complaint DTOs with only the summary among narrative fields. No Tier B actions are created in SC1; Tier B Actions and Business Intelligence can later consume the service-case records.

## B2 and B2b existing service surface

| Area | Methods | Caller/rule |
|---|---|---|
| Deals | `DealService.ListAsync`, `ListCandidatesAsync`, `RequestClosedAsync`, `ConfirmClosedAsync`, `ReturnRequestAsync` | Admin confirms/returns Closed; Agents request own eligible leads. |
| Termination | `DealService.GetTerminationSummaryAsync`, `CancelDealAsync`, `DefaultDealAsync` | Tenant Admin only; confirmed Current/Overdue deals; pending payments and invalid money outcomes refuse. |
| Payments | `DealService.ListPaymentsAsync`, `RecordPaymentAsync`, `ConfirmPaymentAsync`, `ReturnPaymentAsync` | Agent records own deal payment; Tenant Admin confirms/returns; Admin may record any accessible deal. A Tenant Admin may also reverse a payment already `Confirmed` (for example a bounced check or a chargeback): the reason is required, the payment row stays as `Returned` with that reason, and the deal returns to `Current` or `Overdue` unless the remaining confirmed payments cover every due obligation. The reversal is refused while a commission or referral bonus for the deal is `Paid`, and when recorded landowner payouts would exceed the confirmed payments left. It is refused on a cancelled or defaulted deal. No refund entry is created; the reversal only corrects the deal balance and the payment status. |
| Payouts | `CommissionService.GetRulesAsync`, `SaveRulesAsync`, `ListAsync`, `ApproveAsync`, `MarkPaidAsync` | Admin manages and pays; Agents see own payouts; payable timing controls Paid. |

## Schedule and overdue decisions

- Obligation order: reservation fee, down payment, installments or one full-payment remainder.
- Installment 1 is due on the next DueDay strictly after confirmation; later installments use the same due day and clamp to month length.
- The last installment takes the remainder so the obligation total equals net price.
- Confirmed payments are allocated to obligations in order. Pending payments are informational only.
- A due obligation before today's local date is overdue while not fully covered.
- The late-penalty percent is a deal term. `RequestClosedAsync` takes `LatePenaltyPercentPerMonth` from 0 to 100 with at most two decimal places, and the Request Closed dialog asks for it. It is an estimate only: `LatePenaltyRules.Amount` prorates the monthly percent by the days overdue over a 30-day month, and the deal card and the statement of account show the peso amount. No penalty is posted to the balance, the schedule, or a payment.
- `DealType` is inferred only from current parcel status: Sold = Sale, Leased = Lease.

## Screen mapping

- Contacts tab: `ListPeopleAsync`, contact deal cards from `GetDealSummariesForContactAsync`.
- Add/Switch lot: `AddLeadForContactAsync`, `SwitchLotAsync`.
- Pipeline and timeline: `GetPipelineBoardAsync`, `GetAllowedMovesAsync`, `GetLeadTimelineAsync`.
- Pipeline stage settings are managed by Tenant Admin in the Pipeline tab. The provider caches settings per tenant session, resolves inactive stage names for history, and refreshes on `PipelineConfigChanged` and sign-out. Defaults are Contacted, Viewing, and Negotiation active in their existing order, followed by four inactive custom slots named Stage 1 through Stage 4. Configurable names are 1–30 characters and unique ignoring case.
- If an open lead is found in a configurable stage that is now inactive, the board keeps it visible in a marked inactive column. Its next move is the next active stage after its configured position, or the closing stage if there is no later active stage.
- Request Closed is allowed only from the last active configurable stage, both when offered as an allowed move and when `DealService.RequestClosedAsync` validates it. Stage progression follows configured position rather than enum value or stage name.
- Admin team tools: staff list/mutations, `ListBranchesAsync`, reassignment preview and the lead/contact/parcel/bulk reassignment methods.
- Tenant Admin screens: Team and Review; commission rules and profile dialogs are role-gated by their services. Invite and role changes are unavailable until the account service exists.
- Company profile reads are available to Agent, Branch Manager and Tenant Admin. Only Tenant Admin can save.
- There is no cancel-request queue in this application; confirmed-deal cancellation is a direct Tenant Admin action, not a queued request.

## AD2 fixes

- Stage switch-off race: `PipelineConfigService.SaveAsync` holds one tenant-database transaction and the `WayPlot:PipelineStages` application lock while it checks the Setting `Version`, counts open leads with SQL across the whole tenant, and writes the Setting. `LeadService.MoveStageAsync` and `DealService.RequestClosedAsync` take the same lock, read the `PipelineStages` Setting from the database, and validate the target stage, `Next` and the closing-stage rule against that fresh copy. A failed stage validation returns "The pipeline stages were just changed. Refresh and try again." The existing `PipelineConfigChanged` and per-change domain events are still dispatched.
- An open lead left in a configurable stage that is now inactive stays on the board in a marked inactive column and moves to the next active position, or the closing stage when no later active stage exists.
- `AppLog.Error` redacts password, pwd, user id, uid, token and apikey values, and whole connection strings, from exception text while keeping the exception type, message and stack. `SensitiveValueRedactor.Redact` is a pure, database-free function.
- Every async void handler in the WinForms project keeps all work inside a try/catch and shows a short, non-sensitive failure message.

## Worked deal summary examples

### 1. Current installment deal

As-of date: **2026-11-18**. Confirmation date: **2026-11-01**. Terms: net price `₱300,000.00`, reservation `₱10,000.00`, down payment `₱40,000.00`, 12 installments, and `DueDay = 31`.

- The installment amount is fixed at `₱20,833.33` for the first 11 installments, except the last installment takes the remainder.
- Last installment: `₱250,000.00 - (11 × ₱20,833.33) = ₱20,833.37`.
- Confirmed paid: `₱50,000.00`.
- Balance: `₱300,000.00 - ₱50,000.00 = ₱250,000.00`.
- Percent paid: `₱50,000.00 / ₱300,000.00 × 100 = 16.67%`.
- The first installment is due strictly after confirmation on **2026-11-30**, then monthly on clamped DueDay 31.
- Next due date: **2026-11-30**. Next due amount: **₱20,833.33**.
- Overdue amount: `₱0.00`; 0 days overdue.
- Installments paid: 0 of 12.

Code walk: `DealScheduleBuilder` emits reservation, down payment, and 12 installment obligations. The confirmed payments cover reservation and down payment first. No obligation is due before the fixed as-of date, so the next uncovered obligation is the November 30 installment.

### 2. Overdue installment deal

As-of date: **2026-11-18**. Confirmation date: **2026-01-01**. Terms: net price `₱240,000.00`, no reservation fee, down payment `₱20,000.00`, 10 installments of `₱22,000.00`, and `DueDay = 31`.

- Confirmed paid: `₱20,000.00`.
- Balance: `₱240,000.00 - ₱20,000.00 = ₱220,000.00`.
- Percent paid: `₱20,000.00 / ₱240,000.00 × 100 = 8.33%`.
- The installment obligations are due: Jan 31, Feb 28, Mar 31, Apr 30, May 31, Jun 30, Jul 31, Aug 31, Sep 30, and Oct 31.
- Next due date: **2026-01-31**. Next due amount: **₱22,000.00**.
- All 10 installments are uncovered and due before 2026-11-18.
- Overdue amount: `10 × ₱22,000.00 = ₱220,000.00`.
- Days overdue: 291 days from 2026-01-31 to 2026-11-18.
- Installments paid: 0 of 10.

Code walk: `DealScheduleBuilder` emits the down payment on January 1 and the 10 clamped monthly installments beginning January 31. Confirmed payment fully covers the down payment. The summary marks every earlier uncovered installment as overdue and uses January 31 as the earliest due date.

### 3. Fully paid deal

As-of date: **2026-11-18**. Confirmation date: **2026-09-01**. Terms: net price `₱180,000.00`, reservation `₱5,000.00`, down payment `₱25,000.00`, full-payment remainder `₱150,000.00`, and `IsInstallment = false`.

- Confirmed paid: `₱180,000.00`.
- Balance: `₱180,000.00 - ₱180,000.00 = ₱0.00`.
- Percent paid: `100.00%`.
- The three obligations total `₱5,000.00 + ₱25,000.00 + ₱150,000.00 = ₱180,000.00`.
- Next due date: none. Next due amount: none.
- Overdue amount: `₱0.00`; 0 days overdue.
- Installments paid: 0 of 0.

Code walk: `DealScheduleBuilder` emits reservation, down payment, and one full-payment remainder obligation on 2026-09-01. Confirmed payments cover all obligations in order. Balance is zero, PercentPaid is 100, and no next obligation remains.

## Landowner payouts

- `LandownerPayoutService.ListPayoutsForDealAsync(Guid)` and `RecordPayoutAsync(RecordLandownerPayoutRequest)` are Tenant Admin only. Agent, Branch Manager, and Super Admin are refused by the service; the Deals UI hides payouts from those roles.
- A payout belongs to the selected deal and the owner on that deal's parcel. The service derives `OwnerId` from the deal and records the current staff ID; callers cannot supply an owner.
- Payouts may be recorded only for confirmed deals in Current, Overdue, or FullyPaid status. Unconfirmed, Cancelled, and Defaulted deals are refused.
- The sum of a deal's landowner payouts cannot exceed its confirmed payments received. Only `PaymentStatus.Confirmed` payments count; AwaitingAdmin and Returned payments are excluded. Recording rereads deal payments and payouts inside a transaction, touches the deal's Version token, and refuses a Version conflict.
- Amounts must be positive with at most two decimal places. References are trimmed, required, and limited to 100 characters; a second payout for the same deal with the same reference (case-insensitive) and amount is refused.
- `PaidAtUtc` is the request's local date converted to UTC and cannot be in the future. Payouts are append-only in this run: there is no edit or delete path. Deal cancellation or default does not change landowner payouts.
- Each recorded payout raises the existing `PayoutChanged` event with `PayoutKind.LandownerPayout`.

## Documents

- `DocumentService.ListForDealAsync(Guid)` and `ListForParcelAsync(Guid)` return metadata only, newest first. `OpenAsync(Guid)` returns content only after the caller passes the target's read-scope check.
- `AddForDealAsync(AddDealDocumentRequest)` allows Tenant Admins and Agents on their own deals; `AddForParcelAsync(AddParcelDocumentRequest)` allows Tenant Admins and Agents assigned to the parcel. Branch Managers have Tier C, branch-scoped read-only access; Super Admin is refused. `RemoveAsync(Guid)` is Tenant Admin only.
- Each document targets exactly one deal or parcel. Deal types are Contract, DeedOfSale, BuyerId and Receipt; parcel types are Title and TaxDeclaration. PDF, JPG and PNG signatures must match the extension; files are limited to 5 MB and 20 documents per target. Display names are cleaned and capped at 150 characters.
- Any deal status allows attachment when the caller can access the deal. Bytes are stored in the one-to-one `DocumentData` row; `Document.StoragePath` remains a database locator (`db:<document id>`), never a filesystem path. `UploadedByStaffId` is the current staff ID. Adds re-count within a transaction and touch the target's Version token; removal uses the Document Version token and soft delete.
- Open writes a GUID-named temporary file under the WayPlot user-temp folder. The app clears these files at startup and sign-out. No existing domain event fits document changes, so document operations raise none.

## Read-only tenants

- `TenantReadOnlyPolicy.IsReadOnly` treats a non-Active or expired tenant, or a latest subscription that is Expired, Suspended, or expired, as read-only. No subscription row alone does not make the tenant read-only.
- `AuthController` calculates the flag at login, `SessionStarter` carries it into `SessionContext` and `ICurrentUser`, and the shell displays a persistent banner. `TenantAccessPolicy` checks role/identity before the read-only refusal for shared mutation rules. Reads remain available.
- `TenantUnitOfWork.SaveAsync` refuses saves from read-only, non-system sessions. System operations are exempt for provisioning, migrations, and seeding. `DealService.RefreshDealStatusesAsync` refuses Super Admin and unauthenticated callers; Branch Managers and read-only callers receive success with zero updates and no write.

## Contact and owner edit

- `ContactService.UpdateAsync(UpdateContactRequest)` allows the assigned Agent or any Tenant Admin. Phone and email use the capture normalization rules; collisions return the same generic duplicate message without identifying the matching contact. Branch Managers and Super Admin are refused.
- `ContactService.ArchiveContactAsync(Guid)` is Tenant Admin only and soft-deletes the contact. It refuses while the contact has a lead outside Closed/Lost or a deal in Current/Overdue.
- `ParcelService.UpdateOwnerAsync(UpdateOwnerRequest)` allows Agents and Tenant Admins. `ArchiveOwnerAsync(Guid)` is Tenant Admin only and refuses while the owner has a non-archived parcel. Owner changes have no matching existing domain event, so none is raised.
- Updates and archives use a transaction and entity Version token; conflicts return a clean reload-and-retry message.

## Viewing date

- `LeadService.SetAppointmentAsync(Guid, DateTime?)` lets an assigned Agent or Tenant Admin set or clear `Lead.AppointmentAtUtc` on an open lead. Input is local time converted to UTC; setting a past date is refused. No reminder is created.
- The lead drawer shows the current viewing date and mutes the date control for finished leads or read-only sessions.

## Contact channels

- `InteractionService.GetContactChannelAsync(Guid, InteractionChannel)` returns a lead contact's phone or email only when the matching consent is true, the address exists, and the caller is the assigned Agent or Tenant Admin. Refusal does not expose contact data.
- The Text and Email actions open the operating-system handler, then log an interaction with the note “Opened in the user's app.” WayPlot does not send the message.

## Business intelligence (Tier B)

- `BusinessIntelligenceService.LoadAsync(BiFilter)` is read-only. It takes its scope from `TenantAccessPolicy.GetDataReadScope(...)`, so a Tenant Admin sees the tenant, a Branch Manager sees only its branch and an Agent is refused. Nothing is written and no event is raised.
- The screen is registered as `intelligence` in `NavSection.Intelligence`, requires `Tier.B`, allows TenantAdmin and BranchManager, and is muted when `ITenantFeatures.BusinessIntelligence` is false. Tier A hides it with `TierTooLowReason`.
- Filters are one period (Last 30 days, Last 90 days, Last 12 months, All time) and one agent. The period bounds Payments by `PaidAtUtc`, Deals by `ConfirmedAtUtc` and Leads by `CreatedAtUtc`; pipeline value, the funnel and deals-by-status are current snapshots and are not date-bound.
- Six clickable KPI cards: pipeline value, collected, closed value, pending commissions, lead conversion, open leads. Text is left aligned; every number is right aligned, in the cards and in the drilldown numeric columns.
- Six charts, each a different visual: line (collections vs commissions paid), column (deals by status), donut (lead sources), funnel (leads per stage), horizontal bar (top agents by closed value), stacked column (collections by payment method). Clicking a bar, slice or month opens the matching drilldown.
- KPI and drilldown keys are stable: `pipeline`, `collections`, `closed`, `pending-commissions`, `conversion`, `open-leads`, `trend`, `deals-status`, `lead-source`, `funnel`, `agents`, `methods`.
- `BiCalculator` is pure: records plus filter plus the current time produce the snapshot. `BiChartControl` draws all six kinds with GDI+; no chart package was added.

## Reminder rules editor (Tier B, Phase 1.1)

- `ActionRulesService.GetAsync()` reads `action-reminder-rules.v1` through the tenant's read scope, so every role that can see Actions can read the periods. `ActionRulesService.SaveAsync(ActionRulesRequest)` is Tenant Admin only: it runs `TenantAccessPolicy.RequireDataMutation` first (so a Branch Manager is refused as read-only, not as a role), then refuses any other role with `NotTenantAdminMessage`, then validates the ranges and writes nothing on failure.
- Both methods refuse with `NotInPlanMessage` when `ITenantFeatures.Actions` is false. `CanEdit` and `EditUnavailableReason` show the same answers to the screen, so the muted button and the service cannot disagree.
- Ranges: quiet-lead days 1 to 90, viewing lead days 0 to 60, payment lead days 0 to 60, whole numbers. A viewing or payment period of 0 means "flag it on the day itself".
- The JSON contract is unchanged: the three documented field names (`ViewingLeadDays`, `QuietDays`, `PaymentLeadDays`) keep their spelling, and `Version`, `ChangedAtUtc`, `ChangedBy` are additive. Both readers ignore unknown properties, so an older build loads a new row and this build still loads a hand-typed one with per-field fallback to defaults.
- Writing follows the CompanyProfile pattern: tracked read, expected-version check, transaction, `SettingConcurrencyConflictException` mapped to "The reminder rules changed at the same time. Refresh and try again.", then `TenantSettingChanged(ActionRulesJson.SettingKey)`.
- `ActionsView` carries a secondary `Reminder rules` button, visible to everyone and muted for a role or plan that cannot save, with the service's reason in the tooltip. `ActionInboxPresenter` exposes `CanEditRules`, `EditRulesUnavailableReason`, `GetRulesAsync` and `SaveRulesAsync`; `ActionRulesDialog` (DialogBase) takes the snapshot and a save handler and closes only after the service answers.
- Saving reloads the inbox, so the rules line and the derived list change at once; the shell's bell picks the new periods up on its next 30-second poll because it reads the same setting.
- The empty queue no longer shows a horizontal scrollbar: `FitColumns` drops the vertical-scrollbar lane when there is no scrollbar and gives the reminder column exactly the width that is left, instead of flooring it at 200px.

## Scoring rules editor (Tier B, Phase 1.2)

- `LeadScoringRules.Default` is the documented table and is asserted by test: captured +10, reply +15, more than one parcel +10, viewing requested +25, viewing attended +20, -10 per inactive period of 14 days, Warm at 25, Hot at 60. No documented rule is missing from the code.
- `LeadScoringRulesService.GetAsync()` / `SaveAsync(LeadScoringRulesRequest)` mirror the reminder editor, gated by `ITenantFeatures.BusinessIntelligence` and Tenant Admin only, on the `lead-scoring-rules.v1` key with the same version metadata, ranges (each point value 0 to 100, inactive days 1 to 365, Warm above 0, Hot above Warm), conflict message and `TenantSettingChanged` dispatch.
- Scores are computed on read (`LeadService.ScoreAsync` and `GetFileAsync`), never stored, so a saved change applies to the next board load; there is no cache and no recompute step.
- A reply is a logged interaction on the Call, SMS or Email channel. `Note`, `WalkIn` and `Viewing` do not count as replies, and messages the app sends are not written as Interaction rows at all, so an app-sent text or promo earns no points. A staff-logged call or text does count: `Interaction` has no direction column, so outbound-versus-inbound cannot be told apart from the record.
- Entry point: a `Scoring rules` button in the Pipeline summary filter card, shown only to a Tenant Admin on a plan that scores leads, using `LeadScoringRulesDialog` (DialogBase) with the same save-handler shape. The board reloads after a save so the pills re-derive at the new thresholds.

## Score visibility (Phase 1.3)

- `LeadScoreCalculator.Breakdown(facts, rules, nowUtc)` returns `LeadScoreBreakdown(Score, Temperature, Contributions)` where each `LeadScoreContribution` is a rule, its points and an optional timestamp. The lines always add up to `Score`, and the total never falls below zero even when the penalty lines are negative.
- `LeadFileDto.Score` carries the breakdown for the lead file; `ContactLeadCardDto.Temperature` carries the band for the contacts detail rows. Both are null unless the workspace has business intelligence, so a Tier A workspace draws no score and no pill anywhere.
- `PipelineFilter` gains `Temperature` and `HotFirst`. A band filter narrows each column and the column count follows the filter; `HotFirst` is a stable ordering of Hot before Warm before Cold inside each column. The band filter and the Hot-first checkbox are hidden in a workspace without scoring.

## Agent performance and the BI guard (Phase 1.4)

- `BusinessIntelligenceService` now takes `ICurrentUser` and refuses to rely on navigation: when the role is Agent it forces `BiFilter.AgentStaffId` to the caller's staff ID and refuses any other ID with `OwnPerformanceOnlyMessage`. A session with no staff ID is refused rather than read. Super Admin and a Branch Manager without a branch are still refused by `TenantAccessPolicy` before any query runs.
- `IsPersonalScope` is true for an Agent. `BiCalculator` drops the `agents` (Top agents) chart whenever an agent filter is set, because one person has nobody to rank.
- `my-performance` ("My performance") is registered in `NavSection.Intelligence` at `Tier.B`, allows Agent only, and mutes on `ITenantFeatures.BusinessIntelligence`. It hosts the same view with `Personal = true`, which hides the agent filter. Tenant Admin and Branch Manager keep the unchanged `intelligence` screen.

## Shell scrolling (Phase 1.5)

- The shell's content panel sets `AutoScroll = true`. A hosted screen that cannot work in less than its designed height sets `MinimumSize`; the panel then scrolls it instead of squeezing fixed-height rows. A screen without a `MinimumSize` still fills exactly, so business intelligence, which scrolls its own page, never grows a second scrollbar.
- `CommissionsView` opts in with a 700px minimum height, which is what the earlier minimum-window check found clipped (tiles and recipient cards left the grid off-window at 700px).

## Interaction direction and honest lead scoring (`copilot/direction`)

Before this change a logged Call, SMS or Email counted as a customer reply simply because it existed,
so an agent logging an outbound call earned the lead reply points for something the customer did not do.

- `InteractionDirection` (`Common/Enums.cs`): `Unknown`, `CustomerToUs`, `UsToCustomer`, `NotApplicable`.
  Stored as text with a 30-character limit through the tenant context conventions.
- `Interaction.Direction` is required and defaults to `Unknown`. Rows that existed before the column
  keep `Unknown` through the migration default, so no lead changes band.
- `LogInteractionRequest.Direction` is optional and defaults to `Unknown`.
- `InteractionService.LogAsync` decides the stored direction:
  - `Call`, `Sms`, `Email`: the caller must pass `CustomerToUs` or `UsToCustomer`. `Unknown` and
    `NotApplicable` are refused with "Choose who made contact: Customer to us, or Us to customer."
  - `WalkIn`, `Viewing`, `Note`: the service stores `NotApplicable` and ignores whatever was passed.
  - Closed and Lost leads still refuse new interactions, and Agent ownership is unchanged.
- Scoring (`LeadScoreCalculator.Facts`): a reply is a Call, SMS or Email whose direction is
  `CustomerToUs`, or `Unknown` for a legacy row. `UsToCustomer` earns nothing. No other rule, point
  value or band changes.
- Breakdown lines: "Customer replied" (or "Customer replied (n)" when counted) for inbound replies,
  and "Customer replied (logged before direction existed)" for legacy rows, so the lines still add up
  to the score.
- `Lead.LastActivityAtUtc` is unchanged: any logged interaction still resets the quiet-lead clock,
  including an outbound one. Changing that is a separate decision.
- `QuickLogPresets` (`Services/MainTransaction/QuickLogPresets.cs`) holds the four one-click actions:

| Preset | What it writes | Scoring effect |
| --- | --- | --- |
| Customer replied (Call, Text or Email) | Interaction with `CustomerToUs` | +15 reply |
| We contacted the customer (Call, Text or Email) | Interaction with `UsToCustomer` | none |
| Viewing attended | Viewing interaction (`NotApplicable`) | attendance rule |
| Viewing requested | Moves the lead to the `Viewing` stage | request rule |

`Viewing requested` moves the lead because the request rule reads the stage and its history, not the
appointment date. `SetAppointmentAsync` only sets `AppointmentAtUtc`, which scoring does not read.
## Promo campaigns by approved audience export (`copilot/p2-promos`)

The desktop app has no token on the API, no provider and only runs while someone is signed in, so a
campaign is delivered as far as a CRM can carry it: draft, audience by consent, approval, export the
approved audience, mark as sent, and a send log. Sending is still a person's job.

### Seam

- `IMessageSender.SendAsync(MessageRequest)` returns `MessageSendResult` with `HandedOff`, `Sent` or
  `Failed`. `ManualHandoffSender` (infrastructure) touches no network, holds no credentials and always
  answers `HandedOff`, which the campaign service records as an `Exported` row. A provider later
  implements the same interface and returns `Sent`/`Failed` without changing the service.

### Tables (tenant, additive)

| Table | Purpose |
| --- | --- |
| `Campaigns` | Name, ParcelId, Offer, valid dates, Channel (`Sms`/`Email`), Subject (email only), Body, AudienceJson, Status, ReviewNote, submit/review/mark-sent stamps, RecipientCount, CreatedByStaffId |
| `MessageLogs` | Kind (`Promo`/`PaymentReminder`), CampaignId, ContactId, DealId, Channel, Address, Status (`Exported`/`Sent`/`Skipped`/`Failed`), Reason, QueuedAtUtc, SentAtUtc, SentVia |

Both inherit `BaseEntity` (soft-delete filter, `Version` token, audit). Enums are stored as text,
30 characters. Foreign keys are `Restrict`; no cascades. `IX_MessageLogs_CampaignId_ContactId` is a
unique index filtered to `[CampaignId] IS NOT NULL`, so a repeat export can never duplicate a
recipient. List indexes: `(Status, UpdatedAtUtc)`, `CreatedByStaffId`, `(ContactId, QueuedAtUtc)`,
`(Status, QueuedAtUtc)`.

`CK_MessageLogs_KindTarget` binds `Kind` to its target: `Promo` needs `CampaignId` and forbids
`DealId`; `PaymentReminder` needs `DealId` and forbids `CampaignId`. Before this check nothing in the
database stopped the two columns from disagreeing with `Kind` (review N-14).

Status flow: `Draft → PendingApproval → Approved | Draft (rejected, with a note) → Sent`, plus
`Cancelled` from Draft/PendingApproval/Approved, `Expired` when a valid date passes, and `Deleted`
from any state. `Deleted` is appended to the enum, and delete sets that status while leaving
`IsDeleted` false: the soft-delete filter would hide the row from BI, and the dashboard still reports
the campaign and why it stopped. Old rows archived with `IsDeleted` still appear in deleted reads.

### `CampaignService`

| Method | Caller | Rule |
| --- | --- | --- |
| `LoadAsync` | Campaigns screen | Agent: own campaigns; Tenant Admin: workspace; Branch Manager: branch, read-only |
| `GetAsync` | Campaigns screen | Same scope; a campaign outside it is "not found" |
| `SaveCampaignAsync` | Campaign editor | The one save path, in one transaction: the campaign, its promotions and its audience. Agent edits own drafts only; the Tenant Admin any. Editing an approved, submitted or rejected campaign resets it to Draft and clears the review. Sent/cancelled/expired campaigns are refused |
| `PreviewAudienceAsync` | Campaign editor | Tier B write permission; returns counts only (eligible, removed for no consent, matched), never a name or address |
| `SubmitAsync` | Campaign editor | Tier B write; refuses an empty audience, a past `ValidTo`, an empty body and a channel where nobody has consented; re-checks eligible recipients but does not write `RecipientCount` |
| `ApproveAsync` / `RejectAsync` | Campaigns screen | Tenant Admin only, `PendingApproval` only, stale version refused, rejection needs a note |
| `ExportAsync` | Campaigns screen | Approved and unexpired only; re-checks consent; writes one `Exported` row per new eligible recipient through `IMessageSender`; re-export adds only new people; an offer whose last day passed turns `Expired` and needs approval again; returns the exact rows written |
| `MarkSentAsync` | Campaigns screen | Owner or Tenant Admin, approved, after an export; re-checks the parcel and consent, sets `Sent` + `SentVia = "manual"`, skips withdrawn consent as `Skipped` with reason "consent withdrawn", then sets the campaign to `Sent`. A lot that stopped being Available returns the campaign to `Draft` with `Returned automatically: parcel no longer Available.` |
| `SaveAudienceAsync` | Campaigns screen | Owner or Tenant Admin, draft only, stale version refused; stores the confirmed filter in `AudienceJson`, writes one `CampaignAudience` row per eligible person with the consent that was true then, and sets `RecipientCount`. Replaces the rows instead of duplicating a person |
| `GetResultAsync` | Campaigns screen | Reads the goal, measures the metric from the send time to the end of the window, and returns baseline, actual, change, `TargetMet` and a sentence. Nothing is stored |
| `GetDeletionBasisAsync` | Delete dialog | The counts (selected, exported, sent, replies, new leads), the lot status, the BI numbers and one suggested reason |
| `DeleteAsync` | Campaigns screen | Any state. Tenant Admin any campaign; Agent own draft only; Branch Manager read-only; Super Admin refused. `Other` needs a note; stale version refused; prepared (`Exported`) log rows are cancelled; sets `Status = Deleted` and stores the reason, the note and `MetricsSnapshotAtDelete` in one transaction |
| `CancelAsync` | Campaigns screen | Owner or Tenant Admin; Draft/PendingApproval/Approved only |
| `LoadMessagesAsync` | Campaigns screen | The export/send log for one campaign |
| `LoadContactMessagesAsync` | Contact screens | A short promo + payment-reminder list for one contact |

Audience rules (`CampaignAudience`, pure): `ContactType.Customer` or `Client` only; optional
temperature list, parcel list, lead source, plus the campaign's own parcel; consent and an address on
the campaign channel are required; one row per contact. Temperature is computed with the same
`LeadScoreCalculator` the pipeline uses, so an audience cannot disagree with the lead's badge.

Export file (`CampaignCsv`, pure): header `Name,Address`, one row per recipient, nothing about the
lead. A cell beginning with `=`, `+`, `-`, `@`, tab or carriage return is prefixed with an apostrophe
so it is read as text.

A campaign raises `CampaignChanged` on every status change. It never writes an `Interaction` and never
touches `Lead.LastActivityAtUtc`, so no lead score, band or quiet-lead reminder changes because of a
promo.

Goal rules (`CampaignGoalRules`, pure): a goal names one of five figures the dashboard already
computes for a parcel — `LeadsOnParcel`, `OpenLeadsOnParcel`, `ClosedDealsOnParcel`,
`CollectedOnParcel`, `PipelineValueOnParcel`. "Viewings" is not offered because BI does not compute
it. A target must be more than zero and the window must be 1–365 days. Setting a goal stores
`BaselineSnapshot`, the dashboard sentence a person can read later, and `BaselineMeasure`, the number
used for the comparison. The result is always computed on demand from the tenant's own records, so it
cannot disagree with a corrected payment or a moved lead.

The dashboard reads campaigns that carry a goal, including ones whose status is `Deleted`, and puts
them in the `Campaign results` chart and table with the same `CampaignGoalRules.Measure` call the
campaign screen uses.

### Payment reminder text (`MessageService`)

| Method | Caller | Rule |
| --- | --- | --- |
| `TextPermission()` | Actions screen | `Actions` in the plan and a role that may mutate; the same sentence mutes the buttons |
| `PreparePaymentReminderAsync(signature)` | Actions detail card | The reminder must be a payment reminder the caller can currently see; SMS consent and a phone are required; returns the words to copy |
| `MarkPaymentReminderTextedAsync(signature)` | Actions detail card | Same checks; writes one `MessageLog` (`Kind = PaymentReminder`, `Sent`, `SentVia = "manual"`); the reminder is not dismissed |

The Actions card says the app prepares the text and records it; it does not send anything.

## Draft-first campaigns, delete with a reason (Phase 4)

- `ICampaignService.CreateDraftAsync(CampaignCreateRequest)` starts a campaign as `Draft`: a name, a
  required `Reason` (500 characters) and a channel, plus the optional offer, parcel and dates. No
  audience is stored, and `AudienceJson` stays empty, which is deliberately not `{}` ("everyone").
- `CampaignDraft` carries `Reason`, `OriginKpiKey` and `OriginRowKey`. `Validate` refuses a blank
  reason. A draft may be saved with an empty body: the body is required only at submit, where
  `SubmitAsync` refuses an empty `AudienceJson` with `Choose the audience before submitting the
  campaign.` and an empty body with `Write the message before submitting it.`
- `SaveCampaignAsync(CampaignDraft)` writes the campaign, its promotions and its audience in one
  transaction with one save, so a draft can never be stored without the audience it saved with. A
  failure at any step stores nothing. It is the only path that writes audience rows and
  `RecipientCount`: `SelectAudienceAsync` and its route are gone, and `SubmitAsync` only checks that
  somebody is still eligible.
- Promotions are their own table, `CampaignPromotions` (`CampaignId` FK, `Label`, one row per label,
  unique filtered to `[IsDeleted] = 0`). `Campaigns.PromotionsJson` was dropped after the migration
  backfilled every existing array into rows. `CampaignDetail.Promotions` keeps its shape.
- New tenant table `CampaignAudience` (`CampaignAudienceMember`): `CampaignId`, `ContactId`,
  `Channel`, `ConsentSnapshotAtUtc`, plus audit columns, soft-delete filter and `Version`. Unique
  index `UX_CampaignAudience_Campaign_Contact_Channel` filtered to `[IsDeleted] = 0`. The rows and
  `RecipientCount` are written only by `SaveCampaignAsync`, which runs `CampaignAudience.Eligible`
  and replaces the set inside its transaction.
- The snapshot records consent at the moment the audience was chosen. Export, submit and
  mark-as-sent still re-read consent, so a withdrawn consent is never overridden by a stored row.
- `CampaignDeletionReason` (text column, appended last): `NoResponse`, `NoLeadsGenerated`,
  `LotNoLongerAvailable`, `PriceOrOfferChanged`, `WrongAudience`, `SentInError`, `Other`.
  `DeleteAsync(Guid, CampaignDeleteRequest)` lets a Tenant Admin delete a campaign in any state and
  an Agent only their own draft; a Branch Manager is refused as read-only and a Super Admin by
  `TenantAccessPolicy`. `Other` requires a note. It runs in `ExecuteInTransactionAsync` with the
  `Version` token and records `IsDeleted`, `DeletionReason`, `DeletionNote`, `DeletedAtUtc` and
  `DeletedByStaffId`, so the reason survives the global soft-delete filter.
- `LoadDeletionReasonsAsync()` returns counts per reason only, never a name.
- The dashboard loads deleted campaigns through `IgnoreQueryFilters()` inside the caller's scope and
  adds the `campaigns-deleted` donut chart and table (`Deleted`, `Campaign`, `Channel`, `Reason`,
  `Note`). `BiRowAnalysis` explains that row. The dashboard has eight chart cards.
- The BI drilldown offers `Create campaign from this` only when the Campaigns screen is in the
  workspace and the role may draft a campaign (`TenantAccessPolicy.CanOperationalWork`, the same rule
  `CampaignService` checks). It returns a `BiCampaignSeed`; `MainShell.StartCampaignFromDashboard`
  switches to Campaigns, and `CampaignsView.PendingCampaignSeed` writes the draft with its origin,
  then opens the editor. A Tenant Admin and a Branch Manager are never offered it (LIVE-FIX L3).
- One additive migration `20261210144257_Phase4CampaignDeletion`, the
  `TenantMigrator.ExpectedLastMigration` bump, and the idempotent `docs/sql/phase4.sql`.

## Super Admin panel (Run SA1)

- **Master entities & enums:** New Master entity `TenantRegistration` (`Id`, `BusinessName`,
  `ContactName`, `Email`, `Phone`, `PlanId`, `PaymentReference`, `Status`, `SubmittedAtUtc`,
  `ReviewedByUserId?`, `ReviewedAtUtc?`, `RejectionReason?`, `TenantId?`, `ProvisioningNote?`).
  `TenantRegistrationStatus` (`Pending`, `Approved`, `Rejected`) is stored as text (`nvarchar(30)`).
  `SubscriptionStatus.Replaced` is appended last (stored as text); `Subscription.SuspendedReason`
  (`nvarchar(500)`) records suspension reasons.
- **Public registration:** `IPlatformAdminService.ListRegistrationPlansAsync()` and
  `RegisterAsync(TenantRegistrationRequest)` are anonymous, exposed by `RegistrationsController`
  (`api/v1/registrations`) with ASP.NET's built-in per-IP fixed-window rate limiter (`registration`:
  5 requests / 10 minutes, queue 0, HTTP `429`). `RegistrationRules.Validate` validates lengths,
  email/phone format, non-empty payment reference text (proof image upload deferred), and an active
  plan. Duplicate `Pending` registrations for the same email return `RegistrationRules.DuplicateMessage`
  without revealing other registrations.
- **Approval, provisioning, retry, and rejection:** `ApproveAsync(ApproveRegistrationRequest)` requires
  `Roles.SuperAdmin`, `PaymentConfirmed = true`, matching `PaymentReference`, and `PaidMonths` in
  `{1, 3, 6, 12}`. It executes in order:
  1. Creates `Tenant` (`Provisioning`) with a validated SQL identifier `DatabaseName`
     (`TenantProvisioningRules.DatabaseName` / `IsValidDatabaseName`) and configured `Tenancy:ServerName`.
  2. Provisions that single tenant via `ITenantProvisioner` (`TenantMigrator.ProvisionAsync`), reusing
     `MigrateTenantAsync` and `ExpectedLastMigration` without seeding demo data and keeping `Status =
     Provisioning` until completion.
  3. Runs one Master transaction (`IPlatformUnitOfWork.ExecuteInTransactionAsync` sharing the
     request-scoped `MasterDbContext` with Identity): inserts the `Active` `Subscription` and mirrors
     `ExpiresAtUtc` onto `Tenant`, creates the `TenantAdmin` login (`ITenantLoginProvisioner` /
     `MasterTenantLoginProvisioner`) with a 16-character cryptographically random temporary password
     returned once and never stored in plain text, sets `Tenant.Status = Active`, and sets
     `TenantRegistration.Status = Approved`.
  Failures roll back the transaction (clearing the EF change tracker), mark `Tenant.Status = Failed`,
  and keep `TenantRegistration.Status = Pending` with `ProvisioningNote` so `RetryProvisioningAsync`
  reuses the same tenant and database. `RejectAsync` requires a reason (max 500) and creates nothing.
  **Known gap:** no change-password path exists yet to rotate the temporary password.
- **Plans:** `SavePlanAsync(PlanSaveRequest)` validates unique name (max 50, enforced by unique index
  `IX_Plans_Name`), `Tier`, `MonthlyPrice >= 0`, and `IsActive`. Deactivating a plan blocks new
  registrations and plan changes from picking it without affecting existing tenants.
- **Subscriptions & read-only:** `RenewAsync` extends an active or expired subscription and mirrors
  `ExpiresAtUtc` to `Tenant`. `ChangePlanAsync` marks the current subscription `Replaced` (flushing
  the `UPDATE` before inserting the new row inside one transaction so `UX_Subscriptions_OneActivePerTenant`
  is respected), never deletes subscriptions, and updates `Tenant.PlanId` (new tier applies at next
  sign-in; downgrades retain tenant data). `SuspendAsync` requires a reason (max 500) and sets both
  tenant and subscription to `Suspended` with `SuspendedReason`; `ReactivateAsync` restores both to
  `Active` and clears `SuspendedReason`. `WorkspaceReadOnlyCheck.EvaluateAsync` orders non-`Replaced`
  subscriptions ahead of `Replaced` history rows and delegates to `TenantReadOnlyPolicy.IsReadOnly`.
- **Platform overview:** `GetOverviewAsync()` reads Master tables only: counts by `TenantStatus` and
  `Tier`, pending registrations, active unexpired subscriptions, monthly recurring revenue (sum of
  active unexpired subscriptions' plan prices), subscriptions expiring within
  `PlatformOverviewRules.ExpiringWindowDays` (30), failed provisioning, and tenants below
  `TenantMigrator.LatestSchemaVersion`.
- **Authorization & desktop isolation:** `AdminPanelController` (`api/v1/admin`) requires
  `[Authorize(Roles = Roles.SuperAdmin)]` and every Admin Panel service method refuses tenant roles.
  `TenantAccessPolicy` continues to refuse `SuperAdmin` on all tenant data. Desktop registers one
  `admin-panel` module (`WithPlatformOnly()`, visible only to `SuperAdmin`) backed exclusively by
  `ApiPlatformAdminService` (no direct-DB mode, no `Api:Use*Api` flag, no Master connection string).
  `LoginForm` adds a **Register your business** link opening Designer-based `RegisterBusinessDialog`.
  `SessionStarter` starts `SuperAdmin` sessions without opening a tenant database.
- **Master migration:** One strictly additive Master migration `20261211063649_AddTenantRegistrations`
  plus idempotent `docs/sql/master_super_admin.sql`. Tenant migrations and
  `TenantMigrator.ExpectedLastMigration` are untouched.

## Practical 3NF schema normalization (Run 3NF)

- **Master single source of truth (`M-01`, `M-02`):** `Tenants.PlanId`, `Tenants.ExpiresAtUtc`, and
  `AspNetUsers.BranchId` are dropped. `Subscriptions` is the sole authority for active plan, expiry,
  and billing suspension (`Active`/`Suspended`/`Expired`/`Replaced`), while `Tenants.Status` records
  workspace provisioning lifecycle (`Provisioning`, `Active`, `Failed`). `WorkspaceReadOnlyCheck.EvaluateWithTierAsync`
  computes both read-only mode and plan tier from the current non-`Replaced` `Subscription`.
  `TenantRegistrations` adds `FK_TenantRegistrations_AspNetUsers_ReviewedByUserId` (`Restrict`),
  `UX_TenantRegistrations_PendingEmail` (`WHERE [Status] = N'Pending'`), and
  `UX_TenantRegistrations_TenantId` (`WHERE [TenantId] IS NOT NULL`).
- **Tenant `BranchId` hierarchy (`N-15`):** `SyncEntity` holds common sync/audit/concurrency columns
  without `BranchId`; `BaseEntity : SyncEntity` adds `BranchId` strictly for the seven branch-owned
  roots (`Staffs`, `Parcels`, `Contacts`, `Leads`, `Deals`, `Campaigns`, `ServiceCases`), every one
  backed by a `Restrict` SQL FK to `Branches.Id`. The 17 child/workspace tables and all 10 new tables
  inherit `SyncEntity` and resolve branch scope via their owning root.
- **10 new normalized Tenant tables (25 -> 35 Tenant tables, including 4 M:N junctions):**
  - `ActionDismissals` (`Staff 1:N`, `UX_ActionDismissals_Staff_Signature`), replacing
    `Settings['action-dismissals.v1']`.
  - `CommissionRuleVersions` (`UX_CommissionRuleVersions_RuleVersion`) plus M:N override junctions
    `CommissionRuleAgentOverrides` (`RuleVersion <-> Staff`) and `CommissionRuleParcelOverrides`
    (`RuleVersion <-> Parcel`), replacing `Settings['deals.commission-rules']`.
  - `ExternalReferrers` (`UX_ExternalReferrers_PhoneNormalized`) and 1:1 `ContactReferrals`
    (`CK_ContactReferrals_ExactlyOneReferrer` including non-self check, `UX_ContactReferrals_ContactId`),
    replacing the 4 referrer columns on `Contacts`; `ReferralBonuses` adds `ReferrerKind` (text enum),
    `ReferrerContactId` FK, `ExternalReferrerId` FK, `CK_ReferralBonuses_ExactlyOneReferrer`, and
    `UX_ReferralBonuses_DealId` while preserving `ReferrerName` as a payout snapshot.
  - `Utilities` (`UX_Utilities_Name`) and M:N junction `ParcelUtilities` (`Parcel <-> Utility`),
    replacing 1NF `Parcels.Utilities` text (`ParcelUtilityNames` preserves DTO/UI string compatibility).
  - `CampaignFilterParcels` (`Campaign <-> Parcel` M:N) and `CampaignFilterTemperatures`, plus
    `Campaigns.AudienceFilterSet` and `Campaigns.AudienceFilterSource`, replacing `Campaigns.AudienceJson`
    and derived `Campaigns.RecipientCount`; `CampaignAudience` drops duplicate `Channel`,
    `ConsentSnapshotAtUtc`, and legacy `UX_CampaignAudience_Campaign_Contact_Channel`.
- **Additional Tenant cleanup & integrity (`N-08`, `N-11`, `N-12`, `N-19`):** Dropped
  `LandownerPayouts.OwnerId`, `Documents.StoragePath`, `ParcelPhotos.StoragePath`, and
  `Commissions.RecipientRole`. Added `Commissions.RecipientKind` (`Staff`/`Company`, text enum) +
  `CK_Commissions_RecipientKind`, `Documents` `CK_Documents_TypeMatchesTarget`, Staff FKs on
  `Campaigns.{SubmittedByStaffId, ReviewedByStaffId, MarkedSentByStaffId}` and
  `ServiceCases.ArchivedByStaffId`, and unique index `UX_Outbox_ChangeId` on `Outbox.ChangeId`.
- **Migrations & SQL scripts:** Master `20261211141025_NormalizeMasterSchema`
  (`docs/sql/master_3nf.sql`) and Tenant `20261211141029_NormalizeTenantSchema3NF`
  (`docs/sql/tenant_3nf.sql`, pinned in `TenantMigrator.ExpectedLastMigration`). Both migrations wrap
  their history-preserving backfill SQL in `sp_executesql` for batch-safe first-run and idempotent
  re-run execution without hard-deleting history.

## Strict role separation (Run SA2)

Option B of the role review. The code now matches the use case diagram one for one: an Agent does the
operational work, a Tenant Admin reviews, confirms, approves and configures. No role does both halves
of the same workflow, so a record can never be made and approved by the same person by role.

### The two write gates

`TenantAccessPolicy` (WayPlot.domain/Common/Security/TenantAccessPolicy.cs) gains
`RequireOperationalMutation(action)` and keeps `RequireTenantAdmin(action)`:

- `RequireOperationalMutation` allows an Agent, and a system operation, and refuses everyone else. A
  Tenant Admin is refused with "Cannot {action}: only an Agent does this work. Tenant Admins review
  and approve it."
- `RequireTenantAdmin` allows a Tenant Admin, and a system operation, and refuses everyone else. It
  runs before any write, so a Branch Manager is refused as read-only and an Agent is refused as a
  role.
- `RequireDataMutation` stays for the writes that two roles genuinely share: dismiss and restore a
  reminder, refresh deal statuses, record a service case, resolve an inquiry or feedback, and delete
  a campaign (an Agent may delete only their own draft, a Tenant Admin may delete any state).
- Both `RequireOperationalMutation` and `RequireTenantAdmin` let `ICurrentUser.IsSystemOperation`
  through the role check and still refuse a read-only workspace, so `TenantSeeder` and the
  migrations keep working.
- `CanOperationalWork` and `OperationalUnavailableReason` give the screens the same answer, so a
  muted control and the service refusal cannot disagree.

### Agent-only operational writes

`ParcelService` (plot a parcel, create or edit an owner), `ParcelPhotoService` (add or remove a
photo), `ContactService` (capture, edit), `ContactImportService` (import), `LeadService` (attach a
lead, add a lead, switch a lot, set a viewing date, move a stage), `InteractionService` (log),
`DealService` (request Closed, record a payment), `DocumentService` (add deal or parcel documents),
`CampaignService` (draft, save, audience, submit, export, mark sent, cancel, archive),
`ServiceCaseService` (convert an inquiry to a lead) and `MessageService` (prepare or mark a payment
reminder).

`CanPlotParcel`, `CanEditParcel` and `CanEditContact` are now Agent-only, and an Agent still edits
only their own parcel or contact. A Tenant Admin sees the map and the contact list but is offered no
capture, import, plot, edit or photo control.

### Tenant Admin-only oversight writes

Confirm or return a Closed request, cancel or default a deal, confirm or return a payment
(`DealService`); reassign leads, contacts or records (`LeadService`); change a parcel price, reassign
or archive a parcel, archive an owner (`ParcelService`); archive a contact (`ContactService`);
remove a document (`DocumentService`); approve or reject a campaign (`CampaignService`); approve or
pay a commission or referral bonus, change commission rules (`CommissionService`); start review,
assign, resolve a complaint, reopen or archive a service case, read archived cases
(`ServiceCaseService`); change commission, pipeline, scoring or reminder rules; manage staff,
branches and splits, landowner payouts and archived cases.

### The API refuses the same calls

Controller `[Authorize(Roles = ...)]` attributes now match the services: Agent-only on the agent
write routes (plot and edit parcels, owners, contact capture and update, parcel photos, leads,
interactions, request Closed, record a payment, add documents, campaign draft routes, payment
reminder, convert an inquiry) and Tenant Admin-only on the oversight routes (price, reassign, archive,
confirm and return, approvals, commission rules, document removal, resolve a complaint,
owner and contact archive). The service gate still decides, so a route change alone cannot widen a
rule.

### What this overrides

This run deliberately replaces the earlier shared-write rules, where a Tenant Admin could also plot
parcels, edit contacts, record payments and draft campaigns (Run B2b and the rows that allowed
`admin.a` to record and confirm payments). Branch Manager stays read-only; only the diagram oval is
reworded to "View branch agents and parcels". The Agent and Tenant Admin demo accounts are used
as before: `ana.a` does the operational work, `admin.a` reviews and approves.

## LIVE-FIX (LIVE1 defects L1 to L5)

- **Demo seeding is a demo-tenant rule.** `DemoSeedPolicy.IsDemoTenant` accepts only the three
  databases in `Db1SeedSpec.DatabaseNames`. `TenantSeeder.SeedAsync` returns success without writing
  for any other tenant, and `LoginForm` asks `TenantSeeder.ShouldSeed` before it calls the seeder, so
  a tenant created by registration approval never seeds and never shows a seeding error. Such a
  workspace opens empty and usable; its Tenant Admin may still start work normally.
- **A failed seed does not lock the workspace.** A seed that stopped leaves `InProgress`; the next
  sign-in reads it through `DemoSeedPolicy.UsableState` as a seed that never ran, and the failure
  paths clear both seed marks, so a retry is possible without `Reset demo data`.
- **Admin Panel tenant rows carry the schema version.** `TenantSubscriptionRow.SchemaVersion` (the
  applied tenant migration count the Master row already holds, written by `TenantMigrator`) is shown
  as a read-only **Schema version** column. No contract, API or schema change.
- **Review queue groups keep their current order and names.** The contract defines the queue as
  Closed requests and payments awaiting confirmation, and lists open complaints and archived cases as
  separate reads. It states no group order and no "Open cases" name, so LIVE-FIX changed nothing
  there.
