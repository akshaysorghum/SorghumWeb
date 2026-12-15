using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sorghum.Infrastructure;

public sealed class SorghumDbContextFactory : IDesignTimeDbContextFactory<SorghumDbContext>
{
    public SorghumDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost;Database=Sorghum;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False";
        var options = new DbContextOptionsBuilder<SorghumDbContext>().UseSqlServer(connection).Options;
        return new SorghumDbContext(options);
    }
}
