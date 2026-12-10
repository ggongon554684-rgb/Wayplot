# WayPlot Tenant Schema — Third Normal Form (3NF) Audit

**Audit date:** 2026-12-10
**Scope:** Read-only audit of all 23 tenant database tables defined in `WayPlot.infrastructure/Data/TenantDbContext.cs` and `WayPlot.domain/Entities/*.cs` through tenant migration `20261202071749_ArchiveServiceCases`. No database was opened and no code or migration was changed.

> **Legend — Normalization vs. Intentional Snapshots**
> - **1NF violation:** Multi-valued/repeating attributes stored in one column (JSON arrays, comma-separated lists).
> - **3NF violation:** A non-key column depends on another non-key column (transitive dependency), repeats data owned by another table, or encodes multiple entity types in nullable polymorphic columns.
> - **Intentional snapshot:** Financial, legal, or audit values deliberately frozen at transaction time (e.g., `Deal.Price`, `MessageLog.Address`, `Commission.Amount`). These are called out explicitly so Phase 5 does not break accounting/audit history.

---

## 1. Summary of 3NF / 1NF Violations (Actionable Findings)

| ID | Table(s) | Column(s) | Violation Type | Proposed Normalization (Junction / Lookup Table) | Migration Risk |
|---|---|---|---|---|---|
| N-01 | `Deals` | `ContactId`, `ParcelId` (vs `LeadId`) | 3NF transitive dependency (`LeadId -> ContactId, ParcelId`) | Derive from `Lead`; if DB-level one-active-deal-per-parcel uniqueness is still required without `Deals.ParcelId`, add `ActiveParcelDeals(ParcelId PK/UQ, DealId UQ FK)`. | **High** |
| N-02 | `Owners`, `Contacts` | `Name`/`FullName`, `Phone`, `Email` | Repeated person entity across two tables (merged in memory by phone digits in `ContactService.ListPeopleAsync`) | Shared `Parties(Id, FullName, Phone, PhoneNormalized, Email)` supertype referenced 1:1 by `Contacts(PartyId FK)` and `Owners(PartyId FK)` (or `PartyRoles` junction). | **High** |
| N-03 | `Contacts` | `ReferrerContactId`, `ReferrerStaffId`, `ReferrerName`, `ReferrerPhone` | 3NF polymorphic referrer arc + embedded external person entity (repeated names/phones, no Contact FK, no exclusivity CHECK) | `ExternalReferrers(Id, FullName, Phone, PhoneNormalized)` + `ContactReferrals(ContactId PK/FK, ReferrerKind, ReferrerContactId FK, ReferrerStaffId FK, ExternalReferrerId FK)` with exclusivity CHECK. | **Medium** |
| N-04 | `ReferralBonuses` | `ReferrerContactId`, `ReferrerStaffId`, `ReferrerName` | 3NF polymorphic referrer arc + copied name + missing `ReferrerContactId` FK (duplicates referrer from `Deal -> Lead -> Contact`) | Link via `ReferrerKind` + FK to `Contacts` / `Staffs` / `ExternalReferrers` (or `ContactReferrals`) with exclusivity CHECK; keep explicit `RecipientDisplayNameSnapshot` only for historical payout receipts. | **Medium** |
| N-05 | `Campaigns` | `PromotionsJson` | 1NF repeating group stored as JSON array | `CampaignPromotions(Id, CampaignId FK, Label)` (or lookup `PromotionTypes(Id, Name)` + junction `CampaignPromotions(CampaignId, PromotionTypeId)`). | **Low–Medium** |
| N-06 | `Campaigns` | `AudienceJson`, `RecipientCount` | 1NF multi-valued filter (`ParcelIds`, `Temperatures`) stored as JSON without FKs; M:N audience not normalized; derived `RecipientCount` | `CampaignAudience(CampaignId FK, ContactId FK, Channel, ConsentSnapshotAtUtc)` junction table (matches Phase 4); optionally `CampaignTargetParcels(CampaignId, ParcelId)` and `CampaignTargetTemperatures(CampaignId, Temperature)` if filters remain stored. | **Medium** |
| N-07 | `ServiceCases` | `ContactId`, `OwnerId`, `LeadId`, `ParcelId`, `DealId`; `Rating`, `SubjectStaffId`, `AssignedToStaffId` | 3NF overlapping transitive FKs (`Deal -> Lead -> Contact/Parcel`, `Parcel -> Owner`), polymorphic party arc, and subtype-specific sparse columns | Unify `ContactId`/`OwnerId` via `PartyId` (if N-02 is adopted) and store only the most specific anchor or a normalized `ServiceCaseLinks` / subtype split (`ServiceCaseComplaints`, `ServiceCaseFeedback`); add missing FK on `ArchivedByStaffId`. | **Medium–High** |
| N-08 | `LandownerPayouts` | `OwnerId` (vs `DealId`) | 3NF transitive dependency (`DealId -> ParcelId -> OwnerId`) | Derive from `Deal -> Parcel -> Owner`, or document explicitly as a payout-time recipient snapshot with a composite/trigger guard. | **Medium** |
| N-09 | `Contacts` | `Phone`, `PhoneNormalized` | 3NF functional dependency between non-key columns (`Phone -> PhoneNormalized`) | Store canonical `PhoneNormalized` only (format in UI/DTO), or replace `PhoneNormalized` with a SQL `PERSISTED` computed column. | **Low–Medium** |
| N-10 | `Parcels` | `Utilities`, `Zoning`, `RoadAccess`; `GeoJson` vs `Latitude`/`Longitude`/`AreaSqm` | 1NF multi-valued free text (`Utilities`); repeated unnormalized categorical strings (`Zoning`, `RoadAccess`); redundant/drift-prone geometry attributes | Lookup `Utilities(Id, Name)` + junction `ParcelUtilities(ParcelId, UtilityId)`; lookup tables `ZoningTypes` and `RoadAccessTypes` if standardized reporting is wanted. | **Low–Medium** |
| N-11 | `Documents`, `ParcelPhotos` | `StoragePath`; `Documents(DealId, ParcelId)` | Non-key `StoragePath` (`"db:" + Id`) is functionally determined by PK `Id`; polymorphic target arc on `Documents` | Drop `StoragePath` (or make nullable for future external storage only); optionally replace `Documents` polymorphic FKs with `DealDocuments` / `ParcelDocuments` junction tables. | **Low** (`StoragePath`) / **Medium** (table split) |
| N-12 | `Commissions` | `RecipientRole` (vs `RecipientStaffId`) | 3NF transitive dependency (`RecipientStaffId -> Staff.Role`) + overloaded `"Company"` sentinel when `RecipientStaffId` is null | Replace sentinel with `RecipientKind` (`Staff` / `Company`) lookup/enum; keep role snapshot column only if historical staff role changes must be frozen on payouts. | **Low–Medium** |
| N-13 | `Interactions` | `Rating`, `ComplaintStatus`, `ResolvedAtUtc` | 3NF subtype-specific sparse columns dependent on `Type` (legacy Feedback/Complaint rows superseded by `ServiceCases`) | Keep frozen as read-only legacy columns, or migrate legacy rows to `ServiceCases` and drop the 3 columns. | **Medium** |
| N-14 | `MessageLogs` | `CampaignId`, `DealId` (vs `Kind`) | Polymorphic target without SQL CHECK binding `Kind` to the matching FK | Add CHECK constraint `([Kind] = N'Promo' AND [CampaignId] IS NOT NULL AND [DealId] IS NULL) OR ([Kind] = N'PaymentReminder' AND [DealId] IS NOT NULL AND [CampaignId] IS NULL)` (or split tables). | **Low** |
| N-15 | 22 `BaseEntity` tables | `BranchId` | Inherited on child tables where `BranchId` is transitively determined by parent (`Payments`, `Commissions`, `StageHistories`, `Interactions`, `ParcelPhotos`, `ParcelPhotoData`, `Documents`, `DocumentData`, `LandownerPayouts`, `ReferralBonuses`, `DuplicateInquiries`, `MessageLogs`) and unused on `Branches` itself; only `Staff.BranchId` has a SQL FK | Keep `BranchId` (with FK to `Branches.Id`) only on branch-owned roots (`Staffs`, `Parcels`, `Contacts`, `Leads`, `Deals`, `Campaigns`, `ServiceCases`) or add FKs to `Branches.Id` after auditing child consistency. | **Medium–High** |
| N-16 | `Leads` | `CloseRequested`, `LastActivityAtUtc` | Derived/cached state duplicating `Deals` (`ConfirmedAtUtc IS NULL AND IsActive = 1`) and max timestamp across `Interactions`/`StageHistories` | Derive or keep explicitly documented as maintained operational cache columns (used by pipeline ordering/scoring). | **Low–Medium** |
| N-17 | `Settings` | `Value` | 1NF structured JSON configs stored in EAV `nvarchar(max)` (`PipelineStages`, `LeadScoringRules`, `ActionRules`, `CommissionRules`, `CompanyProfile`) | Keep EAV for scalar settings; promote relational/frequently queried configs (e.g., `PipelineStages`, `CommissionRules`) to dedicated tables only if SQL joins/reporting are needed. | **Low–Medium** |

---

## 2. Complete Table-by-Table Audit (All 23 Tenant Tables)

Every table below inherits `BaseEntity` (`Id`, `BranchId`, `CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy`, `Version`, `SyncStatus`, `IsDeleted`) except `Outbox`.

### Platform & Configuration

1. **`Branches`** (`WayPlot.domain/Entities/Platform.cs:15-18`, `TenantDbContext.cs:93-97`)
   - **Columns:** `Id`, `Name` (unique where `IsDeleted = 0`), base columns.
   - **3NF assessment:** Clean for domain data. Minor schema smell: inherits nullable `BaseEntity.BranchId` on the `Branches` table itself (redundant/unused self-column; no FK).
   - **Proposed fix:** Exclude/ignore `BranchId` on `Branch` only if refactoring `BaseEntity`. **Migration risk:** Low.

2. **`Staffs`** (`Platform.cs:6-13`, `TenantDbContext.cs:86-91`)
   - **Columns:** `Id`, `UserId` (unique), `Username`, `FullName`, `Role`, `IsActive`, `BranchId` (FK -> `Branches.Id`), base columns.
   - **3NF assessment:** `Username`, `FullName`, and `Role` replicate Master database `AspNetUsers` / `AspNetRoles`. Because Master and Tenant are physically separate databases, SQL FKs cannot cross them; this is an **intentional cross-database projection** maintained by `TenantStaffProvisioner` and `SessionStarter`. Within the tenant database, `Staffs` is in 3NF.
   - **Migration risk:** None (keep as cross-DB projection).

3. **`Settings`** (`Platform.cs:21-25`, `TenantDbContext.cs:99-103`)
   - **Columns:** `Id`, `Key` (unique), `Value`, base columns.
   - **3NF assessment:** **N-17 (1NF — intentional EAV).** `Value` holds serialized JSON documents (company profile, pipeline stage settings, lead scoring rules, action rules, commission rules).
   - **Proposed fix:** Keep EAV for low-cardinality tenant settings, or extract specific relational configs into dedicated tables (`PipelineStages`, `CommissionRules`) only if SQL reporting requires them. **Migration risk:** Low–Medium.

4. **`Outbox`** (`Platform.cs:28-39`, `TenantDbContext.cs:296-300`)
   - **Columns:** `Id`, `ChangeId`, `TableName`, `RecordId`, `Operation`, `PayloadJson`, `CreatedAtUtc`, `Attempts`. (Does not inherit `BaseEntity`.)
   - **3NF assessment:** Intentional transactional outbox queue (`PayloadJson` is a serialized change event, not an application entity). *Integrity note:* `ChangeId` lacks a unique index despite the XML comment stating retries must not create duplicates.
   - **Migration risk:** Low (adding unique index on `ChangeId` after deduplication check).

### Data Collection (Owners, Parcels, Contacts)

5. **`Owners`** (`WayPlot.domain/Entities/DataCollection.cs:5-11`, `TenantDbContext.cs:81`)
   - **Columns:** `Id`, `Name`, `Phone`, `Email`, `ListingAgreementOnFile`, base columns.
   - **3NF assessment:** **N-02 (Repeated person entity vs. `Contacts`).** `Owners` and `Contacts` both store people's names, phones, and emails with no shared identity key. When a landowner is also recorded as a `Contact` (`ContactType.Landowner` or buyer), `ContactService.ListPeopleAsync` merges them at read time by normalizing phone digits in C# (`ContactService.cs:333-375`). Editing an owner does not update the contact (or vice versa), causing name/phone/email drift. `Owners` also lacks `PhoneNormalized` and phone/email uniqueness.
   - **Proposed fix:** Shared `Parties` table (`Id`, `FullName`, `Phone`, `PhoneNormalized`, `Email`) linked 1:1 from `Owners(PartyId FK)` and `Contacts(PartyId FK)`.
   - **Migration risk:** **High** — touches `ContactService`, `ParcelService`, `ServiceCaseService`, `LandownerPayoutService`, `TenantSeeder`, and existing tenant data deduplication where owner and contact phones/names differ slightly.

6. **`Parcels`** (`DataCollection.cs:13-34`, `TenantDbContext.cs:105-111`)
   - **Columns:** `Id`, `Label` (unique where `IsDeleted = 0`), `Description`, `AreaSqm`, `Zoning`, `Price`, `ReservationFee`, `Status`, `GeoJson`, `Latitude`, `Longitude`, `TaxDeclarationNo`, `TitleNo`, `Utilities`, `RoadAccess`, `OwnerId` (FK -> `Owners.Id`), `AssignedStaffId` (FK -> `Staffs.Id`), base columns.
   - **3NF assessment:** **N-10.**
     - `Utilities` stores multiple utilities in one free-text string (1NF repeating-group violation if queried per utility).
     - `Zoning` and `RoadAccess` store repeated categorical labels as free text (update/spelling anomaly).
     - `Latitude`/`Longitude` overlap with `GeoJson` geometry, and `AreaSqm` is entered independently of polygon geometry (can drift, though business/title area often differs legally from sketched map area — treat as authoritative entered value unless product decides otherwise).
   - **Proposed fix:** Lookup `Utilities(Id, Name)` + junction `ParcelUtilities(ParcelId, UtilityId)`; optional lookup tables `ZoningTypes(Id, Name)` and `RoadAccessTypes(Id, Name)`.
   - **Migration risk:** **Low–Medium** — existing free-text `Utilities` strings must be parsed/mapped during migration; updates `ParcelService`, `ParcelDialog`, and `ParcelDto`.

7. **`ParcelPhotos`** (`DataCollection.cs:36-43`, `TenantDbContext.cs:81`)
   - **Columns:** `Id`, `ParcelId` (FK -> `Parcels.Id`), `FileName`, `StoragePath`, base columns.
   - **3NF assessment:** **N-11.** `StoragePath` is always `"db:" + Id` (`DataCollection.cs:41-42`), so it is functionally determined by PK `Id`. Also inherits transitive/bare `BranchId` (**N-15**).
   - **Proposed fix:** Remove `StoragePath` (or keep nullable only if external storage providers are planned). **Migration risk:** Low.

8. **`ParcelPhotoData`** (`DataCollection.cs:45-52`, `TenantDbContext.cs:113-118`)
   - **Columns:** `Id`, `ParcelPhotoId` (unique FK -> `ParcelPhotos.Id`), `ContentType`, `SizeBytes`, `ImageBytes`, `ThumbnailBytes`, base columns.
   - **3NF assessment:** Proper 1:1 vertical split keeping large blobs out of metadata queries. Minor derived attribute: `SizeBytes` duplicates `DATALENGTH(ImageBytes)` (useful so list queries avoid reading `ImageBytes`). Inherits transitive/bare `BranchId` (**N-15**).
   - **Migration risk:** None needed for `SizeBytes` (pragmatic projection); Low–Medium if trimming `BranchId`.

9. **`Contacts`** (`DataCollection.cs:54-71`, `TenantDbContext.cs:120-135`)
   - **Columns:** `Id`, `FullName`, `Phone`, `PhoneNormalized` (unique filtered), `Email` (unique filtered), `Source`, `Type`, `ConsentSms`, `ConsentEmail`, `ConsentAtUtc`, `ReferrerContactId`, `ReferrerStaffId` (FK -> `Staffs.Id`), `ReferrerName`, `ReferrerPhone`, `AssignedStaffId` (FK -> `Staffs.Id`), base columns.
   - **3NF assessment:**
     - **N-02:** Duplicates person identity with `Owners`.
     - **N-03 (Polymorphic referrer columns):** `ReferrerContactId`, `ReferrerStaffId`, `ReferrerName`, and `ReferrerPhone` encode three mutually exclusive referrer types in one row. `ReferrerContactId` has no FK to `Contacts`; there is no SQL CHECK enforcing at most one referrer source; and outside referrers (`ReferrerName`, `ReferrerPhone`) are embedded directly on `Contacts`, repeating their name/phone on every referred contact (update anomaly).
     - **N-09 (`Phone` vs `PhoneNormalized`):** `PhoneNormalized` is functionally dependent on `Phone`.
     - *Note:* `ConsentAtUtc` is a single timestamp shared by two booleans (`ConsentSms`, `ConsentEmail`), so per-channel consent dates cannot be distinguished without a child `ContactConsents(ContactId, Channel, Granted, ChangedAtUtc)` table (low-severity design note).
   - **Proposed fix:**
     - For N-03: `ExternalReferrers(Id, FullName, Phone, PhoneNormalized)` + `ContactReferrals(ContactId PK/FK, ReferrerKind, ReferrerContactId FK, ReferrerStaffId FK, ExternalReferrerId FK)` with exclusivity CHECK.
     - For N-09: Store canonical `PhoneNormalized` only (format in UI) or use a persisted computed column.
   - **Migration risk:** **Medium** (N-03), **Low–Medium** (N-09), **High** (N-02).

10. **`DuplicateInquiries`** (`WayPlot.domain/Entities/DuplicateInquiry.cs:5-15`, `TenantDbContext.cs:137-144`)
    - **Columns:** `Id`, `ContactId` (FK -> `Contacts.Id`), `ParcelId` (FK -> `Parcels.Id`), `Source`, `OccurredAtUtc`, `RecordedByStaffId` (FK -> `Staffs.Id`), `Details`, base columns.
    - **3NF assessment:** Clean append-only audit table. Only note is inherited bare `BranchId` (**N-15**).
    - **Migration risk:** Low.

### Main Transaction (Leads, Interactions, History)

11. **`Leads`** (`WayPlot.domain/Entities/MainTransaction.cs:5-19`, `TenantDbContext.cs:146-153`)
    - **Columns:** `Id`, `ContactId` (FK -> `Contacts.Id`), `ParcelId` (FK -> `Parcels.Id`), `Stage`, `CloseRequested`, `OfferAmount`, `LostReason`, `AppointmentAtUtc`, `LastActivityAtUtc`, `AssignedStaffId` (FK -> `Staffs.Id`), base columns.
    - **3NF assessment:** Core FKs are clean (`Leads` is the M:N association between `Contacts` and `Parcels` with pipeline state). **N-16:** `CloseRequested` duplicates whether an unconfirmed active `Deal` exists for this lead, and `LastActivityAtUtc` is a cached max timestamp over `Interactions`/`StageHistories`. `LostReason` is subtype-specific to `Stage = Lost` (low-severity sparse column).
    - **Proposed fix:** Keep `LastActivityAtUtc` as an explicit maintained index/sort cache (or compute via view); optionally replace `CloseRequested` with query against pending `Deals`. **Migration risk:** Low–Medium.

12. **`Interactions`** (`MainTransaction.cs:21-37`, `TenantDbContext.cs:219-220`)
    - **Columns:** `Id`, `LeadId` (FK -> `Leads.Id`), `Type`, `Channel`, `Direction`, `OccurredAtUtc`, `Note`, `Rating`, `ComplaintStatus`, `ResolvedAtUtc`, `LoggedByStaffId` (FK -> `Staffs.Id`), base columns.
    - **3NF assessment:** **N-13.** `Rating` depends on `Type = Feedback`; `ComplaintStatus` and `ResolvedAtUtc` depend on `Type = Complaint`. New complaints and feedback now go to `ServiceCases`, leaving these three columns as legacy sparse attributes. Also inherits transitive/bare `BranchId` (**N-15**).
    - **Proposed fix:** Keep read-only for legacy history, or migrate legacy Complaint/Feedback rows into `ServiceCases` and drop the 3 columns. **Migration risk:** Medium.

13. **`StageHistories`** (`MainTransaction.cs:40-49`, `TenantDbContext.cs:222-223`)
    - **Columns:** `Id`, `LeadId` (FK -> `Leads.Id`), `FromStage`, `ToStage`, `ChangedAtUtc`, `ChangedByStaffId` (FK -> `Staffs.Id`), `Note`, base columns.
    - **3NF assessment:** Clean append-only transition log. Inherits transitive/bare `BranchId` (**N-15**).
    - **Migration risk:** Low.

### Deals, Payments, Commissions, Payouts & Documents

14. **`Deals`** (`WayPlot.domain/Entities/DealsPayments.cs:5-35`, `TenantDbContext.cs:155-172`)
    - **Columns:** `Id`, `LeadId`, `ParcelId`, `ContactId` (composite FK `(LeadId, ContactId, ParcelId)` -> `Leads(Id, ContactId, ParcelId)`), `AgentStaffId` (FK -> `Staffs.Id`), `Price`, `Discount`, `ReservationFee`, `DownPayment`, `IsInstallment`, `InstallmentCount`, `InstallmentAmount`, `DueDay`, `LatePenaltyPercentPerMonth`, `Status`, `IsActive` (filtered unique `UX_Deal_OneActivePerParcel` on `ParcelId`), `ConfirmedAtUtc`, `ConfirmedByStaffId` (FK -> `Staffs.Id`), `TerminationReason`, `TerminationMoneyOutcome`, `RefundedAmount`, `TerminatedAtUtc`, `TerminatedByStaffId` (FK -> `Staffs.Id`), base columns.
    - **3NF assessment:**
      - **N-01 (Transitive dependency — `ContactId`, `ParcelId` vs `LeadId`):** `LeadId` already uniquely determines both `ContactId` and `ParcelId`. The composite FK (`TenantDbContext.cs:160-163`) prevents cross-row drift today, so integrity is protected, but the columns remain redundant in 3NF (and `ParcelId` is kept primarily to host the filtered unique index `UX_Deal_OneActivePerParcel`).
      - *Intentional snapshots (not violations to remove):* `Price`, `Discount`, `ReservationFee`, `DownPayment`, installment terms, and `AgentStaffId` are contractual transaction snapshots that must not change if parcel pricing or lead assignment later changes.
      - *Minor state redundancy:* `IsActive` overlaps with `Status` (`Current`/`Overdue` vs `FullyPaid`/`Cancelled`/`Defaulted`), though it powers the filtered unique index cleanly. Termination fields (`Termination*`, `RefundedAmount`) are sparse subtype fields for terminated deals (could optionally move to `DealTerminations(DealId PK/FK, ...)`).
    - **Proposed fix:** Drop `Deals.ContactId` (join through `Lead.ContactId`). To drop `Deals.ParcelId` too without losing the DB race guard, introduce `ActiveParcelDeals(ParcelId PK/UQ FK, DealId UQ FK)` populated while a deal holds a parcel and deleted on termination/full payment.
    - **Migration risk:** **High** — `Deals.ContactId` and `Deals.ParcelId` are heavily queried across `DealService`, `DealRepository`, `ContactService`, `ServiceCaseService`, `BusinessIntelligenceQueries`, `UX_Deal_OneActivePerParcel`, and unit/integration tests.

15. **`Payments`** (`DealsPayments.cs:37-50`, `TenantDbContext.cs:174-180`)
    - **Columns:** `Id`, `DealId` (FK -> `Deals.Id`), `PaidAtUtc`, `Amount`, `Method`, `ReceiptNo` (unique where `IsDeleted = 0`), `RecordedByStaffId` (FK -> `Staffs.Id`), `Status`, `ReviewNote`, `ConfirmedAtUtc`, `ConfirmedByStaffId` (FK -> `Staffs.Id`), base columns.
    - **3NF assessment:** Clean child table. Only note is transitive/bare `BranchId` (**N-15**).
    - **Migration risk:** Low.

16. **`Commissions`** (`DealsPayments.cs:52-62`, `TenantDbContext.cs:182-186`)
    - **Columns:** `Id`, `DealId` (FK -> `Deals.Id`), `RecipientStaffId` (nullable FK -> `Staffs.Id`), `RecipientRole`, `Rate`, `Amount`, `Status`, `PaidAtUtc`, base columns.
    - **3NF assessment:** **N-12.** When `RecipientStaffId` is set, `RecipientRole` duplicates `Staff.Role` (transitive dependency, unless kept explicitly as role-at-payout snapshot). When `RecipientStaffId` is null, `RecipientRole = "Company"` acts as an untyped polymorphic discriminator. `Rate` and `Amount` are intentional financial snapshots. Inherits transitive/bare `BranchId` (**N-15**).
    - **Proposed fix:** Add `RecipientKind` (`Staff` / `Company`) and optionally remove or rename `RecipientRole` to `RecipientRoleSnapshot`. **Migration risk:** Low–Medium.

17. **`ReferralBonuses`** (`DealsPayments.cs:64-74`, `TenantDbContext.cs:188-189`)
    - **Columns:** `Id`, `DealId` (FK -> `Deals.Id`), `ReferrerContactId` (no FK), `ReferrerStaffId` (FK -> `Staffs.Id`), `ReferrerName`, `Amount`, `Status`, `PaidAtUtc`, base columns.
    - **3NF assessment:** **N-04.** Repeats the polymorphic referrer pattern from `Contacts` with no SQL FK on `ReferrerContactId` and no exclusivity CHECK constraint; `ReferrerName` copies the referrer's name (useful as an immutable payout snapshot, but untied to any normalized external referrer row). Inherits transitive/bare `BranchId` (**N-15**).
    - **Proposed fix:** Add FK to `Contacts` and `ExternalReferrers` (aligning with N-03) plus exclusivity CHECK; document/keep `ReferrerName` only as an explicit payout-receipt display snapshot. **Migration risk:** Medium.

18. **`Documents`** (`DealsPayments.cs:76-86`, `TenantDbContext.cs:191-202`)
    - **Columns:** `Id`, `DealId` (FK -> `Deals.Id`), `ParcelId` (FK -> `Parcels.Id`), `Type`, `FileName`, `StoragePath`, `UploadedByStaffId` (FK -> `Staffs.Id`), base columns.
    - **3NF assessment:** **N-11.** Polymorphic target (`DealId` vs `ParcelId`, already guarded by `CK_Documents_ExactlyOneTarget`) and `StoragePath` functionally derived from PK `Id` (`"db:" + Id`). Inherits transitive/bare `BranchId` (**N-15**).
    - **Proposed fix:** Drop `StoragePath` (low risk); optionally split into `DealDocuments` / `ParcelDocuments` junction tables if removing polymorphic arcs (medium risk).

19. **`DocumentData`** (`DealsPayments.cs:88-94`, `TenantDbContext.cs:204-211`)
    - **Columns:** `Id`, `DocumentId` (unique FK -> `Documents.Id`), `ContentType`, `SizeBytes`, `Content`, base columns.
    - **3NF assessment:** Clean 1:1 vertical blob split. `SizeBytes` is derived from `DATALENGTH(Content)` (pragmatic metadata column). Inherits transitive/bare `BranchId` (**N-15**).
    - **Migration risk:** None needed for `SizeBytes`.

20. **`LandownerPayouts`** (`DealsPayments.cs:96-106`, `TenantDbContext.cs:213-217`)
    - **Columns:** `Id`, `DealId` (FK -> `Deals.Id`), `OwnerId` (FK -> `Owners.Id`), `RecordedByStaffId` (FK -> `Staffs.Id`), `Amount`, `PaidAtUtc`, `Reference`, base columns.
    - **3NF assessment:** **N-08.** `OwnerId` is transitively determined by `DealId -> ParcelId -> OwnerId` with no DB constraint ensuring `LandownerPayout.OwnerId == Deal.Parcel.OwnerId`. Inherits transitive/bare `BranchId` (**N-15**).
    - **Proposed fix:** Drop `OwnerId` (resolve through `Deal -> Parcel -> Owner`) unless historical owner transfer requires keeping `PaidToOwnerId` as an explicit snapshot. **Migration risk:** Medium.

### Campaigns & Messaging

21. **`Campaigns`** (`WayPlot.domain/Entities/Campaigns.cs:9-39`, `TenantDbContext.cs:225-237`)
    - **Columns:** `Id`, `Name`, `ParcelId` (FK -> `Parcels.Id`), `Offer`, `PromotionsJson`, `ValidFromUtc`, `ValidToUtc`, `Channel`, `Subject`, `Body`, `AudienceJson`, `Status`, `ReviewNote`, `SubmittedAtUtc`, `SubmittedByStaffId` (no FK), `ReviewedAtUtc`, `ReviewedByStaffId` (no FK), `RecipientCount`, `MarkedSentAtUtc`, `MarkedSentByStaffId` (no FK), `CreatedByStaffId` (FK -> `Staffs.Id`), base columns.
    - **3NF assessment:** **N-05 & N-06 (High-priority 1NF/3NF violations).**
      - `PromotionsJson` stores a multi-valued list of promotions in one JSON string column (1NF violation).
      - `AudienceJson` stores multi-valued filter lists (`ParcelIds`, `Temperatures`) in one JSON string column without referential integrity to `Parcels` (1NF violation), and the M:N campaign-to-contact audience is not stored in a junction table.
      - `RecipientCount` is a derived count cached on the parent row (3NF violation unless explicitly kept as a submission-time snapshot).
      - *Integrity note:* `SubmittedByStaffId`, `ReviewedByStaffId`, and `MarkedSentByStaffId` lack SQL FKs to `Staffs.Id` (only `CreatedByStaffId` has an FK).
    - **Proposed fix:** Add `CampaignPromotions(Id, CampaignId FK, Label)` (or lookup + junction) and `CampaignAudience(CampaignId FK, ContactId FK, Channel, ConsentSnapshotAtUtc)` junction table (directly aligned with Phase 4); add missing Staff FKs on actor columns; drop or snapshot-label `RecipientCount`.
    - **Migration risk:** **Medium** — requires migrating existing JSON blobs and updating `CampaignService`, `CampaignRepository`, and `CampaignsView` (already scoped into Phase 4 for `CampaignAudience`).

22. **`MessageLogs`** (`Campaigns.cs:46-63`, `TenantDbContext.cs:239-250`)
    - **Columns:** `Id`, `Kind`, `CampaignId` (FK -> `Campaigns.Id`), `ContactId` (FK -> `Contacts.Id`), `DealId` (FK -> `Deals.Id`), `Channel`, `Address`, `Status`, `Reason`, `QueuedAtUtc`, `SentAtUtc`, `SentVia`, base columns.
    - **3NF assessment:**
      - `Address` duplicates `Contact.Phone` or `Contact.Email`, but is an **intentional immutable delivery snapshot** (records the exact phone/email sent to on that date even if the contact later updates their details).
      - **N-14:** Polymorphic `CampaignId` vs `DealId` has no SQL CHECK enforcing agreement with `Kind` (`Promo` vs `PaymentReminder`). Inherits transitive/bare `BranchId` (**N-15**).
    - **Proposed fix:** Keep `Address` as delivery snapshot; add CHECK constraint binding `Kind` to `CampaignId`/`DealId`. **Migration risk:** Low.

### Service Cases

23. **`ServiceCases`** (`WayPlot.domain/Entities/ServiceCase.cs:5-38`, `TenantDbContext.cs:252-294`, migration `20261202071749_ArchiveServiceCases.cs`)
    - **Columns:** `Id`, `Kind`, `Status`, `ContactId` (FK -> `Contacts.Id`), `OwnerId` (FK -> `Owners.Id`), `LeadId` (FK -> `Leads.Id`), `ParcelId` (FK -> `Parcels.Id`), `DealId` (FK -> `Deals.Id`), `Channel`, `OccurredAtUtc`, `Summary`, `Details`, `Rating`, `RecordedByStaffId` (FK -> `Staffs.Id`), `AssignedToStaffId` (FK -> `Staffs.Id`), `SubjectStaffId` (FK -> `Staffs.Id`), `ResolutionNote`, `ResolvedAtUtc`, `ResolvedByStaffId` (FK -> `Staffs.Id`), `ArchivedAtUtc`, `ArchivedByStaffId` (no FK), `ArchiveReason`, base columns.
    - **3NF assessment:** **N-07.**
      - Overlapping transitive FKs: `DealId` already determines `LeadId`, `ParcelId`, and `ContactId`; `LeadId` already determines `ContactId` and `ParcelId`; `ParcelId` already determines `OwnerId`. Only `ServiceCaseService.RecordAsync` validates consistency — SQL allows contradictory combinations (e.g., `DealId` belonging to Contact A with `ContactId` pointing to Contact B).
      - Polymorphic party arc (`ContactId` vs `OwnerId`, guarded by `CK_ServiceCases_HasParty`).
      - Subtype-specific sparse columns: `Rating` applies only to `Feedback` (guarded by `CK_ServiceCases_Rating`); `SubjectStaffId` and `AssignedToStaffId` apply only to `Complaint` (no SQL CHECK).
      - *Integrity note:* `ArchivedByStaffId` added in `20261202071749_ArchiveServiceCases` has no SQL FK to `Staffs.Id` and no index.
    - **Proposed fix:** Unify `ContactId`/`OwnerId` via `PartyId` if N-02 is approved; store only the primary subject anchor (or normalize links into `ServiceCaseLinks` / composite FKs) and optionally extract `ServiceCaseComplaints` / `ServiceCaseFeedback` subtype tables; add `ArchivedByStaffId` FK to `Staffs.Id`.
    - **Migration risk:** **Medium–High** — touches `ServiceCaseService`, `ServiceCaseRepository`, `BusinessIntelligenceQueries`, `AdminReviewPresenter`, `ContactsView`, and `ServiceCaseTests`.

---

## 3. Recommended Prioritization for Phase 5 Approval

When selecting items for Phase 5 (single migration), the findings group naturally by risk vs. value:
- **Already covered by Phase 4:** `N-06` (`CampaignAudience` junction table).
- **Low–Medium risk, high cleanliness:** `N-03` + `N-04` (normalized referrers + Contact FK + exclusivity CHECK), `N-05` (`CampaignPromotions`), `N-14` (`MessageLogs` Kind CHECK), `N-11` (drop derived `StoragePath`), missing Staff FKs (`Campaign.*ByStaffId`, `ServiceCases.ArchivedByStaffId`), and `Outbox.ChangeId` unique index.
- **High-impact structural refactors (highest migration/code churn — approve explicitly):** `N-01` (`Deals.ContactId`/`ParcelId`), `N-02` (unified `Parties` for `Owners` + `Contacts`), `N-07` (`ServiceCases` link/subtype redesign), and `N-15` (`BaseEntity.BranchId` cleanup).
