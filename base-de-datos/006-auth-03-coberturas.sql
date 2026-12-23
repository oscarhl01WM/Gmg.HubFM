BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    ALTER TABLE [SECURITY_EVENT] ADD [CoverageId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE TABLE [COVERAGE] (
        [Id] uniqueidentifier NOT NULL,
        [CoveredAccountId] uniqueidentifier NOT NULL,
        [DelegateAccountId] uniqueidentifier NOT NULL,
        [CreatedByAccountId] uniqueidentifier NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [RevokedAtUtc] datetimeoffset NULL,
        [RevokedByAccountId] uniqueidentifier NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_COVERAGE] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_COVERAGE_Dates] CHECK ([StartDate] <= [EndDate]),
        CONSTRAINT [CK_COVERAGE_Participants] CHECK ([CoveredAccountId] <> [DelegateAccountId]),
        CONSTRAINT [CK_COVERAGE_Revocation] CHECK (([RevokedAtUtc] IS NULL AND [RevokedByAccountId] IS NULL) OR ([RevokedAtUtc] IS NOT NULL AND [RevokedByAccountId] IS NOT NULL)),
        CONSTRAINT [FK_COVERAGE_APP_USER_CoveredAccountId] FOREIGN KEY ([CoveredAccountId]) REFERENCES [APP_USER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_COVERAGE_APP_USER_CreatedByAccountId] FOREIGN KEY ([CreatedByAccountId]) REFERENCES [APP_USER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_COVERAGE_APP_USER_DelegateAccountId] FOREIGN KEY ([DelegateAccountId]) REFERENCES [APP_USER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_COVERAGE_APP_USER_RevokedByAccountId] FOREIGN KEY ([RevokedByAccountId]) REFERENCES [APP_USER] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE TABLE [COVERAGE_CHANGE] (
        [Id] uniqueidentifier NOT NULL,
        [CoverageId] uniqueidentifier NOT NULL,
        [ActorAccountId] uniqueidentifier NOT NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        [Action] int NOT NULL,
        [PreviousStartDate] date NULL,
        [PreviousEndDate] date NULL,
        [NewStartDate] date NOT NULL,
        [NewEndDate] date NOT NULL,
        [SecurityEventId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_COVERAGE_CHANGE] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_COVERAGE_CHANGE_APP_USER_ActorAccountId] FOREIGN KEY ([ActorAccountId]) REFERENCES [APP_USER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_COVERAGE_CHANGE_COVERAGE_CoverageId] FOREIGN KEY ([CoverageId]) REFERENCES [COVERAGE] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_COVERAGE_CHANGE_SECURITY_EVENT_SecurityEventId] FOREIGN KEY ([SecurityEventId]) REFERENCES [SECURITY_EVENT] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_SECURITY_EVENT_CoverageId] ON [SECURITY_EVENT] ([CoverageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_COVERAGE_CoveredAccountId] ON [COVERAGE] ([CoveredAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_COVERAGE_CreatedAt_Id] ON [COVERAGE] ([CreatedAtUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_COVERAGE_CreatedByAccountId] ON [COVERAGE] ([CreatedByAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_COVERAGE_Delegate_Portfolio_Dates] ON [COVERAGE] ([DelegateAccountId], [CoveredAccountId], [StartDate], [EndDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_COVERAGE_RevokedByAccountId] ON [COVERAGE] ([RevokedByAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_COVERAGE_CHANGE_ActorAccountId] ON [COVERAGE_CHANGE] ([ActorAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_COVERAGE_CHANGE_Coverage_OccurredAt] ON [COVERAGE_CHANGE] ([CoverageId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    CREATE INDEX [IX_COVERAGE_CHANGE_SecurityEventId] ON [COVERAGE_CHANGE] ([SecurityEventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    ALTER TABLE [SECURITY_EVENT] ADD CONSTRAINT [FK_SECURITY_EVENT_COVERAGE_CoverageId] FOREIGN KEY ([CoverageId]) REFERENCES [COVERAGE] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223143746_Auth03Coverages'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223143746_Auth03Coverages', N'10.0.16');
END;

COMMIT;
GO

