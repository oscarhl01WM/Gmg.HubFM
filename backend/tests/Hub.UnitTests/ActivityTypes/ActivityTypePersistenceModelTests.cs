using Hub.Models.ActivityTypes;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ActivityTypePersistenceModelTests
{
    [Fact]
    public void ModelDefinesUniqueBinaryKeysAndAConcurrencyToken()
    {
        using var db = CreateContext();
        var entity = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(ActivityType))!;
        var name = entity.FindProperty(nameof(ActivityType.NormalizedName))!;
        var internalName = entity.FindProperty(nameof(ActivityType.NormalizedInternalName))!;
        Assert.Equal(450, name.GetMaxLength());
        Assert.Equal(450, internalName.GetMaxLength());
        Assert.Equal("Latin1_General_100_BIN2", name.GetCollation());
        Assert.Equal("Latin1_General_100_BIN2", internalName.GetCollation());
        Assert.True(entity.GetIndexes().Single(index => index.Properties.SequenceEqual([name])).IsUnique);
        Assert.True(entity.GetIndexes().Single(index => index.Properties.SequenceEqual([internalName])).IsUnique);
        Assert.True(entity.FindProperty(nameof(ActivityType.Version))!.IsConcurrencyToken);
    }

    [Fact]
    public void ReservationUsesGlobalUniqueKeyAndReferencesActivityType()
    {
        using var db = CreateContext();
        var entity = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(RemotePropertyReservation))!;
        var key = entity.FindProperty(nameof(RemotePropertyReservation.NormalizedInternalName))!;
        Assert.Equal("Latin1_General_100_BIN2", key.GetCollation());
        Assert.True(entity.FindPrimaryKey()!.Properties.SequenceEqual([key]));
        var foreignKey = Assert.Single(entity.GetForeignKeys());
        Assert.Equal(typeof(ActivityType), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(nameof(RemotePropertyReservation.ActivityTypeId), Assert.Single(foreignKey.Properties).Name);
    }

    private static HubDbContext CreateContext() => new(new DbContextOptionsBuilder<HubDbContext>()
        .UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true").Options);
}
