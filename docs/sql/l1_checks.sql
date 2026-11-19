/*
   L1 landowner payout preflight check. READ-ONLY: every statement is SELECT-only.

   Run against each tenant database before applying L1_LandownerPayouts.
   Review and correct any orphan Deals.TerminatedByStaffId values, then rerun
   the migration. The migration guard never changes or deletes rows.
*/

SELECT
    d.Id AS DealId,
    d.TerminatedByStaffId
FROM Deals AS d
LEFT JOIN Staffs AS s ON s.Id = d.TerminatedByStaffId
WHERE d.TerminatedByStaffId IS NOT NULL
  AND s.Id IS NULL
ORDER BY d.Id;
