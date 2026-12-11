-- Phase 5 (N-14): bind MessageLogs.Kind to its target column.
--
-- Kind = 'Promo' needs CampaignId and forbids DealId; Kind = 'PaymentReminder' needs
-- DealId and forbids CampaignId. Run this only after checking that no existing row
-- breaks the rule:
--
--   SELECT COUNT(*) FROM MessageLogs WHERE NOT (
--       ([Kind] = N'Promo' AND [CampaignId] IS NOT NULL AND [DealId] IS NULL) OR
--       ([Kind] = N'PaymentReminder' AND [DealId] IS NOT NULL AND [CampaignId] IS NULL));
--
-- The script is idempotent: it does nothing when the migration is already recorded.

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210153514_Phase5MessageLogKindTarget'
)
BEGIN
    EXEC(N'ALTER TABLE [MessageLogs] ADD CONSTRAINT [CK_MessageLogs_KindTarget] CHECK (([Kind] = N''Promo'' AND [CampaignId] IS NOT NULL AND [DealId] IS NULL) OR ([Kind] = N''PaymentReminder'' AND [DealId] IS NOT NULL AND [CampaignId] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210153514_Phase5MessageLogKindTarget'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210153514_Phase5MessageLogKindTarget', N'10.0.15');
END;

COMMIT;
GO


