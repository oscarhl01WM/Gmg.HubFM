IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222002727_Auth01Initial'
)
BEGIN
    CREATE TABLE [APP_USER] (
        [Id] uniqueidentifier NOT NULL,
        [Email] nvarchar(320) COLLATE Latin1_General_100_CI_AS_SC NOT NULL,
        [Role] int NOT NULL,
        [Status] int NOT NULL,
        [PasswordHash] nvarchar(512) NULL,
        [MustChangePassword] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_APP_USER] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_APP_USER_Role] CHECK ([Role] IN (1, 2)),
        CONSTRAINT [CK_APP_USER_Status] CHECK ([Status] IN (1, 2, 3, 4))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222002727_Auth01Initial'
)
BEGIN
    CREATE TABLE [USER_SESSION] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [ExpiresAtUtc] datetimeoffset NOT NULL,
        [RevokedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_USER_SESSION] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_USER_SESSION_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222002727_Auth01Initial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_APP_USER_Email_Enabled] ON [APP_USER] ([Email]) WHERE [Status] <> 2');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222002727_Auth01Initial'
)
BEGIN
    CREATE INDEX [IX_USER_SESSION_UserId] ON [USER_SESSION] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222002727_Auth01Initial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222002727_Auth01Initial', N'10.0.16');
END;

COMMIT;
GO

