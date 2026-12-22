using Hub.Models.Students;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class StudentRecordTests
{
    [Fact]
    public void ContactChange_PreservesIdentityAndDoesNotChangeUnrelatedFields()
    {
        var id = Guid.NewGuid();
        var student = new StudentRecord(id, "deal-A", "contact-A");
        Assert.False(student.ChangeContact("contact-A"));
        Assert.True(student.ChangeContact("contact-B"));
        Assert.Equal(id, student.Id);
        Assert.Equal("deal-A", student.HubspotDealId);
        Assert.Equal("contact-B", student.HubspotContactId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyContact_IsRejected(string? contact)
    {
        var student = new StudentRecord(Guid.NewGuid(), "deal", "contact");
        Assert.ThrowsAny<ArgumentException>(() => student.ChangeContact(contact!));
        Assert.Equal("contact", student.HubspotContactId);
    }

    [Fact]
    public void PersistenceModel_RequiresUniqueDealButAllowsSharedContacts()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>()
            .UseSqlServer("Server=localhost;Database=design;Integrated Security=true;TrustServerCertificate=true")
            .Options;
        using var db = new HubDbContext(options);
        var entity = db.Model.FindEntityType(typeof(StudentRecord))!;
        Assert.Equal("STUDENT", entity.GetTableName());
        var deal = entity.FindProperty(nameof(StudentRecord.HubspotDealId))!;
        var contact = entity.FindProperty(nameof(StudentRecord.HubspotContactId))!;
        Assert.False(deal.IsNullable);
        Assert.False(contact.IsNullable);
        Assert.Contains(entity.GetIndexes(), index => index.IsUnique && index.Properties.SequenceEqual([deal]));
        Assert.DoesNotContain(entity.GetIndexes(), index => index.IsUnique && index.Properties.SequenceEqual([contact]));
    }
}
