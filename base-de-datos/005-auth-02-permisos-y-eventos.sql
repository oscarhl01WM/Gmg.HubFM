BEGIN TRANSACTION;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222230000_Auth02AuthorizationAudit'
)
BEGIN
    ALTER TABLE [APP_USER] ADD [CanEditAcrossPortfolios] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222230000_Auth02AuthorizationAudit'
)
BEGIN
    CREATE TABLE [SECURITY_EVENT] (
        [Id] uniqueidentifier NOT NULL,
        [ActorAccountId] uniqueidentifier NULL,
        [Action] int NOT NULL,
        [AuthorizationBasis] int NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        [Outcome] int NOT NULL,
        [Reason] nvarchar(512) NULL,
        [TargetId] nvarchar(450) NULL,
        [TargetType] nvarchar(80) NULL,
        CONSTRAINT [PK_SECURITY_EVENT] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SECURITY_EVENT_APP_USER_ActorAccountId] FOREIGN KEY ([ActorAccountId]) REFERENCES [APP_USER] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222230000_Auth02AuthorizationAudit'
)
BEGIN
    CREATE INDEX [IX_SECURITY_EVENT_ActorAccountId] ON [SECURITY_EVENT] ([ActorAccountId]);
    CREATE INDEX [IX_SECURITY_EVENT_OccurredAtUtc] ON [SECURITY_EVENT] ([OccurredAtUtc]);
    CREATE INDEX [IX_SECURITY_EVENT_Target] ON [SECURITY_EVENT] ([TargetType], [TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222230000_Auth02AuthorizationAudit'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222230000_Auth02AuthorizationAudit', N'10.0.16');
END;

COMMIT;
GO
