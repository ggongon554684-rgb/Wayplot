/*
   L2 document-target preflight checks. READ-ONLY: every statement is SELECT-only.

   Run against each tenant database before applying L2_Documents. The migration
   stops if any Documents row does not reference exactly one deal or parcel.
   Operators repair the reported rows and rerun the migration; it never
   changes or deletes rows.
*/

SELECT
    Id AS DocumentId,
    DealId,
    ParcelId,
    Type,
    FileName,
    IsDeleted
FROM Documents
WHERE (DealId IS NULL AND ParcelId IS NULL)
   OR (DealId IS NOT NULL AND ParcelId IS NOT NULL)
ORDER BY Id;
