BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222190941_Hub01Students'
)
BEGIN
    CREATE TABLE [STUDENT] (
        [Id] uniqueidentifier NOT NULL,
        [HubspotDealId] nvarchar(450) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [HubspotContactId] nvarchar(450) COLLATE Latin1_General_100_BIN2 NOT NULL,
        CONSTRAINT [PK_STUDENT] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222190941_Hub01Students'
)
BEGIN
    CREATE UNIQUE INDEX [UX_STUDENT_HubspotDealId] ON [STUDENT] ([HubspotDealId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222190941_Hub01Students'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222190941_Hub01Students', N'10.0.16');
END;

COMMIT;
GO

