BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222191838_Hub01SyncRun'
)
BEGIN
    CREATE TABLE [STUDENT_SYNC_RUN] (
        [Id] uniqueidentifier NOT NULL,
        [ActorId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [StartedAtUtc] datetimeoffset NOT NULL,
        [FinishedAtUtc] datetimeoffset NULL,
        [Created] int NOT NULL,
        [ContactUpdated] int NOT NULL,
        [Unchanged] int NOT NULL,
        [Failed] int NOT NULL,
        CONSTRAINT [PK_STUDENT_SYNC_RUN] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_STUDENT_SYNC_RUN_APP_USER_ActorId] FOREIGN KEY ([ActorId]) REFERENCES [APP_USER] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222191838_Hub01SyncRun'
)
BEGIN
    CREATE INDEX [IX_STUDENT_SYNC_RUN_ActorId] ON [STUDENT_SYNC_RUN] ([ActorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222191838_Hub01SyncRun'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222191838_Hub01SyncRun', N'10.0.16');
END;

COMMIT;
GO

