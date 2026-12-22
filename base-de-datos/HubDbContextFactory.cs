using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hub.Migrations;

// Solo genera migraciones; no se conecta a un servidor ni incorpora credenciales.
public sealed class HubDbContextFactory : IDesignTimeDbContextFactory<HubDbContext>
{
    public HubDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HubDbContext>()
            .UseSqlServer("Server=(local);Database=HubDesignTime;Integrated Security=true;TrustServerCertificate=true", sql => sql.MigrationsAssembly("Hub.Migrations"))
            .Options;
        return new HubDbContext(options);
    }
}
