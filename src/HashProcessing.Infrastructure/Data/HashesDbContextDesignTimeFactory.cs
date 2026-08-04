using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HashProcessing.Infrastructure.Data;

public sealed class HashesDbContextDesignTimeFactory : IDesignTimeDbContextFactory<HashesDbContext>
{
    public HashesDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HashesDbContext>()
            .UseMySql(
                "Server=localhost;Port=3306;Database=hashes_db;User=root;Password=;",
                new MariaDbServerVersion(new Version(10, 11)))
            .Options;

        return new HashesDbContext(options);
    }
}
