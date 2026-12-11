# WayPlot — Strict Third Normal Form (3NF) Audit (Post-SA1 & Post-TREE1)

- **Audit date:** 2026-12-11
- **Branch / Tree inspected:** `copilot/tree-cleanup` (post-SA1 commit `4b327fe`, post-TREE1 folder layout; read-only audit — no code, migrations, or databases were touched)
- **Model snapshots inspected:**
  - Master: `WayPlot.infrastructure/Migrations/Master/MasterDbContextModelSnapshot.cs` through `20261211063649_AddTenantRegistrations`
  - Tenant: `WayPlot.infrastructure/Migrations/Tenant/TenantDbContextModelSnapshot.cs` through `20261211034814_CampaignRedesign`
- **Other authoritative sources read:** `MasterDbContext.cs`, `TenantDbContext.cs`, `AppUser.cs`, `BaseEntity.cs`, `Enums.cs`, `MasterEntities.cs`, all 7 files under `WayPlot.domain/Entities/`, all 2 Master + 18 Tenant migrations, `WayPlot_CRM_Documentation_v3txt.txt`, `docs/DESIGN_CONTRACT.md`, service/query implementations (`PlatformAdminService.cs`, `WorkspaceReadOnlyCheck.cs`, `AuthController.cs`, `ContactService.cs`, `ParcelService.cs`, `DealService.cs`, `CommissionService.cs`, `LandownerPayoutService.cs`, `ServiceCaseService.cs`, `CampaignService.cs`, `ActionInbox.cs`, `TenantStaffProvisioner.cs`, `SessionStarter.cs`, `TenantMigrator.cs`, `TenantSeeder.cs`), and the prior 2026-12-10 `docs/review/REVIEW_3NF.md`.

> **Normal-form criteria used strictly in this audit**
> - **1NF:** Every column holds one atomic value — no arrays, JSON documents/lists, comma-separated values, or repeating column groups.
> - **2NF:** Every non-key attribute depends on the **whole** of every minimal candidate key (relevant to composite primary keys and composite minimal unique indexes). Single-column-key tables satisfy 2NF automatically (noted as `Pass (N/A — single-column key)`).
> - **3NF:** Every non-key attribute depends on a candidate key and **not** transitively on another non-key attribute, nor duplicates a fact owned by another table without being a justified point-in-time snapshot.
> - **Intentional Snapshot / Projection:** Financial, legal, consent, or cross-database audit values deliberately frozen at transaction time or projected across physically isolated SQL Server databases. Classified separately from violations with documented business justification.

---

## 1. Complete Database & Table Inventory

### Summary Counts
| Database | Modeled Tables (EF Snapshot) | Domain Tables | ASP.NET Identity Tables | Physical Tables in SQL Server (incl. `__EFMigrationsHistory`) |
| --- | ---: | ---: | ---: | ---: |
| **Master (`MasterDbContext`)** | **11** | 4 | 7 | 12 |
| **Tenant (`TenantDbContext`)** | **25** | 25 | 0 | 26 |
| **Total** | **36** | **29** | **7** | **38** |

### Master Database Tables (11)
- **WayPlot domain (4):** `Plans`, `Tenants`, `Subscriptions`, `TenantRegistrations`
- **ASP.NET Core Identity (7):** `AspNetUsers` *(extended by `AppUser`)*, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`

### Tenant Database Tables (25)
1. `Branches`
2. `Staffs`
3. `Settings`
4. `Outbox` *(entity `OutboxEntry`)*
5. `Owners`
6. `Parcels`
7. `ParcelPhotos`
8. `ParcelPhotoData`
9. `Contacts`
10. `DuplicateInquiries`
11. `Leads`
12. `Interactions`
13. `StageHistories`
14. `Deals`
15. `Payments`
16. `Commissions`
17. `ReferralBonuses`
18. `Documents`
19. `DocumentData`
20. `LandownerPayouts`
21. `Campaigns`
22. `CampaignAudience` *(entity `CampaignAudienceMember`)*
23. `CampaignPromotions`
24. `MessageLogs`
25. `ServiceCases`

---

## 2. Table-by-Table Normalization Audit (All 36 Modeled Tables)

> **Shared `BaseEntity` columns (`WayPlot.domain/Common/BaseEntity.cs:8-19`):** All 24 tenant tables except `Outbox` inherit `Id` (PK), `BranchId` (`uniqueidentifier NULL`), `CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy`, `Version` (concurrency token), `SyncStatus` (`Pending`/`Synced`/`Conflict`), `IsDeleted`. `Created*`/`Updated*`/`Version`/`SyncStatus`/`IsDeleted` depend directly on row `Id`. `BranchId` is analyzed explicitly per table below and aggregated under **N-15**.

### 2.1 Master Database (`MasterDbContext` — 11 Tables)

#### M-T1. `Plans`
- **Evidence:** `WayPlot.domain/Master/MasterEntities.cs:5-12`; `MasterDbContext.cs:32-37`; `MasterDbContextModelSnapshot.cs:156-185`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `Name` (`IX_Plans_Name`, unique).
- **Non-key columns & dependencies:** `Name`, `Tier`, `MonthlyPrice`, `IsActive` — all depend solely on `Id`.
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: Pass.**

#### M-T2. `Tenants`
- **Evidence:** `MasterEntities.cs:14-26`; `MasterDbContext.cs:39-46`; `MasterDbContextModelSnapshot.cs:232-278`; `PlatformAdminService.cs:426,495-496,533-537,563-568,649-656`; `TenantMigrator.cs:26-35,79`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `DatabaseName` (`IX_Tenants_DatabaseName`, unique).
- **Non-key columns & dependencies:**
  - `Name`, `ServerName`, `DatabaseName`, `CreatedAtUtc` -> depend on `Id`.
  - `SchemaVersion` -> **Intentional cross-DB projection** (mirrors count of applied rows in the tenant DB's `__EFMigrationsHistory` so Master overview does not open tenant DBs; `DESIGN_CONTRACT.md:451-452`).
  - `PlanId` (FK -> `Plans.Id`) -> **duplicates active `Subscriptions.PlanId`** (**M-01**).
  - `ExpiresAtUtc` -> **duplicates active `Subscriptions.ExpiresAtUtc`** (**M-01**).
  - `Status` (`Provisioning`/`Active`/`Suspended`/`Failed`) -> mixes provisioning lifecycle (`Provisioning`/`Failed`) with subscription state (`Active`/`Suspended`), duplicating `Subscriptions.Status` (**M-01**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (M-01).**

#### M-T3. `Subscriptions`
- **Evidence:** `MasterEntities.cs:28-41`; `MasterDbContext.cs:48-61`; `MasterDbContextModelSnapshot.cs:187-230`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `TenantId` filtered `WHERE [Status] = N'Active'` (`UX_Subscriptions_OneActivePerTenant`, unique).
- **Non-key columns & dependencies:**
  - `TenantId` (FK -> `Tenants.Id`), `PlanId` (FK -> `Plans.Id`), `Status` (`Active`/`Suspended`/`Expired`/`Replaced`), `StartsAtUtc`, `ExpiresAtUtc`, `PaymentReference` -> depend on `Id`.
  - `SuspendedReason` -> sparse nullable attribute applicable only when `Status = Suspended` (no SQL CHECK binding it to `Status = N'Suspended'`, minor subtype sparsity).
  - *Cross-table overlap:* `PlanId`, `ExpiresAtUtc`, and `Status` (`Active`/`Suspended`) are mirrored onto `Tenants` (**M-01**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (M-01 cross-table duplication with `Tenants`; minor unguarded `SuspendedReason` sparsity).**

#### M-T4. `TenantRegistrations`
- **Evidence:** `MasterEntities.cs:47-66`; `MasterDbContext.cs:63-76`; `MasterDbContextModelSnapshot.cs:280-350`; `PlatformAdminService.cs:47,140-291`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`. *(Gap: duplicate pending email rule in `PlatformAdminService.cs:47` has no filtered unique index `WHERE [Status] = N'Pending'`, and `TenantId` has a non-unique index rather than filtered unique `WHERE [TenantId] IS NOT NULL`.)*
- **Non-key columns & dependencies:**
  - `BusinessName`, `ContactName`, `Email`, `Phone`, `PlanId` (FK -> `Plans.Id`), `PaymentReference`, `SubmittedAtUtc` -> **Intentional immutable intake snapshot** of what the applicant submitted prior to tenant creation (`WayPlot_CRM_Documentation_v3txt.txt:179-193`).
  - `Status` (`Pending`/`Approved`/`Rejected`), `ReviewedByUserId` *(missing SQL FK to `AspNetUsers.Id` — **M-02**)*, `ReviewedAtUtc`, `RejectionReason` *(only when `Rejected`)*, `TenantId` (FK -> `Tenants.Id`), `ProvisioningNote` -> depend on `Id`.
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: Pass (snapshots intentional), with Integrity Gap (M-02: missing `ReviewedByUserId` FK and missing filtered unique indexes).**

#### M-T5. `AspNetUsers` (`AppUser`)
- **Evidence:** `WayPlot.infrastructure/Identity/AppUser.cs:6-12`; `MasterDbContext.cs:78-83`; `MasterDbContextModelSnapshot.cs:352-432`; `DESIGN_CONTRACT.md:20`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `NormalizedUserName` filtered `WHERE [NormalizedUserName] IS NOT NULL` (`UserNameIndex`).
- **Non-key columns & dependencies:**
  - Standard ASP.NET Identity columns (`UserName`, `NormalizedUserName`, `Email`, `NormalizedEmail`, `EmailConfirmed`, `PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `PhoneNumber`, `PhoneNumberConfirmed`, `TwoFactorEnabled`, `LockoutEnd`, `LockoutEnabled`, `AccessFailedCount`): framework-managed (`NormalizedUserName`/`NormalizedEmail` are standard Identity index columns).
  - `TenantId` (nullable FK -> `Tenants.Id`), `DisplayName`, `IsActive` -> depend on `Id`.
  - `BranchId` (`AppUser.cs:9`, `MasterDbContextModelSnapshot.cs:361`) -> **dead cross-DB shadow column** (**M-02**). Never read or populated by `AuthController` or `SessionStarter`; `DESIGN_CONTRACT.md:20` establishes `Staff.BranchId` in the tenant DB as the sole branch source.
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (M-02 dead un-FK'd `BranchId` duplicate; framework-standard Identity `Normalized*` columns accepted as framework convention).**

#### M-T6 to M-T11. Standard ASP.NET Core Identity Tables (`AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`)
- **Evidence:** `MasterDbContextModelSnapshot.cs:25-154,434-483`.
- **Keys & Dependencies:**
  - `AspNetRoles`: PK `Id`; UQ `NormalizedName` (filtered); `Name`, `NormalizedName`, `ConcurrencyStamp` depend on `Id`. **1NF/2NF/3NF: Pass** *(framework `NormalizedName` convention)*.
  - `AspNetUserRoles`: Composite PK `(UserId, RoleId)` (FKs -> `AspNetUsers`, `AspNetRoles`); all-key junction. **1NF/2NF/3NF: Pass.**
  - `AspNetUserClaims`: PK `Id` (`int` identity); `UserId` (FK), `ClaimType`, `ClaimValue` depend on `Id`. **1NF/2NF/3NF: Pass.**
  - `AspNetRoleClaims`: PK `Id` (`int` identity); `RoleId` (FK), `ClaimType`, `ClaimValue` depend on `Id`. **1NF/2NF/3NF: Pass.**
  - `AspNetUserLogins`: Composite PK `(LoginProvider, ProviderKey)`; `ProviderDisplayName` and `UserId` (FK) depend on full composite key. **1NF/2NF/3NF: Pass.**
  - `AspNetUserTokens`: Composite PK `(UserId, LoginProvider, Name)`; `Value` depends on full triple. **1NF/2NF/3NF: Pass.**

---

### 2.2 Tenant Database (`TenantDbContext` — 25 Tables)

#### T-01. `Branches`
- **Evidence:** `WayPlot.domain/Entities/Admin/TenantWorkspace.cs:16-19`; `TenantDbContext.cs:97-101`; `TenantDbContextModelSnapshot.cs:25-74`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `Name` filtered `WHERE [IsDeleted] = 0` (`IX_Branches_Name`).
- **Non-key columns & dependencies:** `Name` and audit columns depend on `Id`. Inherited `BaseEntity.BranchId` is a meaningless self-column with no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (minor — N-15 meaningless inherited `BranchId`).**

#### T-02. `Staffs`
- **Evidence:** `TenantWorkspace.cs:7-14`; `TenantDbContext.cs:90-95`; `TenantDbContextModelSnapshot.cs:1912-1976`; `TenantStaffProvisioner.cs:11-70`; `SessionStarter.cs:58-87`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `UserId` (`IX_Staffs_UserId`, unique).
- **Non-key columns & dependencies:** `UserId`, `IsActive`, `BranchId` (FK -> `Branches.Id`) depend on `Id`. `Username`, `FullName`, `Role` replicate Master `AspNetUsers`/`AspNetRoles` — **Intentional cross-DB projection** because Master and Tenant are physically separate databases (`DESIGN_CONTRACT.md:20`).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: Pass (cross-DB projection intentional).**

#### T-03. `Settings`
- **Evidence:** `TenantWorkspace.cs:22-26`; `TenantDbContext.cs:103-107`; `TenantDbContextModelSnapshot.cs:1858-1910`; `ActionInbox.cs:245,340`; `CommissionService.cs:24`; `CommissionContracts.cs:20-47`; `PipelineStageContracts.cs:10-16,198`; `LeadScoring.cs:198`; `CompanyProfileService.cs:22`; `TenantSeeder.cs:39-40`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `Key` (`IX_Settings_Key`, unique).
- **Non-key columns & dependencies:**
  - `Key` -> depends on `Id`.
  - `Value` (`nvarchar(max)`) -> holds **8 known keys**: 2 scalar seed flags (`demo.seed-state`, `demo.expansion-40-state`) and **6 structured JSON blobs**, including multi-row operational data (`action-dismissals.v1`: up to 2,000 per-staff rows `{Signature, DismissedAtUtc, StaffId}` in one cell) and nested version-history arrays with un-FK'd GUID references (`deals.commission-rules` -> `Overrides[]` referencing `Staffs.Id`/`Parcels.Id`; `PipelineStages` -> `History[].Stages[]`) plus structured config objects (`lead-scoring-rules.v1`, `action-reminder-rules.v1`, `CompanyProfile`) (**N-17**).
  - `BranchId` -> inherited bare column with no FK on a tenant-wide table (**N-15**).
- **Verdict:** **1NF: FAIL (N-17) | 2NF: Pass (single-column key) | 3NF: FAIL (N-15 bare `BranchId`; N-17 un-FK'd relational overrides/dismissals inside JSON).**

#### T-04. `Outbox` (`OutboxEntry`)
- **Evidence:** `TenantWorkspace.cs:29-40`; `TenantDbContext.cs:356-360`; `TenantDbContextModelSnapshot.cs:1233-1269`.
- **PK:** `Id` (`Guid`). *(Does not inherit `BaseEntity`.)*
- **Candidate keys (unique indexes):** None besides `Id`. *(Integrity gap: `ChangeId` XML comment says retries must never create duplicates, yet `ChangeId` has no unique index — **N-19**.)*
- **Non-key columns & dependencies:** `ChangeId`, `TableName`, `RecordId`, `Operation`, `CreatedAtUtc`, `Attempts` depend on `Id`. `PayloadJson` is an **Intentional transactional-outbox event envelope**. *(Unconfirmed at runtime: no production outbox writer or backup consumer exists in the codebase yet; only `TenantSeeder.cs:247` clears `db.Outbox`.)*
- **Verdict:** **1NF: Pass (outbox envelope intentional) | 2NF: Pass (single-column key) | 3NF: Pass, with Integrity Gap (N-19 missing unique index on `ChangeId`).**

#### T-05. `Owners`
- **Evidence:** `WayPlot.domain/Entities/DataCollection/DataCollection.cs:5-11`; `TenantDbContextModelSnapshot.cs:1271-1325`; `ContactService.cs:337-379`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id` *(lacks normalized phone/email uniqueness)*.
- **Non-key columns & dependencies:**
  - `ListingAgreementOnFile` -> depends on `Id`.
  - `Name`, `Phone`, `Email` -> **duplicates person identity stored in `Contacts`** (`FullName`, `Phone`, `Email`) with no shared key; merged at read time in C# by normalized phone digits (`ContactService.cs:337-379`) (**N-02**).
  - `BranchId` -> bare un-FK'd column on an owner table that is tenant-wide per `DESIGN_CONTRACT.md:19` (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-02 duplicate person entity; N-15 bare `BranchId`).**

#### T-06. `Parcels`
- **Evidence:** `DataCollection.cs:13-34`; `TenantDbContext.cs:109-115`; `TenantDbContextModelSnapshot.cs:1327-1437`; `DESIGN_CONTRACT.md:22`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `Label` filtered `WHERE [IsDeleted] = 0` (`UX_Parcel_Label`).
- **Non-key columns & dependencies:**
  - `Label`, `Description`, `Price`, `ReservationFee`, `Status`, `TaxDeclarationNo`, `TitleNo`, `OwnerId` (FK -> `Owners.Id`), `AssignedStaffId` (FK -> `Staffs.Id`) -> depend on `Id`.
  - `AreaSqm` -> **Intentional authoritative metadata** (`DESIGN_CONTRACT.md:22`: title/listing area is kept independent of drawn map geometry).
  - `Utilities` (`nvarchar(max)`) -> multi-valued free-text list of utilities in one column (**N-10**, 1NF violation).
  - `Zoning`, `RoadAccess` (`nvarchar(max)`) -> atomic single labels (Pass 1NF/3NF strictly, but unconstrained free text creates spelling/update inconsistency; lookup standardization recommended in **N-10**).
  - `GeoJson`, `Latitude`, `Longitude` -> spatial payload + coordinates (`Latitude`/`Longitude` overlap with polygon centroid when `GeoJson` is set; **N-10**).
  - `BranchId` -> branch-owned root, **lacks SQL FK to `Branches.Id`** (**N-15**).
- **Verdict:** **1NF: FAIL (N-10 `Utilities` list) | 2NF: Pass (single-column key) | 3NF: FAIL (N-15 missing `BranchId` FK; N-10 geometry/categorical hygiene).**

#### T-07. `ParcelPhotos`
- **Evidence:** `DataCollection.cs:36-43`; `TenantDbContextModelSnapshot.cs:1439-1492`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:**
  - `ParcelId` (FK -> `Parcels.Id`), `FileName` -> depend on `Id`.
  - `StoragePath` -> always `"db:" + Id` (`DataCollection.cs:41-42`), deterministically redundant with PK `Id` (**N-11**).
  - `BranchId` -> transitively determined by `ParcelId -> Parcel.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-11 derived `StoragePath`; N-15 transitive bare `BranchId`).**

#### T-08. `ParcelPhotoData`
- **Evidence:** `DataCollection.cs:45-52`; `TenantDbContext.cs:117-122`; `TenantDbContextModelSnapshot.cs:1494-1555`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `ParcelPhotoId` (`IX_ParcelPhotoData_ParcelPhotoId`, unique FK -> `ParcelPhotos.Id`).
- **Non-key columns & dependencies:**
  - `ParcelPhotoId`, `ContentType`, `ImageBytes`, `ThumbnailBytes` -> depend on `Id` (1:1 vertical blob split).
  - `SizeBytes` -> derived from `DATALENGTH(ImageBytes)`, **Intentional pragmatic metadata cache** so `ParcelPhotoRepository.ListByParcelAsync` avoids loading `ImageBytes`.
  - `BranchId` -> transitively determined by `ParcelPhotoId -> ParcelPhoto -> Parcel.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-15 transitive bare `BranchId`; `SizeBytes` intentional cache).**

#### T-09. `Contacts`
- **Evidence:** `DataCollection.cs:54-71`; `TenantDbContext.cs:124-139`; `TenantDbContextModelSnapshot.cs:459-563`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `PhoneNormalized` filtered (`UX_Contact_Phone`), `Email` filtered (`UX_Contact_Email`).
- **Non-key columns & dependencies:**
  - `FullName`, `Phone`, `Email` -> **duplicates person identity with `Owners`** (**N-02**).
  - `PhoneNormalized` -> non-key deterministic derivation from `Phone` (`Phone -> PhoneNormalized`, **N-09**).
  - `Source`, `Type`, `ConsentSms`, `ConsentEmail`, `ConsentAtUtc`, `AssignedStaffId` (FK -> `Staffs.Id`) -> depend on `Id` *(note: single `ConsentAtUtc` serves two channel booleans)*.
  - `ReferrerContactId` *(no SQL FK to `Contacts.Id`!)*, `ReferrerStaffId` (FK -> `Staffs.Id`), `ReferrerName`, `ReferrerPhone` -> polymorphic 3-way referrer arc without exclusivity CHECK + embedded external referrer entity repeating outsider name/phone across multiple referred contacts (**N-03**).
  - `BranchId` -> branch-owned root, **lacks SQL FK to `Branches.Id`** (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-02, N-03, N-09, N-15).**

#### T-10. `DuplicateInquiries`
- **Evidence:** `WayPlot.domain/Entities/DataCollection/DuplicateInquiry.cs:5-15`; `TenantDbContext.cs:141-148`; `TenantDbContextModelSnapshot.cs:832-899`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:** `ContactId` (FK -> `Contacts.Id`), `ParcelId` (nullable FK -> `Parcels.Id`), `Source`, `OccurredAtUtc`, `RecordedByStaffId` (FK -> `Staffs.Id`), `Details` -> depend on `Id`. `BranchId` -> transitively determined by `ContactId`/`ParcelId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-15 transitive bare `BranchId`).**

#### T-11. `Leads`
- **Evidence:** `WayPlot.domain/Entities/MainTransaction/MainTransaction.cs:5-19`; `TenantDbContext.cs:150-157`; `TenantDbContextModelSnapshot.cs:1053-1133`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `(Id, ContactId, ParcelId)` (`UX_Lead_Id_ContactId_ParcelId` / `AK_Leads_Id_ContactId_ParcelId` — superkey containing `Id`, created solely as principal key for `Deals` composite FK). *(Note: the business rule "one open lead per contact per parcel" is enforced in `LeadService` rather than by a filtered unique index.)*
- **Non-key columns & dependencies:**
  - `ContactId` (FK -> `Contacts.Id`), `ParcelId` (FK -> `Parcels.Id`), `Stage`, `OfferAmount`, `LostReason` *(sparse: `Stage = Lost` only)*, `AppointmentAtUtc`, `AssignedStaffId` (FK -> `Staffs.Id`) -> depend on `Id`.
  - `CloseRequested` -> derived boolean duplicating presence of an unconfirmed active `Deal` for this `LeadId` (**N-16**).
  - `LastActivityAtUtc` -> cached max timestamp over creation / `Interactions` / `StageHistories` (**N-16**).
  - `BranchId` -> branch-owned root (or derivable from `AssignedStaffId`/`ParcelId`), **lacks SQL FK to `Branches.Id`** (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-16 derived state/cache; N-15 missing `BranchId` FK).**

#### T-12. `Interactions`
- **Evidence:** `MainTransaction.cs:21-37`; `TenantDbContext.cs:223-224`; `TenantDbContextModelSnapshot.cs:901-983`; `DESIGN_CONTRACT.md:60`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:**
  - `LeadId` (FK -> `Leads.Id`), `Type`, `Channel`, `Direction`, `OccurredAtUtc`, `Note`, `LoggedByStaffId` (FK -> `Staffs.Id`) -> depend on `Id`.
  - `Rating` (`Type = Feedback` only), `ComplaintStatus` & `ResolvedAtUtc` (`Type = Complaint` only) -> subtype-specific sparse legacy columns superseded by `ServiceCases` (`DESIGN_CONTRACT.md:60`) (**N-13**).
  - `BranchId` -> transitively determined by `LeadId -> Lead.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-13 subtype sparsity; N-15 transitive bare `BranchId`).**

#### T-13. `StageHistories`
- **Evidence:** `MainTransaction.cs:40-49`; `TenantDbContext.cs:226-227`; `TenantDbContextModelSnapshot.cs:1978-2043`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:** `LeadId` (FK -> `Leads.Id`), `FromStage`, `ToStage`, `ChangedAtUtc`, `ChangedByStaffId` (FK -> `Staffs.Id`), `Note` -> depend on `Id`. `BranchId` -> transitively determined by `LeadId -> Lead.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-15 transitive bare `BranchId`).**

#### T-14. `Deals`
- **Evidence:** `WayPlot.domain/Entities/DealsPayments/DealsPayments.cs:5-35`; `TenantDbContext.cs:159-176`; `TenantDbContextModelSnapshot.cs:565-697`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `ParcelId` filtered `WHERE [IsActive] = 1 AND [IsDeleted] = 0` (`UX_Deal_OneActivePerParcel`).
- **Non-key columns & dependencies:**
  - `LeadId`, `ContactId`, `ParcelId` (composite FK `(LeadId, ContactId, ParcelId)` -> `Leads(Id, ContactId, ParcelId)`, plus individual FKs to `Contacts` and `Parcels`) -> `LeadId -> (ContactId, ParcelId)` is a **3NF transitive dependency** (**N-01**), even though the composite FK prevents cross-row drift.
  - `AgentStaffId` (FK -> `Staffs.Id`) -> **Intentional snapshot** (selling agent frozen at closing; `DESIGN_CONTRACT.md:39`).
  - `Price`, `Discount`, `ReservationFee`, `DownPayment`, `IsInstallment`, `InstallmentCount`, `InstallmentAmount`, `DueDay`, `LatePenaltyPercentPerMonth` -> **Intentional contractual snapshots** frozen at confirmation (`DESIGN_CONTRACT.md:75-80,106-148`).
  - `Status`, `ConfirmedAtUtc`, `ConfirmedByStaffId` (FK), `TerminationReason`, `TerminationMoneyOutcome`, `RefundedAmount`, `TerminatedAtUtc`, `TerminatedByStaffId` (FK) -> depend on `Id` *(termination columns are sparse for terminal deals)*.
  - `IsActive` -> derived from `Status` (`Current`/`Overdue` vs `FullyPaid`/`Cancelled`/`Defaulted`), kept solely to anchor `UX_Deal_OneActivePerParcel` (**N-01**).
  - `BranchId` -> branch-owned root (or derived from `Lead`), **lacks SQL FK to `Branches.Id`** (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-01 transitive `ContactId`/`ParcelId` and derived `IsActive`; N-15 missing `BranchId` FK; financial terms & `AgentStaffId` are intentional snapshots).**

#### T-15. `Payments`
- **Evidence:** `DealsPayments.cs:37-50`; `TenantDbContext.cs:178-184`; `TenantDbContextModelSnapshot.cs:1557-1645`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `ReceiptNo` filtered `WHERE [IsDeleted] = 0` (`UX_Payment_Receipt`).
- **Non-key columns & dependencies:** `DealId` (FK -> `Deals.Id`), `PaidAtUtc`, `Amount`, `Method`, `ReceiptNo`, `RecordedByStaffId` (FK), `Status`, `ReviewNote`, `ConfirmedAtUtc`, `ConfirmedByStaffId` (FK) -> depend on `Id`. `BranchId` -> transitively determined by `DealId -> Deal.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-15 transitive bare `BranchId`).**

#### T-16. `Commissions`
- **Evidence:** `DealsPayments.cs:52-62`; `TenantDbContext.cs:186-190`; `TenantDbContextModelSnapshot.cs:387-457`; `CommissionService.cs:284-293`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:**
  - `DealId` (FK -> `Deals.Id`), `RecipientStaffId` (nullable FK -> `Staffs.Id`), `Status`, `PaidAtUtc` -> depend on `Id`.
  - `Rate`, `Amount` -> **Intentional financial snapshots** frozen at deal confirmation (`WayPlot_CRM_Documentation_v3txt.txt:46-49`).
  - `RecipientRole` (`nvarchar(max)`) -> transitively duplicates `Staff.Role` when `RecipientStaffId` is non-null AND doubles as an untyped `"Company"` discriminator sentinel when `RecipientStaffId` is null (**N-12**).
  - `BranchId` -> transitively determined by `DealId -> Deal.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-12 `RecipientRole`; N-15 transitive bare `BranchId`; `Rate`/`Amount` intentional snapshots).**

#### T-17. `ReferralBonuses`
- **Evidence:** `DealsPayments.cs:64-74`; `TenantDbContext.cs:192-193`; `TenantDbContextModelSnapshot.cs:1647-1716`; `CommissionService.cs:295-343`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`. *(Note: `CommissionService.cs:186` enforces at most 1 bonus per deal in C#, not via a filtered unique index on `DealId`.)*
- **Non-key columns & dependencies:**
  - `DealId` (FK -> `Deals.Id`), `Status`, `PaidAtUtc` -> depend on `Id`.
  - `Amount` -> **Intentional financial snapshot** frozen at deal confirmation.
  - `ReferrerName` -> **Intentional display snapshot** for payout receipts (`CommissionService.cs:310`).
  - `ReferrerContactId` *(no SQL FK to `Contacts.Id`!)*, `ReferrerStaffId` (FK -> `Staffs.Id`) -> polymorphic referrer arc without exclusivity CHECK or Contact FK, copying referrer from `Deal -> Lead -> Contact` (**N-04**).
  - `BranchId` -> transitively determined by `DealId -> Deal.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-04 polymorphic arc + missing FK/CHECK; N-15 transitive bare `BranchId`; `Amount`/`ReferrerName` intentional snapshots).**

#### T-18. `Documents`
- **Evidence:** `DealsPayments.cs:76-86`; `TenantDbContext.cs:195-206`; `TenantDbContextModelSnapshot.cs:699-770`; `DocumentContracts.cs:201-206`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:**
  - `DealId` (nullable FK -> `Deals.Id`), `ParcelId` (nullable FK -> `Parcels.Id`) -> exclusive polymorphic arc guarded by `CK_Documents_ExactlyOneTarget` (**N-11**).
  - `Type` -> allowed values depend functionally on which target FK is populated (Deal: `Contract`/`DeedOfSale`/`BuyerId`/`Receipt`; Parcel: `Title`/`TaxDeclaration`), enforced only in C# (`DocumentFileRules.IsTypeAllowed`), not in SQL (**N-11**).
  - `FileName`, `UploadedByStaffId` (FK -> `Staffs.Id`) -> depend on `Id`.
  - `StoragePath` -> always `"db:" + Id` (`DESIGN_CONTRACT.md:165`), deterministically redundant with PK `Id` (**N-11**).
  - `BranchId` -> transitively determined by parent `Deal` or `Parcel`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-11 derived `StoragePath`, polymorphic arc & unguarded `Type`-vs-target rule; N-15 transitive bare `BranchId`).**

#### T-19. `DocumentData`
- **Evidence:** `DealsPayments.cs:88-94`; `TenantDbContext.cs:208-215`; `TenantDbContextModelSnapshot.cs:772-830`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `DocumentId` (`IX_DocumentData_DocumentId`, unique FK -> `Documents.Id`).
- **Non-key columns & dependencies:** `DocumentId`, `ContentType`, `Content` -> depend on `Id` (1:1 vertical blob split). `SizeBytes` -> **Intentional pragmatic metadata cache** (`DocumentRepository.cs:176`). `BranchId` -> transitively determined by `DocumentId -> Document`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-15 transitive bare `BranchId`; `SizeBytes` intentional cache).**

#### T-20. `LandownerPayouts`
- **Evidence:** `DealsPayments.cs:96-106`; `TenantDbContext.cs:217-221`; `TenantDbContextModelSnapshot.cs:985-1051`; `LandownerPayoutService.cs:29,44`; `DESIGN_CONTRACT.md:153`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:**
  - `DealId` (FK -> `Deals.Id`), `RecordedByStaffId` (FK -> `Staffs.Id`), `Amount`, `PaidAtUtc`, `Reference` -> depend on `Id`.
  - `OwnerId` (FK -> `Owners.Id`) -> **3NF transitive dependency** (`DealId -> ParcelId -> OwnerId`) with no SQL guard preventing `LandownerPayout.OwnerId != Deal.Parcel.OwnerId`; `LandownerPayoutService.cs:29,44` even reads `deal.Parcel.Owner.Name` rather than `payout.Owner` (**N-08**).
  - `BranchId` -> transitively determined by `DealId -> Deal.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-08 transitive `OwnerId`; N-15 transitive bare `BranchId`).**

#### T-21. `Campaigns`
- **Evidence:** `WayPlot.domain/Entities/Campaigns/Campaigns.cs:9-73`; `TenantDbContext.cs:229-257`; `TenantDbContextModelSnapshot.cs:76-249`; `CampaignContracts.cs:9-19`; `CampaignService.cs:253,435-446,1416-1460`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:**
  - `Name`, `ParcelId` (nullable FK -> `Parcels.Id`), `Offer`, `ValidFromUtc`, `ValidToUtc`, `Channel`, `Subject` *(Email only)*, `Body`, `Reason`, `OriginKpiKey`, `OriginRowKey`, `GoalMetric`, `GoalTarget`, `GoalWindowDays`, `DeletionReason`, `DeletionNote`, `DeletedAtUtc`, `DeletedByStaffId` (FK -> `Staffs.Id`), `Status`, `ReviewNote`, `SubmittedAtUtc`, `ReviewedAtUtc`, `MarkedSentAtUtc`, `CreatedByStaffId` (FK -> `Staffs.Id`) -> depend on `Id`.
  - `SubmittedByStaffId`, `ReviewedByStaffId`, `MarkedSentByStaffId` -> **missing SQL FKs to `Staffs.Id`** (**N-19**).
  - `AudienceJson` (`nvarchar(2000)`) -> JSON object containing multi-valued arrays `Temperatures[]` and `ParcelIds[]` (un-FK'd `Parcel` GUIDs) + scalar `Source` (**N-06**, 1NF violation).
  - `RecipientCount` -> derived aggregate count of `CampaignAudience` rows (**N-06**, 3NF violation).
  - `BaselineSnapshot`, `BaselineMeasure` -> **Intentional BI baseline audit snapshot** frozen when goal is set (`DESIGN_CONTRACT.md:343-346`).
  - `MetricsSnapshotAtDelete` -> **Intentional BI audit snapshot** frozen on deletion (`DESIGN_CONTRACT.md:322`).
  - `BranchId` -> branch-owned root, **lacks SQL FK to `Branches.Id`** (**N-15**).
- **Verdict:** **1NF: FAIL (N-06 `AudienceJson`) | 2NF: Pass (single-column key) | 3NF: FAIL (N-06 `RecipientCount`, N-15 missing `BranchId` FK, N-19 missing Staff FKs; baseline/delete snapshots intentional).**

#### T-22. `CampaignAudience` (`CampaignAudienceMember`)
- **Evidence:** `Campaigns.cs:91-109`; `TenantDbContext.cs:272-290`; `TenantDbContextModelSnapshot.cs:251-330`; `CampaignService.cs:338-349`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):**
  - `(CampaignId, ContactId)` filtered `WHERE [IsDeleted] = 0` (`UX_CampaignAudience_Campaign_Contact` — minimal natural composite candidate key).
  - `(CampaignId, ContactId, Channel)` filtered `WHERE [IsDeleted] = 0` (`UX_CampaignAudience_Campaign_Contact_Channel` — redundant legacy superkey kept only for additive migration history).
- **Non-key columns & dependencies:**
  - `CampaignId` (FK -> `Campaigns.Id`), `ContactId` (FK -> `Contacts.Id`), `ExcludedReason` -> depend on `(CampaignId, ContactId)` / `Id`.
  - `ConsentSmsAtSelection`, `ConsentEmailAtSelection`, `SelectedAtUtc` -> **Intentional selection-time consent audit snapshot** (`DESIGN_CONTRACT.md:319,384-385`).
  - `Channel` -> copied verbatim from `Campaign.Channel` (`CampaignService.cs:342`): **depends only on `CampaignId`**, violating **2NF** against composite candidate key `(CampaignId, ContactId)` and **3NF** transitively via `CampaignId -> Campaign.Channel` (**N-18**).
  - `ConsentSnapshotAtUtc` -> always written to the exact same `now` as `SelectedAtUtc` (`CampaignService.cs:343,348`), a redundant duplicate timestamp column (**N-18**).
  - `BranchId` -> transitively determined by `CampaignId -> Campaign.BranchId`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: FAIL on composite candidate key `(CampaignId, ContactId)` (N-18 `Channel` and N-15 `BranchId` depend only on `CampaignId`) | 3NF: FAIL (N-18 duplicate `Channel` and `ConsentSnapshotAtUtc`; N-15 transitive bare `BranchId`; selection consent flags intentional).**

#### T-23. `CampaignPromotions`
- **Evidence:** `Campaigns.cs:79-84`; `TenantDbContext.cs:259-270`; `TenantDbContextModelSnapshot.cs:332-385`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `(CampaignId, Label)` filtered `WHERE [IsDeleted] = 0` (`UX_CampaignPromotions_Campaign_Label`).
- **Non-key columns & dependencies:** `CampaignId` (FK -> `Campaigns.Id`), `Label` (`nvarchar(60)`) -> normalized replacement for dropped `Campaigns.PromotionsJson` (fixes **N-05**). `BranchId` -> depends only on `CampaignId` (partial dependency on composite candidate key + transitive bare FK, **N-15**).
- **Verdict:** **1NF: Pass | 2NF: FAIL (minor — N-15 `BranchId` depends only on `CampaignId`) | 3NF: FAIL (minor — N-15 transitive bare `BranchId`). Domain columns clean.**

#### T-24. `MessageLogs`
- **Evidence:** `Campaigns.cs:116-133`; `TenantDbContext.cs:292-310`; `TenantDbContextModelSnapshot.cs:1135-1231`; `20261210153514_Phase5MessageLogKindTarget.cs`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** `(CampaignId, ContactId)` filtered `WHERE [CampaignId] IS NOT NULL` (`IX_MessageLogs_CampaignId_ContactId`).
- **Non-key columns & dependencies:**
  - `Kind`, `CampaignId` (nullable FK -> `Campaigns.Id`), `DealId` (nullable FK -> `Deals.Id`) -> exclusive arc bound by SQL CHECK `CK_MessageLogs_KindTarget` (fixed **N-14**!).
  - `ContactId` (FK -> `Contacts.Id`) -> direct target for `Promo`; for `PaymentReminder`, transitively duplicates `DealId -> Deal.ContactId` without a SQL consistency guard (**N-19**).
  - `Channel` -> direct for `PaymentReminder` (always `Sms` today); for `Promo`, transitively duplicates `CampaignId -> Campaign.Channel` (**N-19**).
  - `Address` -> **Intentional immutable delivery snapshot** of exact phone/email exported or sent (`Campaigns.cs:125-126`).
  - `Status`, `Reason`, `QueuedAtUtc`, `SentAtUtc`, `SentVia` -> depend on `Id`.
  - `BranchId` -> transitively determined by parent `Campaign` or `Deal`, no FK (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: FAIL (minor on filtered `(CampaignId, ContactId)` — `Channel` and `BranchId` depend only on `CampaignId` for Promo rows) | 3NF: FAIL (N-15 transitive bare `BranchId`; N-19 residual `Channel`/`ContactId` transitive copies; `Address` intentional snapshot; N-14 CHECK fixed).**

#### T-25. `ServiceCases`
- **Evidence:** `WayPlot.domain/Entities/MainTransaction/ServiceCase.cs:5-38`; `TenantDbContext.cs:312-354`; `TenantDbContextModelSnapshot.cs:1718-1856`; `20261202071749_ArchiveServiceCases.cs`.
- **PK:** `Id` (`Guid`).
- **Candidate keys (unique indexes):** None besides `Id`.
- **Non-key columns & dependencies:**
  - `Kind`, `Status`, `Channel`, `OccurredAtUtc`, `Summary`, `Details`, `RecordedByStaffId` (FK -> `Staffs.Id`), `ArchivedAtUtc`, `ArchiveReason` -> depend on `Id`.
  - `ContactId` (FK -> `Contacts.Id`), `OwnerId` (FK -> `Owners.Id`) -> polymorphic party arc (`CK_ServiceCases_HasParty` requires at least one, allowing both simultaneously; caused by un-unified `Contacts`/`Owners` **N-02** / **N-07**).
  - `LeadId` (FK), `ParcelId` (FK), `DealId` (FK) -> **overlapping transitive dependencies** (`DealId -> LeadId -> (ContactId, ParcelId)` and `ParcelId -> OwnerId`) with no SQL guard preventing contradictory links (**N-07**).
  - `Rating` (`Kind = Feedback` only, guarded by `CK_ServiceCases_Rating`), `SubjectStaffId` (FK), `AssignedToStaffId` (FK), `ResolutionNote`, `ResolvedAtUtc`, `ResolvedByStaffId` (FK) -> subtype-specific sparse columns (**N-07**).
  - `ArchivedByStaffId` -> **missing SQL FK to `Staffs.Id` and missing index** (**N-07**).
  - `BranchId` -> branch-owned root, **lacks SQL FK to `Branches.Id`** (**N-15**).
- **Verdict:** **1NF: Pass | 2NF: Pass (single-column key) | 3NF: FAIL (N-07 overlapping transitive FKs, party arc, sparse subtype fields, missing `ArchivedByStaffId` FK; N-15 missing `BranchId` FK).**

---

## 3. Classification: Violations vs. Intentional Snapshots

### 3.1 Intentional Snapshots, Cross-DB Projections & Pragmatic Caches (14 — KEEP)

Do **not** normalize these away; removing them would break accounting, legal history, consent auditability, or cross-database isolation.

| # | Database & Table(s) | Column(s) | Kind | Business Reason & Documented Evidence |
| --- | --- | --- | --- | --- |
| S-01 | Master `TenantRegistrations` | `BusinessName`, `ContactName`, `Email`, `Phone`, `PlanId`, `PaymentReference` | Intentional Snapshot | Immutable public intake application submitted before any `Tenant`/`Subscription` exists (`WayPlot_CRM_Documentation_v3txt.txt:179-193`; `DESIGN_CONTRACT.md:406-408`). Must not change when the tenant later renames or changes plans. |
| S-02 | Master `Tenants` | `SchemaVersion` | Cross-DB Projection | Mirrors applied tenant migration count from each tenant DB's `__EFMigrationsHistory` (`TenantMigrator.cs:26-35,79`) so Platform Overview stays Master-only without opening tenant DBs (`DESIGN_CONTRACT.md:451-452`). |
| S-03 | Tenant `Staffs` | `Username`, `FullName`, `Role` | Cross-DB Projection | Replicates Master `AspNetUsers`/`AspNetRoles` across physically separate SQL Server databases where cross-DB FKs are impossible (`TenantStaffProvisioner.cs`, `SessionStarter.cs`, `DESIGN_CONTRACT.md:20`). |
| S-04 | Tenant `Parcels` | `AreaSqm` | Authoritative Metadata | Legal/title area entered independently of sketched GeoJSON polygon (`DESIGN_CONTRACT.md:22`: *"the service checks only that it is greater than zero and does not compare it with polygon geometry"*). |
| S-05 | Tenant `ParcelPhotoData`, `DocumentData` | `SizeBytes` | Pragmatic Cache | Avoids reading `varbinary(max)` blobs during metadata list queries (`ParcelPhotoRepository.cs:104`, `DocumentRepository.cs:176`). |
| S-06 | Tenant `Deals` | `Price`, `Discount`, `ReservationFee`, `DownPayment`, `IsInstallment`, `InstallmentCount`, `InstallmentAmount`, `DueDay`, `LatePenaltyPercentPerMonth` | Intentional Snapshot | Contractual sale/lease terms frozen at deal confirmation (`WayPlot_CRM_Documentation_v3txt.txt:41,125`; `DESIGN_CONTRACT.md:75-80,106-148`). Must never mutate when `Parcel.Price` changes later. |
| S-07 | Tenant `Deals` | `AgentStaffId` | Intentional Snapshot | Selling agent frozen at deal closing even if the lead or parcel is later reassigned (`DESIGN_CONTRACT.md:39`: *"history/deals/payouts are preserved"*). |
| S-08 | Tenant `Commissions`, `ReferralBonuses` | `Commissions.Rate`, `Commissions.Amount`, `ReferralBonuses.Amount` | Intentional Snapshot | Calculated payout amounts frozen at deal confirmation (`WayPlot_CRM_Documentation_v3txt.txt:46-52`; `DESIGN_CONTRACT.md:45`). Must not change when tenant rules are later edited. |
| S-09 | Tenant `ReferralBonuses` | `ReferrerName` | Intentional Snapshot | Payout-receipt display name frozen at deal confirmation (`CommissionService.cs:310`), valid once the referrer FK/arc (**N-04**) is fixed. |
| S-10 | Tenant `Campaigns` | `BaselineSnapshot`, `BaselineMeasure` | Intentional Snapshot | 90-day BI baseline sentence and number frozen when the goal is set so post-send campaign results compare against the original baseline (`WayPlot_CRM_Documentation_v3txt.txt:153`; `DESIGN_CONTRACT.md:343-346`; `Campaigns.cs:42-48`). |
| S-11 | Tenant `Campaigns` | `MetricsSnapshotAtDelete` | Intentional Snapshot | BI figures frozen when a campaign is deleted so the dashboard preserves why it stopped (`WayPlot_CRM_Documentation_v3txt.txt:166`; `DESIGN_CONTRACT.md:322`; `Campaigns.cs:49-50`). |
| S-12 | Tenant `CampaignAudience` | `ConsentSmsAtSelection`, `ConsentEmailAtSelection`, `SelectedAtUtc` | Intentional Snapshot | Selection-time consent audit proof (`WayPlot_CRM_Documentation_v3txt.txt:154`; `DESIGN_CONTRACT.md:319,384-385`; `Campaigns.cs:98-103`). *(Distinct from `ConsentSnapshotAtUtc`, which duplicates `SelectedAtUtc` — see **N-18**.)* |
| S-13 | Tenant `MessageLogs` | `Address` | Intentional Snapshot | Exact phone number or email address prepared/delivered at export or send time (`Campaigns.cs:125-126`; `DESIGN_CONTRACT.md:289`). Must remain immutable if the contact later edits their phone/email. |
| S-14 | Tenant `Outbox` | `PayloadJson` | Outbox Envelope | Serialized change event payload for asynchronous cloud backup (`TenantWorkspace.cs:28-37`). |

### 3.2 Targeted Checklist Verdict (Required Specific Checks)
| Check Topic | Verdict | Finding / Snapshot ID(s) |
| --- | --- | --- |
| `Settings.Value` JSON (8 keys) | **VIOLATION (1NF)** on 6 JSON keys (`action-dismissals.v1` and `deals.commission-rules` overrides are high-value relational data); Pass on 2 scalar demo flags | **N-17** |
| Filters, tags, goals stored as text | `AudienceJson` **VIOLATION (1NF)**; `PromotionsJson` **Fixed** (`CampaignPromotions`); `GoalMetric`/`GoalTarget`/`GoalWindowDays` & `Origin*Key` **Pass** | **N-06**, old **N-05** (Fixed) |
| `Parcels`: `Zoning`, `Utilities`, `RoadAccess` | `Utilities` **VIOLATION (1NF multi-valued text)**; `Zoning`/`RoadAccess` Pass strict 1NF/3NF but unstandardized free text | **N-10** |
| Polymorphic referrer columns (`Contacts`, `ReferralBonuses`) | **VIOLATION (3NF + missing Contact FK + no exclusivity CHECK)**; `ReferralBonuses.ReferrerName` is an **Intentional Snapshot** | **N-03**, **N-04**, **S-09** |
| `Deals` vs `Leads` duplicates (`ContactId`, `ParcelId`, `AgentStaffId`) | `ContactId`, `ParcelId`, `IsActive` **VIOLATION (3NF)** (composite FK blocks drift, redundancy remains); `AgentStaffId` **Intentional Snapshot** | **N-01**, **S-07** |
| `Owners` vs `Contacts` | **VIOLATION (3NF split person entity)** — runtime C# merge by phone digits causes drift | **N-02** |
| `Tenants` vs `Subscriptions` (`PlanId`, `ExpiresAtUtc`, `Status`) | **VIOLATION (3NF duplicate facts across two Master tables)** | **M-01** |
| `TenantRegistrations` copies of tenant data | **INTENTIONAL SNAPSHOT** (immutable application record); missing `ReviewedByUserId` FK & filtered unique indexes are integrity gaps | **S-01**, **M-02** |
| Nullable either-or FKs (`Documents`, `ServiceCases`, `MessageLogs`) | `Documents` **VIOLATION** (polymorphic arc + unguarded `Type`-vs-target rule); `ServiceCases` **VIOLATION** (overlapping transitive FKs + party arc); `MessageLogs` `Kind` CHECK **Fixed**, minor residual transitive `Channel`/`ContactId` | **N-11**, **N-07**, old **N-14** (Fixed), **N-19** |
| Stored derived values | **VIOLATION:** `Contacts.PhoneNormalized`, `Documents`/`ParcelPhotos.StoragePath`, `Leads.{CloseRequested, LastActivityAtUtc}`, `Deals.IsActive`, `Campaigns.RecipientCount`; **Intentional:** `SizeBytes`, `Deals.InstallmentAmount`, `Tenants.SchemaVersion`, `Parcels.AreaSqm` | **N-09**, **N-11**, **N-16**, **N-01**, **N-06**, **S-02/S-04/S-05/S-06** |
| `BranchId` on child tables | **VIOLATION (3NF + missing SQL FKs on 23/24 `BaseEntity` tables + parent/child drift on 17 tables)** | **N-15** |
| Snapshot text columns on `Campaigns` & `CampaignAudience` | `BaselineSnapshot`, `BaselineMeasure`, `MetricsSnapshotAtDelete`, `ConsentSmsAtSelection`, `ConsentEmailAtSelection`, `SelectedAtUtc` **INTENTIONAL SNAPSHOTS**; `CampaignAudience.{Channel, ConsentSnapshotAtUtc}` **VIOLATION (2NF/3NF)** | **S-10**, **S-11**, **S-12**, **N-18** |

---

## 4. Complete Many-to-Many (M:N) Relationship Analysis

Every relationship in both databases is evaluated strictly against `WayPlot_CRM_Documentation_v3txt.txt` and `docs/DESIGN_CONTRACT.md`. Junction tables are proposed **only** where an explicit business rule makes the relationship many-to-many.

| # | DB | Relationship | Documented Cardinality & Rule | Current Schema Modeling | Junction Table Verdict |
| --- | --- | --- | --- | --- | --- |
| R-01 | Master | `Plans <-> Tenants` | `1:N` — each tenant runs on one current plan (`WayPlot_CRM_Documentation_v3txt.txt:7,184`). | `Tenants.PlanId` FK (and `Subscriptions.PlanId`). | **Not needed.** |
| R-02 | Master | `Tenants <-> Subscriptions` | `1:N` — one tenant has subscription history over time, max 1 `Active` (`WayPlot_CRM_Documentation_v3txt.txt:176,184`). | `Subscriptions.TenantId` FK + `UX_Subscriptions_OneActivePerTenant`. | **Not needed.** |
| R-03 | Master | `Plans <-> Subscriptions` | `1:N` — each subscription row picks one plan (`WayPlot_CRM_Documentation_v3txt.txt:184`). *(Together with R-02, `Subscriptions` already models temporal Tenant–Plan history.)* | `Subscriptions.PlanId` FK. | **Not needed.** |
| R-04 | Master | `Plans <-> TenantRegistrations` | `1:N` — an applicant picks one plan per registration (`WayPlot_CRM_Documentation_v3txt.txt:179`). | `TenantRegistrations.PlanId` FK. | **Not needed.** |
| R-05 | Master | `TenantRegistrations <-> Tenants` | `0..1 : 0..1` — one approved registration provisions one tenant (`WayPlot_CRM_Documentation_v3txt.txt:182`). | `TenantRegistrations.TenantId` FK *(add filtered unique index)*. | **Not needed.** |
| R-06 | Master | `Tenants <-> AspNetUsers` | `1:N` — each staff login belongs to one tenant (Super Admin: 0) (`WayPlot_CRM_Documentation_v3txt.txt:28`). | `AspNetUsers.TenantId` FK. | **Not needed.** |
| R-07 | Master | `AspNetUsers <-> AspNetRoles` | Business rule is `1:N` (*"Every user has one role"*, `WayPlot_CRM_Documentation_v3txt.txt:28`); Identity schema supports `M:N`. | `AspNetUserRoles` junction (ASP.NET Identity built-in). | **Already modeled by Identity; no new junction needed.** |
| R-08 | Master | `AspNetUsers/Roles <-> Claims/Logins/Tokens` | `1:N` per Identity user/role. | Standard Identity FKs. | **Not needed.** |
| R-09 | Tenant | `Branches <-> Staffs` | `1:N` — each branch has its own agents and manager; no multi-branch agent rule (`WayPlot_CRM_Documentation_v3txt.txt:16,29`). | `Staffs.BranchId` FK. | **Not needed.** |
| R-10 | Tenant | `Owners <-> Parcels` | `1:N` — one owner may list many parcels; each parcel has one owner (landowner or company, `WayPlot_CRM_Documentation_v3txt.txt:23,30`). No co-ownership rule. | `Parcels.OwnerId` FK. | **Not needed.** |
| R-11 | Tenant | `Staffs <-> Parcels` | `1:N` — each parcel has at most one assigned agent (`DESIGN_CONTRACT.md:18,39`). | `Parcels.AssignedStaffId` FK. | **Not needed.** |
| R-12 | Tenant | `Parcels <-> ParcelPhotos` (`1:N`) & `ParcelPhotos <-> ParcelPhotoData` (`1:1`) | `1:N` photos (max 10) per parcel; `1:1` binary blob (`DataCollectionContracts.cs:161`). | `ParcelPhotos.ParcelId` FK; `ParcelPhotoData.ParcelPhotoId` UQ FK. | **Not needed.** |
| R-13 | Tenant | **`Parcels <-> Utilities`** | **`M:N` — A parcel can have multiple utilities (water, electricity, internet, etc.) and each utility applies to many parcels** (`DataCollection.cs:28`; parcel inventory details). | **Not normalized:** packed as comma/free text in `Parcels.Utilities` (1NF violation). | **PROPOSED JUNCTION: `ParcelUtilities(ParcelId, UtilityId)` + `Utilities(Id, Name)` (N-10).** |
| R-14 | Tenant | `Staffs <-> Contacts` | `1:N` — each contact has at most one assigned agent (`DESIGN_CONTRACT.md:39`). | `Contacts.AssignedStaffId` FK. | **Not needed.** |
| R-15 | Tenant | `Referrer <-> Contacts` | `1:N` — one referrer can refer many contacts; each contact has at most one referrer (`WayPlot_CRM_Documentation_v3txt.txt:51`). | Polymorphic columns on `Contacts` (**N-03**). | **Not needed** *(1:1 `ContactReferrals` + `ExternalReferrers`, not M:N)*. |
| R-16 | Tenant | `Contacts/Parcels <-> DuplicateInquiries` | `1:N` — append-only duplicate capture log per contact and optional parcel (`DESIGN_CONTRACT.md:14`). | `DuplicateInquiries.{ContactId, ParcelId}` FKs. | **Not needed.** |
| R-17 | Tenant | **`Contacts <-> Parcels` (Leads)** | **`M:N` — A customer can inquire about multiple parcels (+10 lead-scoring rule) and multiple customers can inquire about the same parcel** (`WayPlot_CRM_Documentation_v3txt.txt:36,80`; `DESIGN_CONTRACT.md:33`). | **Correctly modeled by `Leads`** associative table with pipeline state. | **Already modeled (`Leads`); no new junction needed.** |
| R-18 | Tenant | `Leads <-> Interactions` & `Leads <-> StageHistories` | `1:N` — every call/text/viewing and stage move belongs to one lead (`WayPlot_CRM_Documentation_v3txt.txt:11,16`). | `Interactions.LeadId` FK; `StageHistories.LeadId` FK. | **Not needed.** |
| R-19 | Tenant | `Leads <-> Deals` | `1:N` — a deal originates from one lead; a customer with two lots has two leads and two deals (`WayPlot_CRM_Documentation_v3txt.txt:40`). | `Deals.LeadId` (composite FK to `Leads`). | **Not needed.** |
| R-20 | Tenant | `Deals <-> Payments / Commissions / ReferralBonuses / LandownerPayouts` | `1:N` payments, `1:N` commission splits (Agent/Manager/Company), `1:0..1` referral bonus, `1:N` landowner payouts (`WayPlot_CRM_Documentation_v3txt.txt:41,46,51`; `DESIGN_CONTRACT.md:155`). | Child FKs `DealId` on each table. | **Not needed.** |
| R-21 | Tenant | `Documents <-> Deals / Parcels` & `Documents <-> DocumentData` | `1:N` — *"Each document targets exactly one deal or parcel"* (`DESIGN_CONTRACT.md:164`); `1:1` binary blob. Never shared across multiple deals/parcels. | `Documents.{DealId, ParcelId}` with `CK_Documents_ExactlyOneTarget`; `DocumentData.DocumentId` UQ FK. | **Not needed.** |
| R-22 | Tenant | `ServiceCases <-> Contact / Owner / Lead / Parcel / Deal / Staff` | `1:N` — each case is raised by one party and links to at most one lead, parcel, deal, subject staff, and assignee (`WayPlot_CRM_Documentation_v3txt.txt:106-114`). | Nullable FKs on `ServiceCases` (**N-07**). | **Not needed.** |
| R-23 | Tenant | **`Campaigns <-> Contacts` (Audience)** | **`M:N` — One campaign targets many consenting contacts, and a contact can be selected by many campaigns over time** (`WayPlot_CRM_Documentation_v3txt.txt:154`; `DESIGN_CONTRACT.md:319,379-383`). | **Modeled by `CampaignAudience`** (`UX_CampaignAudience_Campaign_Contact`). *(Clean up `Channel` and duplicate timestamp — **N-18**.)* | **Already modeled (`CampaignAudience`); no new junction needed.** |
| R-24 | Tenant | `Campaigns <-> Contacts` (Delivery log) & `Deals <-> MessageLogs` | `1:N` per campaign (unique `(CampaignId, ContactId)`) and `1:N` reminders per deal (`DESIGN_CONTRACT.md:289-300`). | `MessageLogs` with `CK_MessageLogs_KindTarget` and filtered unique index. | **Not needed.** |
| R-25 | Tenant | `Campaigns <-> CampaignPromotions` | `1:N` — per-campaign promo label strings (`"Free cleaning"`, `"Price discount"`, `Campaigns.cs:16-20`). Doc does not define a shared master catalog of reusable promotion entities with attributes. | `CampaignPromotions(Id, CampaignId, Label)` with `UX_CampaignPromotions_Campaign_Label`. | **Not needed.** |
| R-26 | Tenant | **`Campaigns <-> Parcels` (Audience Filter `ParcelIds`)** | **`M:N` — A campaign's saved audience filter can target multiple parcels (`AudienceJson.ParcelIds`), and any parcel can appear in multiple campaigns' filters** (`WayPlot_CRM_Documentation_v3txt.txt:154`; `DESIGN_CONTRACT.md:327-328`; `CampaignContracts.cs:11`). | **Not normalized:** stored as un-FK'd GUID array in `Campaigns.AudienceJson` (1NF violation). | **PROPOSED JUNCTION: `CampaignFilterParcels(CampaignId, ParcelId)` (N-06).** |
| R-27 | Tenant | **`CommissionRuleVersions <-> Staffs` & `CommissionRuleVersions <-> Parcels`** | **`M:N` — Commission rules keep versioned history and support per-agent and per-parcel overrides** (`WayPlot_CRM_Documentation_v3txt.txt:46,77`; `DESIGN_CONTRACT.md:45`; `CommissionContracts.cs:18-43`), so one rule version overrides many agents/parcels and an agent/parcel appears across many rule versions. | **Not normalized:** stored as un-FK'd JSON array `Overrides[]` inside `Settings['deals.commission-rules']` (1NF violation). | **PROPOSED JUNCTIONS: `CommissionRuleAgentOverrides(RuleVersionId, StaffId, ...)` & `CommissionRuleParcelOverrides(RuleVersionId, ParcelId, ...)` (N-17).** |
| R-28 | Tenant | `Staffs <-> ActionDismissals` | `1:N` — each staff member dismisses many computed reminder signatures (`ActionInbox.cs:338-420`). | **Not normalized:** all staff mixed in one JSON array in `Settings['action-dismissals.v1']` (1NF violation). | **Not M:N** *(proposed `1:N` child table `ActionDismissals`, not a junction — **N-17**)*. |

> **Proposed new M:N junction tables summary (4 tables across 3 business rules):**
> 1. `ParcelUtilities` (`Parcel <-> Utility`)
> 2. `CampaignFilterParcels` (`Campaign <-> Parcel` audience filter)
> 3. `CommissionRuleAgentOverrides` (`CommissionRuleVersion <-> Staff`)
> 4. `CommissionRuleParcelOverrides` (`CommissionRuleVersion <-> Parcel`)

---

## 5. Complete Actionable Findings Table (19 Violations: 2 Master, 17 Tenant)

> **Sync Outbox note (applies to every Tenant finding below):** Every syncable tenant entity inherits `BaseEntity.SyncStatus` and `Version`, and `TenantDbContext.Stamp()` (`TenantDbContext.cs:389-427`) stamps `SyncStatus = Pending` on every insert, update, or soft delete. The `Outbox` table stores `(TableName, RecordId, Operation, PayloadJson)` to mirror tenant table rows to cloud backup. **No runtime outbox writer/consumer exists in code yet** (verified by full solution search); therefore, schema refactors carry zero live-queue migration risk today, **but** any new tenant table must inherit `BaseEntity` (or be explicitly excluded if local-only) and any dropped/moved column must be reflected once the sync serializer is built. Master tables are **not** synced by the tenant outbox.

| ID | Severity | Table(s) | Evidence (File & Line) | Proposed Fix | Migration Risk | Sync Impact | History-Preserving Backfill Plan |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **M-01** | **High** | Master: `Tenants`, `Subscriptions` | `MasterEntities.cs:18-25,33-37`; `PlatformAdminService.cs:426,495-496,533-537,563-568,649-650`; `WorkspaceReadOnlyCheck.cs:32-37` | Make `Subscriptions` the single source of truth for active `PlanId`, `ExpiresAtUtc`, and subscription `Active`/`Suspended`/`Expired` state. Drop `Tenants.PlanId` and `Tenants.ExpiresAtUtc`; restrict `Tenants.Status` to workspace provisioning (`Provisioning`, `Ready`, `Failed`) or compute effective status from `(Tenant.ProvisioningState, current Subscription)`. | **Medium–High** (updates `AuthController`, `WorkspaceReadOnlyCheck`, `PlatformAdminService`, `MasterSeeder`, `TenantMigrator`, tests) | **None** (Master DB is outside tenant outbox) | 1) Audit drift (`Tenant.PlanId != active Sub.PlanId` or `Tenant.ExpiresAtUtc != active Sub.ExpiresAtUtc`). 2) For any legacy tenant with no `Subscription` row, insert a backfill `Subscription` from `Tenants.{PlanId, CreatedAtUtc, ExpiresAtUtc, Status}` before dropping the duplicate columns; never delete historical `Replaced` rows. |
| **M-02** | **Medium** | Master: `AspNetUsers`, `TenantRegistrations` | `AppUser.cs:9`; `MasterEntities.cs:59,62`; `MasterDbContextModelSnapshot.cs:325,341-348,361`; `DESIGN_CONTRACT.md:20` | Drop unused `AspNetUsers.BranchId`. On `TenantRegistrations`: add `FK_TenantRegistrations_AspNetUsers_ReviewedByUserId` (`Restrict`), add filtered unique index `UX_TenantRegistrations_PendingEmail` (`Email WHERE [Status] = N'Pending'`), and filtered unique index `UX_TenantRegistrations_TenantId` (`TenantId WHERE [TenantId] IS NOT NULL`). | **Low** | **None** (Master DB) | 1) Preflight-check for non-null `AspNetUsers.BranchId`, orphan `ReviewedByUserId`, duplicate `Pending` emails, or duplicate `TenantId`; stop and report (do not delete) if any exist. 2) Lowercase-trim `TenantRegistrations.Email` on pending rows if needed; add FK and indexes. |
| **N-01** | **High** | Tenant: `Deals`, `Leads` | `DealsPayments.cs:7-12,25`; `TenantDbContext.cs:163-171`; `TenantDbContextModelSnapshot.cs:583,612,625-629,687-695` | Drop `Deals.ContactId` (join via `Lead.ContactId`). To drop `Deals.ParcelId` and derived `Deals.IsActive` without losing the DB-level one-active-deal-per-parcel guard, add `ActiveParcelDeals(ParcelId PK/FK -> Parcels, DealId UQ FK -> Deals)` populated while `Deal.Status IN ('Current','Overdue')` and removed when a deal finishes/terminates. | **High** (heavily queried across `DealService`, `DealRepository`, `ContactService`, `ServiceCaseService`, `BusinessIntelligenceQueries`, tests) | **High** — `ActiveParcelDeals` must participate in sync transactions atomically with `Deals` (or be derived/rebuilt on cloud replay) so concurrent offline closings trigger conflict detection. | 1) Verify `Deals.(LeadId,ContactId,ParcelId)` matches `Leads` (already enforced by composite FK). 2) Create `ActiveParcelDeals` and backfill from `Deals WHERE IsActive = 1 AND IsDeleted = 0`. 3) Switch all reads/writes to `Lead` + `ActiveParcelDeals`, then drop `Deals.{ContactId, ParcelId, IsActive}` in a follow-up migration. Zero historical deal rows deleted. |
| **N-02** | **High** | Tenant: `Owners`, `Contacts` | `DataCollection.cs:5-11,54-60`; `ContactService.cs:337-379` | Introduce `Parties(Id, FullName, Phone, PhoneNormalized, Email)` supertype (filtered unique `PhoneNormalized` & `Email`), linked 1:1 via unique `PartyId` FK from `Contacts` and `Owners`. Remove duplicate identity columns from `Contacts` and `Owners`. | **High** (touches `ContactService`, `ParcelService`, `ServiceCaseService`, `LandownerPayoutService`, `TenantSeeder`, API DTOs) | **High** — adds `Parties` as a new syncable `BaseEntity` table; offline clients must upsert `Parties` before child `Contacts`/`Owners` rows to satisfy FK order. | 1) Create `Parties` and nullable `PartyId` on `Contacts` and `Owners`. 2) Insert one `Party` per `Contact` (preserving `Id` or mapping). 3) Match `Owners` to `Parties` only on exact normalized phone/email where unambiguous; for every unmatched or ambiguous owner, insert a distinct `Party` row and log a review list rather than merging destructively. 4) Make `PartyId` NOT NULL + UNIQUE, then drop duplicated columns. |
| **N-03** | **Medium** | Tenant: `Contacts` | `DataCollection.cs:66-69`; `TenantDbContext.cs:138`; `TenantDbContextModelSnapshot.cs:507-518` | Add `ExternalReferrers(Id, FullName, Phone, PhoneNormalized)` (or link via `Parties` if N-02 lands) and `ContactReferrals(ContactId PK/FK -> Contacts, ReferrerKind, ReferrerContactId FK -> Contacts, ReferrerStaffId FK -> Staffs, ExternalReferrerId FK -> ExternalReferrers)` with SQL CHECK enforcing exact 1-of-3 match with `ReferrerKind` and `ContactId <> ReferrerContactId`. | **Medium** | **Medium** — `ExternalReferrers` and `ContactReferrals` inherit `BaseEntity` and sync in parent-before-child order with `Contacts`. | 1) Preflight orphan `Contacts.ReferrerContactId` values. 2) Deduplicate `(ReferrerName, ReferrerPhone)` into `ExternalReferrers` (preserving original rows for audit). 3) Backfill `ContactReferrals` from every `Contact` having any referrer field populated. 4) Drop the 4 columns from `Contacts` after cutover. |
| **N-04** | **Medium** | Tenant: `ReferralBonuses` | `DealsPayments.cs:68-70`; `TenantDbContext.cs:192-193`; `TenantDbContextModelSnapshot.cs:1677-1686`; `CommissionService.cs:305-315` | Add `FK_ReferralBonuses_Contacts_ReferrerContactId` (`Restrict`), add `ExternalReferrerId` (FK -> `ExternalReferrers` per N-03) + `ReferrerKind` + exclusivity CHECK; add filtered unique index on `DealId WHERE [IsDeleted] = 0`. Keep `ReferrerName` explicitly documented as **S-09** payout-receipt snapshot. | **Medium** (coordinated with N-03) | **Low–Medium** — additive columns/FKs on `ReferralBonuses`; sync order requires `ExternalReferrers` before `ReferralBonuses`. | 1) Preflight orphan `ReferrerContactId`. 2) Backfill `ReferrerKind` and `ExternalReferrerId` by matching `Deal -> Lead -> Contact -> ContactReferrals` (or creating an `ExternalReferrers` row from `ReferrerName` when neither FK is set). Keep all existing `ReferralBonuses` and `ReferrerName` values intact. |
| **N-06** | **Medium** | Tenant: `Campaigns` | `Campaigns.cs:28,69`; `CampaignContracts.cs:9-19`; `CampaignService.cs:438,445` | Replace `Campaigns.AudienceJson` with normalized `CampaignFilterSource` (`nvarchar(30) NULL` on `Campaigns`), **M:N junction** `CampaignFilterParcels(Id, CampaignId FK, ParcelId FK)` (UQ `(CampaignId, ParcelId)` where `IsDeleted = 0`), and child `CampaignFilterTemperatures(Id, CampaignId FK, Temperature)` (UQ `(CampaignId, Temperature)` where `IsDeleted = 0`). Drop derived `Campaigns.RecipientCount` (compute from `CampaignAudience` active count). | **Medium** (updates `CampaignService`, `CampaignRepositories`, `BiCalculator`, tests) | **Medium** — 2 new `BaseEntity` child tables synced alongside `Campaigns` (same pattern as `CampaignPromotions` / `CampaignAudience`). | 1) Create the 2 child tables + `CampaignFilterSource`. 2) Parse existing `Campaigns.AudienceJson` via SQL `OPENJSON` (skipping missing/deleted `ParcelId`s into an audit log rather than deleting campaigns) to backfill `CampaignFilterParcels`, `CampaignFilterTemperatures`, and `CampaignFilterSource`. 3) Reconcile `RecipientCount` vs `COUNT(CampaignAudience)`. 4) Drop `AudienceJson` and `RecipientCount` after code cutover. |
| **N-07** | **Medium–High** | Tenant: `ServiceCases` | `ServiceCase.cs:9-37`; `TenantDbContext.cs:312-354`; `20261202071749_ArchiveServiceCases.cs:27` | Immediate low-risk win: add `FK_ServiceCases_Staffs_ArchivedByStaffId` (`Restrict`) + index, and SQL CHECK tying `SubjectStaffId`/`AssignedToStaffId` to `Kind = N'Complaint'`. Deeper normalization: unify `ContactId`/`OwnerId` to `PartyId` (if N-02 lands), and either retain only the most specific anchor (`DealId` OR `LeadId` OR `ParcelId` + `PartyId`) or guard consistency via composite FKs / subtype tables (`ServiceCaseComplaints`, `ServiceCaseFeedback`). | **Low** (FK + CHECK) / **Medium–High** (anchor/subtype refactor) | **Low** (FK/CHECK) / **Medium** (subtype tables inherit `BaseEntity`) | 1) Preflight orphan `ArchivedByStaffId`, non-Complaint rows carrying `SubjectStaffId`/`AssignedToStaffId`, and contradictory `(DealId, LeadId, ParcelId, ContactId, OwnerId)` links; report and repair without deleting cases. 2) Add FK + CHECKs first; if splitting subtypes later, copy Complaint/Feedback columns into child tables before dropping nullable columns. |
| **N-08** | **Medium** | Tenant: `LandownerPayouts` | `DealsPayments.cs:98-101`; `TenantDbContext.cs:217-221`; `LandownerPayoutService.cs:29,44`; `DESIGN_CONTRACT.md:153` | Drop `LandownerPayouts.OwnerId` and resolve owner through `Deal -> Parcel -> Owner` (matching what `LandownerPayoutService.ListPayoutsForDealAsync` already does on lines 29 & 44), **unless** product adds parcel ownership transfer later — in which case keep it explicitly as `PaidToOwnerId` snapshot with a composite/trigger guard at insert. | **Medium** (updates `LandownerPayoutService`, `BusinessIntelligenceQueries`, tests) | **Low** — shrinks `LandownerPayouts` payload by 1 column; no new table. | 1) Audit `SELECT lp.Id FROM LandownerPayouts lp JOIN Deals d ON d.Id = lp.DealId JOIN Parcels p ON p.Id = d.ParcelId WHERE lp.OwnerId <> p.OwnerId`. 2) If zero mismatches, drop `OwnerId` (keeping all payout rows and references). If any mismatch exists, resolve before dropping or reclassify as explicit historical payee snapshot. |
| **N-09** | **Low–Medium** | Tenant: `Contacts` | `DataCollection.cs:57-59`; `TenantDbContext.cs:127-132`; `TenantDbContextModelSnapshot.cs:500-505` | Store canonical `PhoneNormalized` only (format for display in UI/DTOs), or replace `PhoneNormalized` with a SQL `PERSISTED` computed column derived from `Phone` and index that computed column. | **Low–Medium** (updates `ContactService`, `ContactRepository`, `ContactDialog`, tests) | **Low** — eliminates redundant column from `Contacts` sync payload. | 1) Verify every non-null `Phone` has matching `PhoneNormalized` via `PhoneNormalizer` rules. 2) For any row where `Phone` is non-null and `PhoneNormalized` is null (non-PH format), preserve raw text before switching or keep `Phone` only if international formats are required. |
| **N-10** | **Low–Medium** | Tenant: `Parcels` | `DataCollection.cs:18,23-29`; `TenantDbContextModelSnapshot.cs:1355-1370,1383-1385,1413-1423` | Add lookup `Utilities(Id, Name UQ)` + **M:N junction** `ParcelUtilities(Id, ParcelId FK, UtilityId FK)` (UQ `(ParcelId, UtilityId)` where `IsDeleted = 0`) to eliminate 1NF multi-valued `Parcels.Utilities`. Optionally add lookup tables `ZoningTypes(Id, Name)` and `RoadAccessTypes(Id, Name)` if standardized reporting is desired, and make `Latitude`/`Longitude` mutually exclusive with polygon `GeoJson` (or documented as computed centroid). | **Low–Medium** (updates `ParcelService`, `ParcelDialog`, `ParcelDto`, `TenantSeeder`) | **Low–Medium** — `Utilities` and `ParcelUtilities` inherit `BaseEntity`; seed/sync `Utilities` before `ParcelUtilities`. | 1) Tokenize existing `Parcels.Utilities` strings (split on `,`, `;`, `/`, `and`), trim/deduplicate into `Utilities`, and insert rows into `ParcelUtilities`. 2) Keep raw `Parcels.Utilities` through one transition release (or archive unparseable tokens into `Description` only with operator approval) before dropping the column. |
| **N-11** | **Low** (`StoragePath` & CHECK) / **Medium** (table split) | Tenant: `Documents`, `ParcelPhotos` | `DataCollection.cs:41-42`; `DealsPayments.cs:78-84`; `TenantDbContext.cs:195-206`; `DocumentContracts.cs:201-206` | Drop `StoragePath` on both `Documents` and `ParcelPhotos` (always `"db:" + Id`; re-add nullable external-blob locator only if object storage is adopted). Add SQL CHECK `CK_Documents_TypeMatchesTarget` binding `DealId IS NOT NULL` to Deal `DocumentType` values and `ParcelId IS NOT NULL` to Parcel `DocumentType` values. *(Optional: split into `DealDocuments` and `ParcelDocuments` if eliminating all polymorphic arcs.)* | **Low** (`StoragePath` + CHECK) / **Medium** (table split) | **Low** — removes redundant derived column from sync payload (`Documents` / `ParcelPhotos` binary sync rules unchanged; note `ParcelPhotos` is online-only per doc line 196). | 1) Preflight `StoragePath <> CONCAT('db:', LOWER(CONVERT(varchar(36), Id)))` and preflight `Documents.Type` against `DealId`/`ParcelId`. 2) If clean, add `CK_Documents_TypeMatchesTarget` and drop `StoragePath`. No document or photo rows deleted. |
| **N-12** | **Low–Medium** | Tenant: `Commissions` | `DealsPayments.cs:56-57`; `TenantDbContextModelSnapshot.cs:421-426`; `CommissionService.cs:284-293` | Add `RecipientKind` (`Staff`/`Company`, text enum) with SQL CHECK `([RecipientKind] = N'Company' AND [RecipientStaffId] IS NULL) OR ([RecipientKind] = N'Staff' AND [RecipientStaffId] IS NOT NULL)`. Drop `RecipientRole` (derive from `Staff.Role`) OR rename explicitly to `RecipientRoleSnapshot` once staff role changes exist. | **Low–Medium** (updates `CommissionService`, `CommissionRepository`, tests) | **Low** — additive column + CHECK on `Commissions`; existing payout rows preserved. | 1) Add nullable `RecipientKind`. 2) Backfill `CASE WHEN RecipientStaffId IS NULL THEN N'Company' ELSE N'Staff' END`. 3) Make NOT NULL and add CHECK constraint. Keep all historical commission rows intact. |
| **N-13** | **Low–Medium** | Tenant: `Interactions` | `MainTransaction.cs:31-35`; `TenantDbContextModelSnapshot.cs:915-917,948-952`; `DESIGN_CONTRACT.md:60` | Either keep explicitly documented as frozen read-only legacy columns (zero risk), OR migrate legacy `Type IN ('Complaint','Feedback')` rows into `ServiceCases` (preserving `OccurredAtUtc`, `Rating`, `ResolvedAtUtc`, `Note`) and drop the 3 sparse columns + add CHECK forbidding new Complaint/Feedback rows in `Interactions`. | **Medium** (touches `BiCalculator` / `LeadService` timeline readers of legacy rows) | **Medium** — migrating legacy rows creates new `ServiceCases` rows marked `Pending` sync while leaving original `Interactions` rows (or soft-deleting/converting them). | 1) Copy every `Interactions` row with `Type IN ('Complaint','Feedback')` into `ServiceCases` with deterministic idempotent key/audit note, linking `Lead -> Contact` and `LeadId`. 2) Verify counts match before dropping columns; never hard-delete legacy interaction records. |
| **N-15** | **Medium–High** | Tenant: 23 of 24 `BaseEntity` tables (especially 17 child/non-branch tables) | `BaseEntity.cs:11`; `TenantDbContext.cs:84-95,407`; `TenantDbContextModelSnapshot.cs` (`Staffs` is the only table with `FK_Staffs_Branches_BranchId`) | 1) Split `BaseEntity` into `SyncEntity` (no `BranchId`) and `BranchScopedEntity : SyncEntity` (`BranchId` with SQL FK -> `Branches.Id` + index). 2) Keep `BranchId` + FK ONLY on branch-owned roots (`Staffs`, `Parcels`, `Contacts`, `Leads`, `Deals`, `Campaigns`, `ServiceCases`). 3) Remove `BranchId` from `Branches`, `Settings`, `Owners`, and all 14 child tables (`ParcelPhotos`, `ParcelPhotoData`, `DuplicateInquiries`, `Interactions`, `StageHistories`, `Payments`, `Commissions`, `ReferralBonuses`, `Documents`, `DocumentData`, `LandownerPayouts`, `CampaignPromotions`, `CampaignAudience`, `MessageLogs`) — resolve branch via parent joins. | **Medium–High** (touches `BaseEntity`, `TenantDbContext.Stamp()`, `CommissionRepository`, `ReferralBonusRepository`, `BusinessIntelligenceQueries`, tests) | **Medium** — simplifies outbox payloads for 17 tables and eliminates silent `BranchId = NULL` drift when a Tenant Admin inserts a child row on a branch deal. | 1) Preflight orphan `BranchId` values on all 7 root tables (`LEFT JOIN Branches`). 2) Add `FK_*_Branches_BranchId` on the 7 root tables. 3) Update child queries (`CommissionRepository`, `ReferralBonusRepository`, BI) to join `Deal.BranchId`. 4) Drop `BranchId` from the 17 non-root tables. Zero business history lost. |
| **N-16** | **Low–Medium** | Tenant: `Leads` | `MainTransaction.cs:13,17`; `TenantDbContextModelSnapshot.cs:1068-1069,1085-1086` | Derive `CloseRequested` from unconfirmed active `Deals` (or keep only if backed by a single service invariant). Keep `LastActivityAtUtc` explicitly documented as a maintained operational sort/reminder index cache (or materialize via indexed view/trigger). | **Low–Medium** (`LeadService`, `DealService`, `ActionInboxService`, `LeadRepository`) | **Low** — dropping `CloseRequested` removes one drift-prone flag from `Leads` sync conflict surface. | 1) Audit `Leads.CloseRequested` against `EXISTS (SELECT 1 FROM Deals WHERE LeadId = Leads.Id AND ConfirmedAtUtc IS NULL AND IsActive = 1 AND IsDeleted = 0)`. 2) Switch readers to `Deals` subquery/join, then drop `CloseRequested`. No lead rows deleted. |
| **N-17** | **High** (`action-dismissals.v1`, `deals.commission-rules`) / **Low–Medium** (other JSON settings) | Tenant: `Settings` | `TenantWorkspace.cs:22-26`; `ActionInbox.cs:245,340-420`; `CommissionService.cs:24`; `CommissionContracts.cs:18-47`; `PipelineStageContracts.cs:8-16,198`; `LeadScoring.cs:198`; `CompanyProfileService.cs:22` | 1) **High priority:** Move `action-dismissals.v1` out of `Settings` into a dedicated `1:N` table `ActionDismissals(Id, StaffId FK -> Staffs, ReminderSignature, DismissedAtUtc)` with UQ `(StaffId, ReminderSignature)` where `IsDeleted = 0` (fixes 1NF, adds `StaffId` FK, removes single-row contention & silent 2000-row eviction). 2) **High priority:** Extract `deals.commission-rules` into `CommissionRuleVersions` + **M:N junctions** `CommissionRuleAgentOverrides(RuleVersionId, StaffId, ...)` and `CommissionRuleParcelOverrides(RuleVersionId, ParcelId, ...)` with real SQL FKs. 3) **Optional/Medium:** Extract `PipelineStages` into `PipelineStageVersions` + `PipelineStageVersionItems`; keep small scalar/single-object tenant prefs (`CompanyProfile`, `action-reminder-rules.v1`, `lead-scoring-rules.v1`) in typed single-row tables or documented low-cardinality settings. | **Medium** (per setting migrated: `ActionInboxService`, `CommissionService`, `PipelineConfigService`, tests) | **High positive impact** — extracting `ActionDismissals` stops every staff member's reminder click from causing `Settings` row sync conflicts with every other staff member's offline dismissals! | 1) Create new tables. 2) Backfill rows from existing `Settings.Value` JSON using `OPENJSON` (preserving version history, timestamps, `ChangedBy`, and skipping/logging any orphaned override `TargetId`s without deleting history). 3) Keep old `Settings` rows read-only for rollback window, then soft-delete (`IsDeleted = 1`) after cutover. |
| **N-18** | **Low–Medium** | Tenant: `CampaignAudience` | `Campaigns.cs:97-103`; `TenantDbContext.cs:279-287`; `CampaignService.cs:342-348`; `20261211034814_CampaignRedesign.cs:99-125` | Drop `CampaignAudience.Channel` (join `Campaign.Channel`), drop duplicate `CampaignAudience.ConsentSnapshotAtUtc` (keep `SelectedAtUtc`), and drop superseded index `UX_CampaignAudience_Campaign_Contact_Channel` (keep `UX_CampaignAudience_Campaign_Contact`). Keep intentional consent snapshot columns `ConsentSmsAtSelection`, `ConsentEmailAtSelection`, `SelectedAtUtc` (**S-12**). | **Low** (updates `CampaignAudienceMember`, `CampaignService`, `CampaignRepositories`, `CampaignTests`) | **Low** — shrinks `CampaignAudience` sync payload; keeps `(CampaignId, ContactId)` uniqueness intact. | 1) Verify `UPDATE CampaignAudience SET SelectedAtUtc = ConsentSnapshotAtUtc WHERE SelectedAtUtc < '2000-01-01'` already ran (idempotent guard) and check `CampaignAudience.Channel = Campaign.Channel`. 2) Drop redundant index and 2 columns. Zero audience history deleted. |
| **N-19** | **Low–Medium** | Tenant: `Campaigns`, `MessageLogs`, `Outbox` | `Campaigns.cs:62,64,71,121,124`; `TenantDbContext.cs:255-256,297-310,356-360`; `TenantWorkspace.cs:33` | 1) Add SQL FKs (`Restrict`) + indexes to `Staffs.Id` on `Campaigns.SubmittedByStaffId`, `ReviewedByStaffId`, `MarkedSentByStaffId`. 2) Add unique index `UX_Outbox_ChangeId` on `Outbox.ChangeId`. 3) On `MessageLogs`, drop `Channel` on Promo rows (or enforce agreement with `Campaign.Channel`) and ensure `PaymentReminder` `ContactId` agrees with `Deal.ContactId` (or derive `ContactId` for reminders via `Deal -> Lead -> Contact`). | **Low** (FKs + `Outbox` unique index) / **Low–Medium** (`MessageLogs` column cleanup) | **Low** — `UX_Outbox_ChangeId` directly protects idempotent outbox sync retries! | 1) Preflight orphan staff IDs on `Campaigns`, duplicate `Outbox.ChangeId`, and any `MessageLogs` where `Promo` `Channel <> Campaign.Channel` or `PaymentReminder` `ContactId <> Deal.ContactId`. 2) Add FKs and `UX_Outbox_ChangeId` without deleting any rows. |

---

## 6. Comparison Against Previous Audit (`2026-12-10` — `N-01` to `N-17`)

| Old ID | Prior Summary (23 Tenant Tables) | Status Today (Post-SA1 & Post-TREE1) | Concrete Evidence |
| --- | --- | --- | --- |
| **N-01** | `Deals.ContactId`, `ParcelId` transitive on `LeadId` | **Open** | Columns remain on `Deals` (`DealsPayments.cs:9-11`); composite FK `FK_Deals_Leads_LeadId_ContactId_ParcelId` still blocks drift. |
| **N-02** | `Owners` vs `Contacts` duplicate person entity | **Open** | Still separate tables; `ContactService.ListPeopleAsync` (`ContactService.cs:337-379`) still merges by phone digits in memory. |
| **N-03** | `Contacts` polymorphic referrer arc & embedded outsider | **Open** | Unchanged (`DataCollection.cs:66-69`); still no FK on `ReferrerContactId` and no exclusivity CHECK. |
| **N-04** | `ReferralBonuses` polymorphic referrer arc & missing Contact FK | **Open** | Unchanged (`DealsPayments.cs:68-70`); `ReferrerName` clarified as intentional snapshot **S-09**. |
| **N-05** | `Campaigns.PromotionsJson` 1NF JSON array | **Fixed** | `20261210151558_Phase4cCampaignPromotions.cs` created `CampaignPromotions`, backfilled via `OPENJSON`, and dropped `PromotionsJson`. |
| **N-06** | `Campaigns.AudienceJson`, missing M:N audience table, derived `RecipientCount` | **Partly fixed** | `20261210144257_Phase4CampaignDeletion.cs` & `20261211034814_CampaignRedesign.cs` added `CampaignAudience` junction with `UX_CampaignAudience_Campaign_Contact` and single-writer save. **Still open:** `AudienceJson` 1NF filter arrays, derived `RecipientCount`, and new `CampaignAudience` redundancies (**N-18**). |
| **N-07** | `ServiceCases` overlapping FKs, party arc, sparse subtype cols, missing `ArchivedByStaffId` FK | **Open** | Unchanged since `20261202071749_ArchiveServiceCases.cs`. |
| **N-08** | `LandownerPayouts.OwnerId` transitive on `DealId` | **Open** | Unchanged (`DealsPayments.cs:100`); service reads owner via `deal.Parcel.Owner` (`LandownerPayoutService.cs:29,44`). |
| **N-09** | `Contacts.Phone` vs `PhoneNormalized` | **Open** | Unchanged (`DataCollection.cs:57-59`). |
| **N-10** | `Parcels.Utilities` list, `Zoning`/`RoadAccess` free text, geometry | **Open** | Unchanged (`DataCollection.cs:18-29`); `AreaSqm` now confirmed intentional metadata (**S-04**, `DESIGN_CONTRACT.md:22`). |
| **N-11** | `Documents`/`ParcelPhotos.StoragePath` + `Documents` polymorphic arc | **Open** | Unchanged (`DataCollection.cs:42`, `DealsPayments.cs:78-84`); added note that `Documents.Type` vs target kind lacks SQL CHECK. |
| **N-12** | `Commissions.RecipientRole` transitive + `"Company"` sentinel | **Open** | Unchanged (`DealsPayments.cs:56-57`, `CommissionService.cs:284-293`). |
| **N-13** | `Interactions` legacy `Rating`/`ComplaintStatus`/`ResolvedAtUtc` | **Open** | Frozen read-only per `DESIGN_CONTRACT.md:60`; still present on `Interactions`. |
| **N-14** | `MessageLogs` missing `Kind` vs `CampaignId`/`DealId` CHECK | **Fixed** | `20261210153514_Phase5MessageLogKindTarget.cs` added `CK_MessageLogs_KindTarget` (`TenantDbContext.cs:297-300`). Residual transitive `Channel`/`ContactId` noted in **N-19**. |
| **N-15** | `BaseEntity.BranchId` on child/non-branch tables without FKs | **Open (expanded)** | Grew from 22 to 24 `BaseEntity` tables (now includes `CampaignAudience`, `CampaignPromotions`); still only `Staffs.BranchId` has a SQL FK. |
| **N-16** | `Leads.CloseRequested`, `LastActivityAtUtc` derived state | **Open** | Unchanged (`MainTransaction.cs:13,17`). |
| **N-17** | `Settings.Value` structured JSON configs | **Open (expanded)** | Confirmed 6 JSON keys (newly highlighting operational `action-dismissals.v1` array across all staff and un-FK'd `Overrides[]` GUIDs in `deals.commission-rules`) plus 2 scalar demo flags. |
| *(New)* **M-01, M-02** | Master DB (`Tenants`/`Subscriptions`, `TenantRegistrations`, `AspNetUsers`) | **New** | Previous audit covered Tenant DB only (23 tables); SA1 added `TenantRegistrations` and `Subscriptions.SuspendedReason` / `UX_Subscriptions_OneActivePerTenant`. |
| *(New)* **N-18, N-19** | `CampaignAudience` redundancies; missing Staff FKs & `Outbox.ChangeId` UQ | **New** | `N-18` introduced by `Phase4CampaignDeletion` + `CampaignRedesign`; `N-19` promotes earlier inline integrity notes into tracked findings. |

**Old-finding tally (17 prior findings):** **2 Fixed** (`N-05`, `N-14`), **1 Partly Fixed** (`N-06`), **14 Open** (`N-01`–`N-04`, `N-07`–`N-13`, `N-15`–`N-17`), **0 No Longer Applicable**.

---

## 7. Normalized Target Model (Before vs. After)

### Table Counts Before vs. After
| Database | Before (Current) | After (Normalized Target) | Delta |
| --- | ---: | ---: | ---: |
| **Master (`MasterDbContext`)** | **11** (4 domain + 7 Identity) | **11** (4 domain + 7 Identity) | **0** *(column & constraint cleanup only)* |
| **Tenant (`TenantDbContext`)** | **25** | **39** | **+14** *(4 M:N junctions + 10 normalized entity/version/child tables)* |
| **Total Modeled Tables** | **36** | **50** | **+14** |

### Master Database Table List
- **Before (11):** `Plans`, `Tenants`, `Subscriptions`, `TenantRegistrations`, `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`.
- **After (11 — same tables, normalized columns & constraints):**
  - `Plans` *(unchanged)*
  - `Tenants` *(drop duplicate `PlanId`, `ExpiresAtUtc`; scope `Status` to provisioning lifecycle)*
  - `Subscriptions` *(single source of truth for active `PlanId`, `ExpiresAtUtc`, `Active`/`Suspended`/`Expired`/`Replaced`)*
  - `TenantRegistrations` *(keep immutable intake snapshot; add `ReviewedByUserId` FK -> `AspNetUsers`, `UX_TenantRegistrations_PendingEmail`, `UX_TenantRegistrations_TenantId`)*
  - `AspNetUsers` *(drop dead `BranchId`)* + 6 unchanged Identity tables.

### Tenant Database Table List
- **Before (25):** `Branches`, `Staffs`, `Settings`, `Outbox`, `Owners`, `Parcels`, `ParcelPhotos`, `ParcelPhotoData`, `Contacts`, `DuplicateInquiries`, `Leads`, `Interactions`, `StageHistories`, `Deals`, `Payments`, `Commissions`, `ReferralBonuses`, `Documents`, `DocumentData`, `LandownerPayouts`, `Campaigns`, `CampaignAudience`, `CampaignPromotions`, `MessageLogs`, `ServiceCases`.
- **After (39 — 25 cleaned existing tables + 14 new normalized tables):**
  - **Existing 25 (cleaned):**
    - `Branches` *(drop self `BranchId`)*
    - `Staffs` *(keeps `BranchId` FK)*
    - `Settings` *(scalar/simple settings only; operational dismissals & versioned relational rules extracted)*
    - `Outbox` *(add `UX_Outbox_ChangeId`)*
    - `Owners` *(1:1 `PartyId` UQ FK -> `Parties`; drop `Name`/`Phone`/`Email`/`BranchId`)*
    - `Parcels` *(add `BranchId` FK; drop 1NF `Utilities` string)*
    - `ParcelPhotos` *(drop `StoragePath`, `BranchId`)*
    - `ParcelPhotoData` *(drop `BranchId`; keep `SizeBytes` cache)*
    - `Contacts` *(1:1 `PartyId` UQ FK -> `Parties`; add `BranchId` FK; drop `FullName`/`Phone`/`PhoneNormalized`/`Email` & 4 referrer columns)*
    - `DuplicateInquiries` *(drop `BranchId`)*
    - `Leads` *(add `BranchId` FK; drop derived `CloseRequested`)*
    - `Interactions` *(drop `BranchId`; legacy Complaint/Feedback columns either frozen or migrated & dropped)*
    - `StageHistories` *(drop `BranchId`)*
    - `Deals` *(add `BranchId` FK; drop transitive `ContactId`/`ParcelId` and derived `IsActive`; keep contractual snapshots & `AgentStaffId`)*
    - `Payments` *(drop `BranchId`)*
    - `Commissions` *(add `RecipientKind` + CHECK; drop `BranchId` and transitive `RecipientRole` or rename to snapshot)*
    - `ReferralBonuses` *(add `ReferrerKind`, `ReferrerContactId` FK, `ExternalReferrerId` FK, CHECK, `DealId` UQ; drop `BranchId`; keep `ReferrerName` & `Amount` snapshots)*
    - `Documents` *(drop `StoragePath`, `BranchId`; add `CK_Documents_TypeMatchesTarget`)*
    - `DocumentData` *(drop `BranchId`; keep `SizeBytes` cache)*
    - `LandownerPayouts` *(drop transitive `OwnerId`, `BranchId`)*
    - `Campaigns` *(add `BranchId` FK + 3 missing Staff FKs + `CampaignFilterSource`; drop `AudienceJson` & `RecipientCount`; keep BI baseline/delete snapshots)*
    - `CampaignAudience` *(drop `Channel`, `ConsentSnapshotAtUtc`, `BranchId`, legacy index; keep `ConsentSmsAtSelection`, `ConsentEmailAtSelection`, `SelectedAtUtc`)*
    - `CampaignPromotions` *(drop `BranchId`)*
    - `MessageLogs` *(drop `BranchId`; drop/guard transitive `Channel`/`ContactId`; keep `Address` snapshot & `CK_MessageLogs_KindTarget`)*
    - `ServiceCases` *(add `BranchId` FK, `ArchivedByStaffId` FK, Complaint CHECK; replace `ContactId`/`OwnerId` with `PartyId` FK and single most-specific work anchor)*
  - **New 14 tables:**
    1. `Parties` *(supertype for `Contacts` & `Owners` — N-02)*
    2. `ExternalReferrers` *(normalized outside referrers — N-03/N-04)*
    3. `ContactReferrals` *(1:1 exclusive referrer arc with FKs & CHECK — N-03)*
    4. `ActiveParcelDeals` *(1-row-per-occupied-parcel unique guard replacing `Deals.ParcelId`/`IsActive` — N-01)*
    5. `Utilities` *(parcel utility lookup — N-10)*
    6. `ParcelUtilities` *(**M:N junction**: `Parcel <-> Utility` — N-10)*
    7. `CampaignFilterParcels` *(**M:N junction**: `Campaign <-> Parcel` audience filter — N-06)*
    8. `CampaignFilterTemperatures` *(normalized temperature filter set from `AudienceJson` — N-06)*
    9. `ActionDismissals` *(`Staff 1:N` table replacing `Settings['action-dismissals.v1']` — N-17)*
    10. `PipelineStageVersions` *(version header replacing `Settings['PipelineStages']` — N-17)*
    11. `PipelineStageVersionItems` *(7 stage rows per version — N-17)*
    12. `CommissionRuleVersions` *(version header replacing `Settings['deals.commission-rules']` — N-17)*
    13. `CommissionRuleAgentOverrides` *(**M:N junction**: `CommissionRuleVersion <-> Staff` — N-17)*
    14. `CommissionRuleParcelOverrides` *(**M:N junction**: `CommissionRuleVersion <-> Parcel` — N-17)*

*(Optional future additions not counted above: `ZoningTypes` / `RoadAccessTypes` lookups if standardized reporting is wanted; splitting `Documents` into `DealDocuments`/`ParcelDocuments` or `ServiceCases` into `ServiceCaseComplaints`/`ServiceCaseFeedback` subtype tables.)*

---

## 8. Top Five Fixes by Value (Risk vs. Impact)

1. **`N-17` (Targeted): Extract `action-dismissals.v1` -> `ActionDismissals` and `deals.commission-rules` overrides -> `CommissionRuleVersions` + M:N override junctions.**
   - *Why highest value:* Eliminates an active multi-user concurrency bottleneck and silent 2,000-entry eviction on `Settings` (crucial once offline sync runs), replaces unvalidated `StaffId`/`ParcelId` GUIDs inside JSON with real SQL FKs, and fixes the worst remaining 1NF violations in the tenant schema at Medium risk.
2. **`M-01` + `M-02` (Master DB cleanup): Single source of truth in `Subscriptions`, drop dead `AspNetUsers.BranchId`, add `TenantRegistrations` FK & filtered unique indexes.**
   - *Why high value:* Prevents silent read-only / plan-tier drift between `Tenants` and `Subscriptions`, closes the duplicate-pending-registration race window at the DB layer, and adds the missing `ReviewedByUserId` FK — all with zero tenant-database or sync-outbox impact.
3. **`N-03` + `N-04` (Normalized referrers): `ExternalReferrers` + `ContactReferrals` + `ReferralBonuses` FKs & exclusivity CHECK.**
   - *Why high value:* Fixes two broken polymorphic arcs that currently lack SQL FKs on `ReferrerContactId`, eliminates repeated outsider names/phones on `Contacts`, and aligns directly with the product documentation's rule that outside referrers are distinct person records — at Medium risk while preserving `ReferralBonuses.ReferrerName` as a payout receipt snapshot.
4. **`N-06` + `N-18` + `N-19` (Campaign & integrity polish): Replace `Campaigns.AudienceJson` with `CampaignFilterParcels` / `CampaignFilterTemperatures`, drop `RecipientCount` / `CampaignAudience.{Channel, ConsentSnapshotAtUtc}`, add missing Staff FKs (`Campaigns.*ByStaffId`, `ServiceCases.ArchivedByStaffId`), and add `UX_Outbox_ChangeId`.**
   - *Why high value:* Finishes the Phase 4 / CAMP normalization work cleanly (Low–Medium risk), enforces SQL referential integrity on campaign filter parcels and audit staff actors, and guards idempotent sync retries on `Outbox.ChangeId`.
5. **`N-15` (Scope-root `BranchId` FKs & child cleanup):** Add SQL FKs to `Branches.Id` on the 7 branch-owned roots (`Staffs`, `Parcels`, `Contacts`, `Leads`, `Deals`, `Campaigns`, `ServiceCases`) and remove bare un-FK'd `BranchId` from `Branches`, `Settings`, `Owners`, and all 14 child tables.
   - *Why high value:* Stops silent `BranchId = NULL` parent/child mismatches whenever a Tenant Admin creates child records (`Payments`, `Documents`, `Commissions`, `Interactions`) on a branch-owned record, and establishes real Tier C branch referential integrity before multi-branch production use.

*(Note: **`N-02`** [`Parties` unification of `Owners` + `Contacts`] and **`N-01`** [removing `Deals.ContactId`/`ParcelId` via `ActiveParcelDeals`] are valid structural normalizations, but carry **High** migration and code-churn risk; schedule them only after the five higher-ROI fixes above are approved and landed.)*

---

## 9. Unconfirmed Items

Because this was a strictly read-only audit with no database connection and no live application execution:
1. **Live data cleanliness is unconfirmed:** Whether existing local or cloud tenant/master databases contain divergent `Tenants` vs `Subscriptions` values, orphan `BranchId` / `ReferrerContactId` / `ReviewedByUserId` / `ArchivedByStaffId` IDs, contradictory `ServiceCases` links, duplicate `Pending` registration emails, duplicate `Outbox.ChangeId`, or mismatched `Documents.Type` vs target rows could not be queried. Every backfill plan above starts with a non-destructive preflight query.
2. **Migration deployment state on cloud DBs is unconfirmed:** Whether `docs/sql/service_cases.sql`, `docs/sql/campaign_redesign.sql`, and `docs/sql/master_super_admin.sql` have been applied to live databases cannot be verified from source alone.
3. **Database collation per tenant is unconfirmed:** Filtered unique indexes (`UX_Contact_Email`, `UX_Parcel_Label`, `IX_Plans_Name`) assume case-insensitive SQL Server collations (`S1_ContactEmailUnique.cs:15-16`); actual live collations were not inspected.
4. **Future sync worker expectations are unconfirmed:** No runtime outbox writer/consumer exists in the codebase yet (`Outbox` is only referenced in `TenantDbContext`, `Db1DatabaseInspector`, and `TenantSeeder.cs:247`), so sync impact is assessed from the schema contract (`SyncEntity`/`BaseEntity`, `OutboxEntry`, and `WayPlot_CRM_Documentation_v3txt.txt:194-201`).

---

## 10. Implementation Status — Practical 3NF Normalization (`copilot/3nf-fixes`)

Implemented in two EF Core migrations with deterministic, history-preserving `sp_executesql` backfills and idempotent SQL scripts:
- **Master migration:** `20261211141025_NormalizeMasterSchema` -> `docs/sql/master_3nf.sql`
- **Tenant migration:** `20261211141029_NormalizeTenantSchema3NF` -> `docs/sql/tenant_3nf.sql` (`TenantMigrator.ExpectedLastMigration` pinned)

### Modeled Table Counts After Run 3NF
| Database | Before Run 3NF | After Run 3NF | Delta |
| --- | ---: | ---: | ---: |
| **Master (`MasterDbContext`)** | 11 | **11** | **0** *(columns & constraints normalized)* |
| **Tenant (`TenantDbContext`)** | 25 | **35** | **+10** *(4 M:N junctions + 6 normalized tables)* |
| **Total Modeled Tables** | 36 | **46** | **+10** |

### Finding Resolution Matrix
| Finding | Status | Concrete Implementation |
| --- | --- | --- |
| **M-01** | **Fixed** | Dropped `Tenants.PlanId` and `Tenants.ExpiresAtUtc`; `Subscriptions` is the single source of truth for plan, expiry, and `Suspended` state. `PlatformAdminService`, `AuthController`, `WorkspaceReadOnlyCheck`, `MasterSeeder`, `TenantMigrator`, and `AdminPanelView` updated. |
| **M-02** | **Fixed** | Dropped dead `AspNetUsers.BranchId`; added `FK_TenantRegistrations_AspNetUsers_ReviewedByUserId` (`Restrict`), `UX_TenantRegistrations_PendingEmail` (`[Status] = N'Pending'`), and `UX_TenantRegistrations_TenantId` (`[TenantId] IS NOT NULL`). |
| **N-03** | **Fixed** | Added `ExternalReferrers` and 1:1 `ContactReferrals` (`CK_ContactReferrals_ExactlyOneReferrer` incl. non-self check, `UX_ContactReferrals_ContactId`, 3 `Restrict` FKs); dropped 4 referrer columns from `Contacts`. |
| **N-04** | **Fixed** | Added `ReferrerKind` (text enum), `ExternalReferrerId` FK, `ReferrerContactId` FK, `CK_ReferralBonuses_ExactlyOneReferrer`, and `UX_ReferralBonuses_DealId` (`[IsDeleted] = 0`); kept `ReferrerName` snapshot (**S-09**). |
| **N-06** | **Fixed** | Added `CampaignFilterParcels` (**M:N**), `CampaignFilterTemperatures`, `Campaigns.AudienceFilterSet`, and `Campaigns.AudienceFilterSource`; dropped `Campaigns.AudienceJson` and derived `Campaigns.RecipientCount`. |
| **N-08** | **Fixed** | Dropped transitive `LandownerPayouts.OwnerId` (resolved via `Deal -> Parcel -> Owner`). |
| **N-10** | **Fixed** | Added `Utilities` (`UX_Utilities_Name`) and `ParcelUtilities` (**M:N**, `UX_ParcelUtilities_Parcel_Utility`); dropped 1NF `Parcels.Utilities` string column (`ParcelUtilityNames` parses/formats for DTOs/UI). |
| **N-11** | **Fixed** | Dropped derived `Documents.StoragePath` and `ParcelPhotos.StoragePath`; added `CK_Documents_TypeMatchesTarget` on `Documents`. |
| **N-12** | **Fixed** | Added `Commissions.RecipientKind` (`Staff`/`Company`, text enum) + `CK_Commissions_RecipientKind`; dropped transitive `Commissions.RecipientRole` (derived from `RecipientKind` and `Staff.Role`). |
| **N-15** | **Fixed** | Split `SyncEntity` (no `BranchId`) and `BaseEntity : SyncEntity` (`BranchId`); kept `BranchId` + SQL FK to `Branches.Id` ONLY on the 7 roots (`Staffs`, `Parcels`, `Contacts`, `Leads`, `Deals`, `Campaigns`, `ServiceCases`) and removed bare `BranchId` from all 17 child/workspace tables and all 10 new tables. |
| **N-17** | **Fixed (targeted)** | Extracted `action-dismissals.v1` -> `ActionDismissals` (`Staff 1:N`, `UX_ActionDismissals_Staff_Signature`); extracted `deals.commission-rules` -> `CommissionRuleVersions` (`UX_CommissionRuleVersions_RuleVersion`) + `CommissionRuleAgentOverrides` (**M:N**) + `CommissionRuleParcelOverrides` (**M:N**). Remaining small/low-cardinality JSON settings deferred. |
| **N-18** | **Fixed** | Dropped `CampaignAudience.Channel`, `CampaignAudience.ConsentSnapshotAtUtc`, and legacy `UX_CampaignAudience_Campaign_Contact_Channel`; kept `UX_CampaignAudience_Campaign_Contact` and intentional snapshot columns (**S-12**). |
| **N-19** | **Fixed** | Added Staff FKs (`Restrict`) on `Campaigns.{SubmittedByStaffId, ReviewedByStaffId, MarkedSentByStaffId}` and `ServiceCases.ArchivedByStaffId`; added unique index `UX_Outbox_ChangeId` on `Outbox.ChangeId`. |
| **N-07** | **Partly fixed** | `ServiceCases.ArchivedByStaffId` FK + index added; polymorphic party/anchor rewrite deferred by user choice. |
| **N-01, N-02, N-09, N-13, N-16** | **Deferred** | Explicitly skipped in Run 3NF to avoid high code-churn refactors (`Deals.ContactId`/`ParcelId`, `Parties` supertype, `PhoneNormalized`, legacy `Interactions`, `Leads.CloseRequested`). |
