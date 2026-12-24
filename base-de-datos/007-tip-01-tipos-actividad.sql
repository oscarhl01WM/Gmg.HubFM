BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223210731_Tip01ActivityTypes'
)
BEGIN
    CREATE TABLE [ACTIVITY_TYPE] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [InternalName] nvarchar(max) NOT NULL,
        [PropertyType] nvarchar(32) NOT NULL,
        [NormalizedName] nvarchar(450) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [NormalizedInternalName] nvarchar(450) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [SpecialProperties] nvarchar(max) NOT NULL,
        [Version] rowversion NOT NULL,
        CONSTRAINT [PK_ACTIVITY_TYPE] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ACTIVITY_TYPE_SpecialProperties_Json] CHECK (ISJSON([SpecialProperties]) = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223210731_Tip01ActivityTypes'
)
BEGIN
    CREATE TABLE [REMOTE_PROPERTY_RESERVATION] (
        [NormalizedInternalName] nvarchar(450) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [ActivityTypeId] uniqueidentifier NOT NULL,
        [InternalName] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_REMOTE_PROPERTY_RESERVATION] PRIMARY KEY ([NormalizedInternalName]),
        CONSTRAINT [FK_REMOTE_PROPERTY_RESERVATION_ACTIVITY_TYPE_ActivityTypeId] FOREIGN KEY ([ActivityTypeId]) REFERENCES [ACTIVITY_TYPE] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223210731_Tip01ActivityTypes'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ACTIVITY_TYPE_NormalizedInternalName] ON [ACTIVITY_TYPE] ([NormalizedInternalName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223210731_Tip01ActivityTypes'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ACTIVITY_TYPE_NormalizedName] ON [ACTIVITY_TYPE] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223210731_Tip01ActivityTypes'
)
BEGIN
    CREATE INDEX [IX_REMOTE_PROPERTY_RESERVATION_ActivityTypeId] ON [REMOTE_PROPERTY_RESERVATION] ([ActivityTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223210731_Tip01ActivityTypes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223210731_Tip01ActivityTypes', N'10.0.16');
END;

COMMIT;
GO

